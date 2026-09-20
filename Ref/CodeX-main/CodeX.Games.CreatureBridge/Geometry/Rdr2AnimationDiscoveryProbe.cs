using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.CreatureBridge.IR;
using CodeX.Games.RDR2;
using CodeX.Games.RDR2.Files;
using CodeX.Games.RDR2.RPF8;
using CodeX.Games.RDR2.RSC8;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Text.Json;
using System.Xml;

namespace CodeX.Games.CreatureBridge.Geometry
{
    /// <summary>
    /// Discovers the real RDR2 animation sources for a logical MetaPed and proves that
    /// CodeX can decode/evaluate them against the full assembled RDR skeleton.
    ///
    /// No GTA animation file is written yet. The purpose of this gate is to identify
    /// the exact YCD/YAD graph, channel types, bone-tag coverage, and a safe first
    /// locomotion/idle candidate before RSC8 -> RSC7 animation encoding.
    /// </summary>
    public sealed class Rdr2AnimationDiscoveryProbe
    {
        public Rdr2AnimationDiscoveryReport Run(
            string gameFolder,
            string pedName,
            string clipDictionaryName,
            SkeletonIR sourceSkeleton,
            string outputPath,
            Action<string> log = null,
            IReadOnlyDictionary<string, string> animationMetadata = null,
            Rsc8Skeleton runtimeSkeleton = null,
            object runtimePiece = null,
            SkeletonIR seedSourceSkeleton = null,
            Rsc8Skeleton seedRuntimeSkeleton = null)
        {
            if (sourceSkeleton == null) throw new ArgumentNullException(nameof(sourceSkeleton));

            var report = new Rdr2AnimationDiscoveryReport
            {
                PedName = pedName,
                ClipDictionaryName = clipDictionaryName,
                OutputPath = Path.GetFullPath(outputPath),
                SourceSkeletonBones = sourceSkeleton.Bones.Count,
            };

            var game = new RDR2Game { GameFolder = NormalizeFolder(gameFolder) };
            if (!game.CheckGameFolder(game.GameFolder))
                throw new DirectoryNotFoundException($"RDR2 installation was not valid: {game.GameFolder}");

            var manager = (Rpf8FileManager)game.CreateFileManager();
            if (!manager.Init())
                throw new InvalidOperationException("CodeX could not initialise RDR2 archives for animation discovery.");

            var rootArchives = Directory
                .EnumerateFiles(manager.Folder, "*.rpf", SearchOption.AllDirectories)
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            log?.Invoke($"[RDR-ANIM] Indexing {rootArchives.Length:N0} RDR2 archives for animation graph...");
            manager.Clear();
            manager.InitArchives(rootArchives);
            manager.InitArchivesComplete();

            var dfm = manager.DataFileMgr;
            if (dfm == null)
                throw new InvalidOperationException("RDR2 DataFileMgr is unavailable after archive initialisation.");

            var ycdEntry = ResolveYcdEntry(
                manager,
                clipDictionaryName,
                pedName,
                out var resolutionKind,
                out var requestedHash);

            if (ycdEntry == null)
                throw new InvalidOperationException(
                    $"Could not resolve animation clip dictionary '{clipDictionaryName ?? "(null)"}' " +
                    $"for '{pedName}' (requestedHash={FormatHash(requestedHash)}).");

            report.YcdPath = ycdEntry.Path;
            report.YcdResolutionKind = resolutionKind;
            report.RequestedClipDictionaryHash = requestedHash;
            report.ResolvedYcdFileHash = ycdEntry.FileHash.Hash;
            report.ExactYcdReference =
                string.Equals(resolutionKind, "exact-stream-hash", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(resolutionKind, "exact-file-hash", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(resolutionKind, "exact-name", StringComparison.OrdinalIgnoreCase);

            log?.Invoke(
                $"[RDR-ANIM] YCD: {report.YcdPath} | resolution={resolutionKind} | " +
                $"requested={FormatHash(requestedHash)} | fileHash=0x{ycdEntry.FileHash.Hash:X8} | " +
                $"exact={(report.ExactYcdReference ? "YES" : "NO")}");

            var ycd = manager.LoadFilePack<YcdFile>(ycdEntry);
            var clips = ycd?.Clips;
            if (clips == null)
                throw new InvalidOperationException($"RDR2 YCD '{ycdEntry.Path}' did not load a clip dictionary.");

            report.YcdName = clips.Name;
            report.Clips = clips.Clips?.Length ?? 0;
            report.AnimMapEntries = (int)clips.AnimMapCount;
            report.EmbeddedAnimDicts = clips.AnimDicts.Items?.Count(x => x != null) ?? 0;
            report.ImportedAnimDicts = clips.AnimDictImports.Items?.Length ?? 0;

            log?.Invoke(
                $"[RDR-ANIM] Clip dictionary: name={clips.Name ?? "(unknown)"}, " +
                $"clips={report.Clips:N0}, animMap={report.AnimMapEntries:N0}, " +
                $"embeddedDicts={report.EmbeddedAnimDicts:N0}, imports={report.ImportedAnimDicts:N0}");

            CaptureClips(clips, ycdEntry.Path, report, log);

            var skeletonTags = sourceSkeleton.Bones
                .Where(x => x.Tag != 0)
                .Select(x => x.Tag)
                .ToHashSet();

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (clips.AnimDicts.Items != null)
            {
                for (var i = 0; i < clips.AnimDicts.Items.Length; i++)
                {
                    var dict = clips.AnimDicts.Items[i];
                    if (dict == null) continue;
                    report.AnimationDictionaries++;
                    AddDictionary(
                        dict,
                        $"embedded:{i}",
                        ycdEntry.Path,
                        skeletonTags,
                        report,
                        seen,
                        log);
                }
            }

            if (clips.AnimDictImports.Items != null)
            {
                foreach (var import in clips.AnimDictImports.Items)
                {
                    var yadEntry = dfm.TryGetStreamEntry(import.Hash, Rpf8FileExt.yad);
                    var importInfo = new Rdr2AnimationDictionaryInfo
                    {
                        Kind = "import",
                        Hash = import.Hash.ToString(),
                        Path = yadEntry?.Path,
                    };
                    report.DictionarySources.Add(importInfo);

                    if (yadEntry == null)
                    {
                        report.MissingImports++;
                        log?.Invoke($"[RDR-ANIM] Missing YAD import: {import.Hash}");
                        continue;
                    }

                    log?.Invoke($"[RDR-ANIM] YAD import: {import.Hash} -> {yadEntry.Path}");
                    var yad = manager.LoadFilePack<YadFile>(yadEntry);
                    var dict = yad?.Anims;
                    if (dict == null)
                    {
                        report.MissingImports++;
                        log?.Invoke($"[RDR-ANIM] YAD failed to load animation dictionary: {yadEntry.Path}");
                        continue;
                    }

                    report.AnimationDictionaries++;
                    AddDictionary(
                        dict,
                        "import",
                        yadEntry.Path,
                        skeletonTags,
                        report,
                        seen,
                        log);
                }
            }

            // ClipDictionaryName is not guaranteed to be the creature locomotion source in RDR2.
            // If the direct ped reference is unresolved, or if it points to an interaction dictionary,
            // inspect a bounded set of creature/mammal locomotion YCD graphs and rank by both
            // file-path evidence and decoded clip/animation content.
            DiscoverLocomotionYcdGraphs(
                manager,
                ycdEntry.Path,
                pedName,
                skeletonTags,
                report,
                seen,
                log);

            ResolveMovementClipSetReference(
                manager,
                animationMetadata,
                report,
                log);

            ProbeMovementMetadataContainers(
                manager,
                animationMetadata,
                report,
                log);

            ProbeMovementMetadataContent(
                manager,
                animationMetadata,
                report,
                log);

            ResolveExactMotionTaskDataset(
                manager,
                report,
                log);

            ResolveExactPedTaskDataset(
                manager,
                report,
                log);

            ProbeBinaryMovementMetadataObjects(
                manager,
                report,
                log);

            ProbeMovementMetadataEntryContexts(
                manager,
                report,
                log);

            ProbeMovementReferenceCrossLinks(
                manager,
                report,
                log);

            ProbeMotionNetworkReferences(
                manager,
                report,
                log);

            ProbeGlobalRawMetadataReferences(
                manager,
                report,
                log);

            ProbeAuthoritativeClipSetChains(
                manager,
                report,
                log);

            HydrateAuthoritativeMovementYcd(
                manager,
                skeletonTags,
                seen,
                report,
                log);

            ProbeAuthoritativeLocoCollectionGraph(
                manager,
                report,
                log);

            ProbeAuthoritativeGaitClipSetChains(
                manager,
                skeletonTags,
                seen,
                report,
                log);

            ProbeAuthoritativeGaitDictionaryResources(
                manager,
                skeletonTags,
                seen,
                report,
                log);

            ProbeAuthoritativeGaitClipEntries(
                manager,
                skeletonTags,
                seen,
                report,
                log);

            ProbeGlobalAuthoritativeGaitClipEntries(
                manager,
                skeletonTags,
                seen,
                report,
                log);

            ProbeAuthoritativeGaitMegaContainerMappings(
                report,
                log);

            ProbeAuthoritativeMotionSetDictionaries(
                manager,
                skeletonTags,
                seen,
                report,
                log);

            ProbeAuthoritativeMotionDictionaryMetadataReferences(
                manager,
                report,
                log);

            report.Animations = report.AnimationEntries.Count;
            RankAnimations(report, pedName);

            log?.Invoke(
                $"[RDR-ANIM] Discovery: dictionaries={report.AnimationDictionaries:N0}, " +
                $"animations={report.Animations:N0}, missingImports={report.MissingImports:N0}");

            foreach (var candidate in report.RankedCandidates.Take(20))
            {
                log?.Invoke(
                    $"[RDR-ANIM] candidate score={candidate.Score,3} " +
                    $"name={candidate.Name} frames={candidate.FrameCount:N0} " +
                    $"duration={candidate.Duration:0.000}s tracks={candidate.Tracks:N0} " +
                    $"bones={candidate.UniqueBoneIds:N0} matched={candidate.MatchedSkeletonTags:N0} " +
                    $"missing={candidate.MissingSkeletonTags:N0} incFloat={candidate.IncrementalFloatChannels:N0} " +
                    $"target={(candidate.TargetAnimalMatch ? "YES" : "NO")}");
            }

            var animalTokens = GetAnimalTokens(pedName);
            var first = report.RankedCandidates.FirstOrDefault(x =>
                x.FrameCount > 1 &&
                x.Tracks > 0 &&
                x.IsLocomotionLike &&
                x.TargetAnimalMatch &&
                x.UniqueBoneIds >= 6 &&
                x.MatchedSkeletonTags >= 4 &&
                x.SkeletonCoverage >= 0.25 &&
                IsAnimalAnimationName(x.Name, animalTokens));

            if (first == null)
            {
                // Keep a diagnostic fallback, but never allow a root-only or interaction-only
                // clip to masquerade as a locomotion bake candidate.
                first = report.RankedCandidates.FirstOrDefault(x =>
                    x.FrameCount > 1 &&
                    x.Tracks > 0 &&
                    x.TargetAnimalMatch &&
                    x.UniqueBoneIds > 0 &&
                    IsAnimalAnimationName(x.Name, animalTokens));
            }

            if (first != null)
            {
                report.SelectedCandidate = first;
                var entry = report.AnimationEntries.FirstOrDefault(x =>
                    string.Equals(x.Key, first.Key, StringComparison.OrdinalIgnoreCase));

                if (entry?.RuntimeAnimation != null)
                    ProbeEvaluation(entry.RuntimeAnimation, first, report, log);
            }

            report.DecoderReady =
                report.SelectedCandidate != null &&
                report.EvaluationProbeSuccess;

            report.LocomotionCandidateReady =
                report.DecoderReady &&
                report.SelectedCandidate?.IsLocomotionLike == true &&
                report.SelectedCandidate.TargetAnimalMatch &&
                report.SelectedCandidate.UniqueBoneIds >= 6;

            var clipDictionaryAuthoritative =
                report.ExactYcdReference &&
                string.Equals(
                    report.SelectedCandidate?.SourcePath,
                    report.YcdPath,
                    StringComparison.OrdinalIgnoreCase);

            var movementClipSetAuthoritative =
                report.MovementClipSetAuthoritativeYcd &&
                report.MovementClipSetYcdMatches.Any(x =>
                    string.Equals(
                        x.Path,
                        report.SelectedCandidate?.SourcePath,
                        StringComparison.OrdinalIgnoreCase));

            var taskLocoAuthoritative =
                report.MovementReferenceAuthoritativeYcd &&
                report.MovementReferenceAuthoritativeYcdMatches.Any(x =>
                    string.Equals(
                        x.YcdPath,
                        report.SelectedCandidate?.SourcePath,
                        StringComparison.OrdinalIgnoreCase));

            var gaitMegaAuthoritative = report.AuthoritativeGaitMegaAuthoritative;

            Directory.CreateDirectory(
                Path.GetDirectoryName(report.OutputPath) ?? ".");

            // v0.7.28: authoritative source identity + finite decoding is necessary but not sufficient
            // for a production RSC7 bake. Prove how every non-zero RSC8 animation BoneId maps to
            // the preserved 311-bone source skeleton before allowing the writer gate to open.
            WriteAuthoritativeGaitRsc7TrackMapPreflight(
                report,
                sourceSkeleton,
                log);

            // v0.7.29: when canonical BoneIds do not directly map to source tags, inspect the
            // actual RSC8 animation/runtime rig objects for a second namespace/remap table.
            // Diagnostic-only: no heuristic mapping is promoted to production readiness.
            WriteRsc8BoneIdSemanticProbe(
                report,
                sourceSkeleton,
                runtimeSkeleton,
                runtimePiece,
                log);

            // v0.7.30: compare canonical animation BoneIds against the original seed
            // RSC8 skeleton's native BonesMap before the MetaPed composite rebuild.
            // This is an exact namespace test; it does not promote heuristic mappings.
            WriteRsc8SeedBonesMapProbe(
                report,
                sourceSkeleton,
                seedSourceSkeleton,
                seedRuntimeSkeleton,
                log);

            // v0.7.31: inspect the real seed/composite MappingBlock + BoneTags object graphs and
            // prove the 150-entry rotation namespace cardinality without promoting a guessed map.
            WriteRsc8SkeletonMappingNamespaceProbe(
                report,
                sourceSkeleton,
                runtimeSkeleton,
                seedRuntimeSkeleton,
                log);

            // v0.7.32: direct ID-value scans were negative, so inspect the concrete
            // MappingBlock/BoneTags representation for index/permutation vectors.
            // Candidate permutations are anchor-scored only; no guessed map is promoted.
            WriteRsc8MappingStructurePermutationProbe(
                report,
                sourceSkeleton,
                seedRuntimeSkeleton,
                log);

            // v0.7.33: MappingBlock.Indices is the seed parent hierarchy and DebugIndices is
            // debug traversal order, not the animation retarget map. Search real RDR2 YFT
            // skeleton namespaces for the complete 150-entry animation rotation ID set.
            WriteRsc8AnimationRigSkeletonCensus(
                manager,
                report,
                seedRuntimeSkeleton,
                log);

            // v0.7.34: no standalone YFT skeleton owns the 150-entry animation namespace.
            // Build semantic evidence for each animation BoneId from every real RDR2 YFT
            // skeleton where that tag does occur, then bridge exact bone names back to the
            // 150-bone deer seed skeleton. Calibration is measured against the 46 known anchors.
            WriteRsc8AnimationBoneNameCensus(
                manager,
                report,
                seedRuntimeSkeleton,
                log);

            // v0.7.35: offline structural/name probes have exhausted the safe evidence available
            // in resource files. Generate a Story Mode runtime probe package that asks RAGE itself
            // to resolve each canonical animation BoneId through GET_PED_BONE_INDEX on A_C_Deer_01.
            // The result is evidence-only and never opens the production bake gate in this build.
            WriteRdr2RuntimeBoneIndexProbePackage(
                report,
                sourceSkeleton,
                seedRuntimeSkeleton,
                log);

            // v0.7.36: live RDR2 GET_PED_BONE_INDEX proved all 46 direct-tag anchors map
            // to the expected composite indexes while all 104 alternate IDs return not-found.
            // Test whether the paired TypeId=0/TrackId=0 channels provide stable local-position
            // signatures that bridge the alternate animation namespace to the 150-bone seed rig.
            // This remains diagnostic-only and never opens the production bake gate.
            WriteRsc8AnimationPositionSignatureProbe(
                report,
                seedSourceSkeleton,
                log);

            // v0.7.37: v0.7.36 showed the raw position channels are close to seed local positions
            // for every non-root anchor, but independent nearest-neighbour matching collapses onto
            // symmetric/duplicate seed positions. Solve the 103x104 bridge as a one-to-one global
            // minimum-cost assignment and report its residual/ambiguity structure. Evidence-only.
            WriteRsc8AnimationGlobalPositionAssignmentProbe(
                report,
                seedSourceSkeleton,
                log);

            // v0.7.39: v0.7.38 proved the temporal export plumbing but incorrectly treated raw
            // TypeId=1/TrackId=1 EvaluateVector payloads as already-decoded quaternions. Use the
            // track's actual EvaluateQuaternion(int) decoder before fingerprinting. Evidence-only:
            // the known direct-tag anchors must calibrate before any alternate ID can be promoted.
            // The production RSC7 bake gate remains unchanged.
            WriteRsc8AnimationTemporalRotationFingerprintProbe(
                report,
                seedSourceSkeleton,
                log);

            // v0.7.42: v0.7.41 proved the channel-aware quaternion decoder and also revealed
            // that every one of the 104 alternate body rotation tracks is static. Temporal
            // motion therefore cannot identify those IDs directly. Compare those static
            // decoded rotations against the 150-bone seed rig's local rest rotations, first
            // calibrating quaternion convention/rank on known static direct-tag anchors.
            // This remains evidence-only; no alternate mapping is promoted in this build.
            WriteRsc8StaticRotationBindPoseProbe(
                report,
                seedSourceSkeleton,
                log);

            // v0.7.43: v0.7.42 calibrated the static rotation representation but showed
            // rotation alone is still highly ambiguous (all 9 static direct anchors rank top-3,
            // while only 3 rank top-1). Fuse paired static position + static rotation as
            // rank-normalized evidence, choose the position/rotation weight only from known
            // direct anchors, then solve the 104x104 alternate bridge globally. Diagnostic only.
            WriteRsc8CombinedStaticTransformProbe(
                report,
                seedSourceSkeleton,
                log);

            var legacyAuthoritative =
                report.LocomotionCandidateReady &&
                report.SelectedCandidate?.MissingSkeletonTags == 0 &&
                (clipDictionaryAuthoritative || movementClipSetAuthoritative || taskLocoAuthoritative);

            report.ReadyForRsc7Bake =
                (gaitMegaAuthoritative && report.Rsc7TrackMapAuthoritative) ||
                legacyAuthoritative;

            if (!report.ExactYcdReference)
            {
                log?.Invoke(
                    "[RDR-ANIM] IMPORTANT: CPedModelInfo ClipDictionaryName did not resolve to an exact YCD. " +
                    "v0.7.39 treats it as a base/interaction reference and uses the proven gait mega-container mapping when available.");
            }

            if (gaitMegaAuthoritative && report.Rsc7TrackMapAuthoritative)
            {
                log?.Invoke(
                    "[RDR-ANIM] AUTHORITATIVE GAIT + TRACK MAP PROVEN: source identity, canonical decode set, " +
                    "and non-zero animation BoneId -> 311-bone tag mapping all passed; the production RSC7 bake gate is OPEN.");
            }
            else if (gaitMegaAuthoritative)
            {
                log?.Invoke(
                    "[RDR-ANIM] AUTHORITATIVE GAIT SOURCE PROVEN, BUT TRACK MAP IS INCOMPLETE: " +
                    "the deterministic bake-input manifest remains valid, but production RSC7 encoding stays BLOCKED " +
                    "until unresolved non-zero animation BoneIds are understood.");
            }
            else if (report.LocomotionCandidateReady && !report.ReadyForRsc7Bake)
            {
                log?.Invoke(
                    "[RDR-ANIM] LOCOMOTION CANDIDATE: decoder passed on a creature locomotion candidate, " +
                    "but authoritative metadata/track mapping is still required before writing the first production RSC7 YCD.");
            }

            WriteAuthoritativeGaitRsc7BakeManifest(report, log);

            // Do not serialize runtime CodeX object references.
            foreach (var e in report.AnimationEntries)
            {
                e.RuntimeAnimation = null;
                e.RuntimeDictionary = null;
            }

            File.WriteAllText(
                report.OutputPath,
                JsonSerializer.Serialize(
                    report,
                    new JsonSerializerOptions { WriteIndented = true }));

            log?.Invoke(
                $"[RDR-ANIM] Summary: ycdClips={report.Clips:N0}, animations={report.Animations:N0}, " +
                $"selected={report.SelectedCandidate?.Name ?? "(none)"}, " +
                $"targetMatch={(report.SelectedCandidate?.TargetAnimalMatch == true ? "YES" : "NO")}, " +
                $"decodeProbe={(report.EvaluationProbeSuccess ? "YES" : "NO")}, " +
                $"locomotionCandidate={(report.LocomotionCandidateReady ? "YES" : "NO")}, " +
                $"gaitMegaAuthoritative={(report.AuthoritativeGaitMegaAuthoritative ? "YES" : "NO")}, " +
                $"trackMap={(report.Rsc7TrackMapWritten ? "YES" : "NO")}, " +
                $"trackMapAuthoritative={(report.Rsc7TrackMapAuthoritative ? "YES" : "NO")}, " +
                $"trackMapUnresolvedIds={report.Rsc7TrackMapUnresolvedBoneIds:N0}, " +
                $"boneIdSemanticProbe={(report.Rsc8BoneIdSemanticProbeWritten ? "YES" : "NO")}, " +
                $"boneIdRuntimeHits={report.Rsc8BoneIdSemanticRuntimeHits:N0}, " +
                $"seedBonesMap={(report.Rsc8SeedBoneMapProbeWritten ? "YES" : "NO")}, " +
                $"seedBonesMapHits={report.Rsc8SeedBoneMapPriorUnresolvedHits:N0}, " +
                $"seedBonesMapRemaining={report.Rsc8SeedBoneMapRemainingUnresolvedIds:N0}, " +
                $"mappingNamespace={(report.Rsc8MappingNamespaceProbeWritten ? "YES" : "NO")}, " +
                $"rotationNamespace={report.Rsc8MappingNamespaceRotationIds:N0}, " +
                $"mappingBlockHits={report.Rsc8MappingNamespaceUnresolvedValueHits:N0}, " +
                $"mappingStructure={(report.Rsc8MappingStructureProbeWritten ? "YES" : "NO")}, " +
                $"mappingVectors={report.Rsc8MappingStructureIntegralVectors:N0}, " +
                $"permutationCandidates={report.Rsc8MappingStructurePermutationCandidates:N0}, " +
                $"bestAnchorMatches={report.Rsc8MappingStructureBestAnchorMatches:N0}/{report.Rsc8MappingStructureAnchorTotal:N0}, " +
                $"rigCensus={(report.Rsc8AnimationRigCensusWritten ? "YES" : "NO")}, " +
                $"rigSkeletons={report.Rsc8AnimationRigSkeletonsLoaded:N0}, " +
                $"rigBest={report.Rsc8AnimationRigBestRotationMatches:N0}/{report.Rsc8MappingNamespaceRotationIds:N0}, " +
                $"rigPerfect={report.Rsc8AnimationRigPerfectCandidates:N0}, " +
                $"nameCensus={(report.Rsc8AnimationBoneNameCensusWritten ? "YES" : "NO")}, " +
                $"nameAnchors={report.Rsc8AnimationBoneNameAnchorExactMatches:N0}/{report.Rsc8AnimationBoneNameAnchorTotal:N0}, " +
                $"nameAltLinks={report.Rsc8AnimationBoneNameUniqueAlternateLinks:N0}/{report.Rsc8AnimationBoneNameAlternateTotal:N0}, " +
                $"nameCollisions={report.Rsc8AnimationBoneNameCollisionTargets:N0}, " +
                $"runtimeBoneProbePackage={(report.Rdr2RuntimeBoneIndexProbePackageWritten ? "YES" : "NO")}, " +
                $"runtimeBoneProbeIds={report.Rdr2RuntimeBoneIndexProbeRotationIds:N0}, " +
                $"runtimeBoneProbeAnchors={report.Rdr2RuntimeBoneIndexProbeAnchorIds:N0}, " +
                $"positionSig={(report.Rsc8AnimationPositionSignatureProbeWritten ? "YES" : "NO")}, " +
                $"positionAnchorMatches={report.Rsc8AnimationPositionAnchorMatches:N0}/{report.Rsc8AnimationPositionAnchorRows:N0}, " +
                $"positionAltLinks={report.Rsc8AnimationPositionUniqueAlternateLinks:N0}/{report.Rsc8AnimationPositionAlternateRows:N0}, " +
                $"positionCollisions={report.Rsc8AnimationPositionCollisionTargets:N0}, " +
                $"globalPosition={(report.Rsc8AnimationGlobalPositionProbeWritten ? "YES" : "NO")}, " +
                $"globalPositionAnchors={report.Rsc8AnimationGlobalPositionAnchorMatches:N0}/{report.Rsc8AnimationGlobalPositionAnchorRows:N0}, " +
                $"globalAssigned={report.Rsc8AnimationGlobalPositionAssignedRows:N0}, " +
                $"globalWithin2p5mm={report.Rsc8AnimationGlobalPositionWithin0025:N0}, " +
                $"globalAssignedNearest={report.Rsc8AnimationGlobalPositionAssignedNearest:N0}, " +
                $"globalAmbiguous={report.Rsc8AnimationGlobalPositionAmbiguousRows:N0}, " +
                $"temporalRotation={(report.Rsc8AnimationTemporalRotationFingerprintWritten ? "YES" : "NO")}, " +
                $"temporalAnimations={report.Rsc8AnimationTemporalRotationFingerprintAnimations:N0}, " +
                $"temporalIds={report.Rsc8AnimationTemporalRotationFingerprintUniqueRotationIds:N0}, " +
                $"temporalAnchors={report.Rsc8AnimationTemporalRotationFingerprintDirectAnchorIds:N0}, " +
                $"temporalAlternates={report.Rsc8AnimationTemporalRotationFingerprintAlternateIds:N0}, " +
                $"temporalQSamples={report.Rsc8AnimationTemporalRotationFingerprintValidQuaternionSamples:N0}, " +
                $"staticRotation={(report.Rsc8StaticRotationBindProbeWritten ? "YES" : "NO")}, " +
                $"staticRotationAnchors={report.Rsc8StaticRotationBindAnchorTop1:N0}/{report.Rsc8StaticRotationBindStaticAnchorRows:N0}, " +
                $"staticRotationAlt={report.Rsc8StaticRotationBindAlternateRows:N0}, " +
                $"staticRotationAssigned={report.Rsc8StaticRotationBindAssignedRows:N0}, " +
                $"staticRotationAmbiguous={report.Rsc8StaticRotationBindAmbiguousRows:N0}, " +
                $"combinedStatic={(report.Rsc8CombinedStaticTransformProbeWritten ? "YES" : "NO")}, " +
                $"combinedAnchors={report.Rsc8CombinedStaticTransformAnchorTop1:N0}/{report.Rsc8CombinedStaticTransformCalibrationRows:N0}, " +
                $"combinedAssigned={report.Rsc8CombinedStaticTransformAssignedRows:N0}, " +
                $"combinedBest={report.Rsc8CombinedStaticTransformAssignedBest:N0}, " +
                $"combinedAmbiguous={report.Rsc8CombinedStaticTransformAmbiguousRows:N0}, " +
                $"combinedHighConfidence={report.Rsc8CombinedStaticTransformHighConfidenceRows:N0}, " +
                $"readyForRsc7Bake={(report.ReadyForRsc7Bake ? "YES" : "NO")}, " +
                $"bakeManifest={(report.Rsc7BakeManifestWritten ? "YES" : "NO")}");
            log?.Invoke($"[RDR-ANIM] Report: {report.OutputPath}");

            return report;
        }

        private static void CaptureClips(
            Rsc8ClipDictionary clips,
            string sourceYcdPath,
            Rdr2AnimationDiscoveryReport report,
            Action<string> log)
        {
            foreach (var clip in clips.Clips ?? Array.Empty<Rsc8Clip>())
            {
                if (clip == null) continue;

                var item = new Rdr2ClipInfo
                {
                    Name = clip.Name,
                    Type = clip.Type.ToString(),
                    NameHash = clip.NameHash.ToString(),
                    DictHash = clip.DictHash.ToString(),
                    SourceYcdPath = sourceYcdPath,
                };

                if (clip is Rsc8ClipSingle single)
                {
                    item.AnimationHashes.Add(single.AnimationHash.ToString());
                    item.StartTime = single.StartTime;
                    item.EndTime = single.EndTime;
                    item.Speed = single.Speed;
                }
                else if (clip is Rsc8ClipMulti multi &&
                         multi.Parts.Items != null)
                {
                    foreach (var part in multi.Parts.Items)
                    {
                        if (part?.Clips.Items == null) continue;
                        foreach (var sub in part.Clips.Items)
                        {
                            if (sub == null) continue;
                            item.AnimationHashes.Add(sub.AnimationHash.ToString());
                        }
                    }
                }

                report.ClipEntries.Add(item);
            }

            foreach (var clip in report.ClipEntries.Take(20))
            {
                log?.Invoke(
                    $"[RDR-ANIM] clip type={clip.Type} name={clip.Name ?? "(unknown)"} " +
                    $"animations={string.Join(",", clip.AnimationHashes.Take(4))}");
            }
        }

        private static void AddDictionary(
            Rsc8AnimDictionary dict,
            string kind,
            string path,
            HashSet<ushort> skeletonTags,
            Rdr2AnimationDiscoveryReport report,
            HashSet<string> seen,
            Action<string> log)
        {
            if (dict == null) return;

            report.DictionarySources.Add(new Rdr2AnimationDictionaryInfo
            {
                Kind = kind,
                Name = dict.Name,
                Hash = dict.NameHash.ToString(),
                Path = path,
                Animations = dict.Animations?.Length ?? 0,
            });

            log?.Invoke(
                $"[RDR-ANIM] dictionary kind={kind} name={dict.Name ?? "(unknown)"} " +
                $"animations={(dict.Animations?.Length ?? 0):N0} path={path ?? "(embedded)"}");

            foreach (var anim in dict.Animations ?? Array.Empty<Rsc8Anim>())
            {
                if (anim == null) continue;

                var key = $"{dict.Name}|{anim.Name}|{anim.Signature:X8}|{anim.FrameCount}";
                if (!seen.Add(key)) continue;

                var info = InspectAnimation(anim, dict.Name, path, skeletonTags);
                info.RuntimeDictionary = dict;
                report.AnimationEntries.Add(info);
            }
        }

        private static Rdr2AnimationEntry InspectAnimation(
            Rsc8Anim anim,
            string dictionaryName,
            string path,
            HashSet<ushort> skeletonTags)
        {
            var info = new Rdr2AnimationEntry
            {
                Key = $"{dictionaryName}|{anim.Name}|{anim.Signature:X8}|{anim.FrameCount}",
                Name = anim.Name,
                DictionaryName = dictionaryName,
                SourcePath = path,
                FrameCount = anim.FrameCount,
                Duration = anim.Duration,
                SequenceSize = anim.SequenceSize,
                Sequences = anim.Sequences.Items?.Length ?? 0,
                Tracks = anim.BoneIds.Items?.Length ?? 0,
                Flags = anim.Flags,
                Signature = anim.Signature,
                RuntimeAnimation = anim,
            };

            var boneIds = anim.BoneIds.Items ?? Array.Empty<Rsc8AnimBoneId>();
            var unique = boneIds
                .Where(x => x.BoneId != 0)
                .Select(x => x.BoneId)
                .Distinct()
                .ToArray();

            info.UniqueBoneIds = unique.Length;
            info.MatchedSkeletonTags = unique.Count(skeletonTags.Contains);
            info.MissingSkeletonTags = unique.Length - info.MatchedSkeletonTags;
            info.RootPositionTracks = boneIds.Count(x => x.TrackId == 5);
            info.RootRotationTracks = boneIds.Count(x => x.TrackId == 6);

            var typeIds = new Dictionary<byte, int>();
            var trackIds = new Dictionary<byte, int>();
            foreach (var boneId in boneIds)
            {
                typeIds[boneId.TypeId] = typeIds.TryGetValue(boneId.TypeId, out var a) ? a + 1 : 1;
                trackIds[boneId.TrackId] = trackIds.TryGetValue(boneId.TrackId, out var b) ? b + 1 : 1;
            }
            info.TypeIdCounts = typeIds.ToDictionary(x => x.Key.ToString(), x => x.Value);
            info.TrackIdCounts = trackIds.ToDictionary(x => x.Key.ToString(), x => x.Value);

            var channelCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var seq in anim.Sequences.Items ?? Array.Empty<Rsc8AnimSequence>())
            {
                if (seq?.Tracks == null) continue;
                foreach (var track in seq.Tracks)
                {
                    if (track?.Channels == null) continue;
                    foreach (var channel in track.Channels)
                    {
                        if (channel == null) continue;
                        var name = channel.Type.ToString();
                        channelCounts[name] = channelCounts.TryGetValue(name, out var count)
                            ? count + 1
                            : 1;
                        if (channel.Type == Rsc8AnimChannelType.IncrementalFloat)
                            info.IncrementalFloatChannels++;
                    }
                }
            }
            info.ChannelTypeCounts = channelCounts;

            return info;
        }

        private static void RankAnimations(
            Rdr2AnimationDiscoveryReport report,
            string pedName)
        {
            var animalTokens = GetAnimalTokens(pedName);

            foreach (var anim in report.AnimationEntries)
            {
                var context = string.Join("|", new[]
                {
                    anim.Name ?? string.Empty,
                    anim.DictionaryName ?? string.Empty,
                    anim.SourcePath ?? string.Empty,
                }).ToLowerInvariant();

                var score = ScoreLocomotionText(context, animalTokens);
                var targetAnimalMatch = HasTargetAnimalEvidence(context, animalTokens);

                // v0.6.7: target-species identity outranks generic mammal locomotion.
                // v0.6.6 proved that a dog clip can have excellent skeleton coverage
                // and still be the wrong animal for the deer pipeline.
                if (targetAnimalMatch) score += 500;

                if (anim.FrameCount > 1) score += 15;
                if (anim.Duration >= 0.2f && anim.Duration <= 12.0f) score += 10;

                var coverage = anim.UniqueBoneIds <= 0
                    ? 0.0
                    : (double)anim.MatchedSkeletonTags / anim.UniqueBoneIds;

                if (anim.UniqueBoneIds == 0)
                {
                    // Root-motion helper tracks are useful later, but are not sufficient
                    // to prove a full creature locomotion animation by themselves.
                    score -= 120;
                }
                else
                {
                    score += (int)Math.Round(coverage * 80.0);
                    score += Math.Min(50, anim.MatchedSkeletonTags);
                    score -= Math.Min(80, anim.MissingSkeletonTags * 2);
                }

                var isLocomotion = HasLocomotionEvidence(context) &&
                                   !HasInteractionOnlyEvidence(context);

                report.RankedCandidates.Add(new Rdr2AnimationCandidate
                {
                    Key = anim.Key,
                    Score = score,
                    Name = anim.Name,
                    DictionaryName = anim.DictionaryName,
                    SourcePath = anim.SourcePath,
                    FrameCount = anim.FrameCount,
                    Duration = anim.Duration,
                    Tracks = anim.Tracks,
                    UniqueBoneIds = anim.UniqueBoneIds,
                    MatchedSkeletonTags = anim.MatchedSkeletonTags,
                    MissingSkeletonTags = anim.MissingSkeletonTags,
                    IncrementalFloatChannels = anim.IncrementalFloatChannels,
                    SkeletonCoverage = coverage,
                    IsLocomotionLike = isLocomotion,
                    TargetAnimalMatch = targetAnimalMatch,
                });
            }

            report.RankedCandidates = report.RankedCandidates
                .OrderByDescending(x => x.Score)
                .ThenByDescending(x => x.SkeletonCoverage)
                .ThenByDescending(x => x.FrameCount)
                .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static void ProbeEvaluation(
            Rsc8Anim anim,
            Rdr2AnimationCandidate candidate,
            Rdr2AnimationDiscoveryReport report,
            Action<string> log)
        {
            try
            {
                if (anim.Sequences.Items == null ||
                    anim.Sequences.Items.Length == 0 ||
                    anim.BoneIds.Items == null ||
                    anim.BoneIds.Items.Length == 0)
                    return;

                var sampleFrames = new[]
                {
                    0,
                    Math.Max(0, anim.FrameCount / 2),
                    Math.Max(0, anim.FrameCount - 1),
                }
                .Distinct()
                .ToArray();

                var tracks = Math.Min(anim.BoneIds.Items.Length, 16);
                var finiteValues = 0;
                var samples = 0;

                var sequenceSize = Math.Max(1, (int)anim.SequenceSize);

                foreach (var frameIndex in sampleFrames)
                {
                    var sequenceIndex = Math.Min(
                        anim.Sequences.Items.Length - 1,
                        frameIndex / sequenceSize);
                    var localFrame = frameIndex % sequenceSize;
                    var seq = anim.Sequences.Items[sequenceIndex];
                    if (seq?.Tracks == null) continue;
                    localFrame = Math.Min(localFrame, Math.Max(0, seq.FrameCount - 1));

                    for (var trackIndex = 0;
                         trackIndex < Math.Min(tracks, seq.Tracks.Length);
                         trackIndex++)
                    {
                        var track = seq.Tracks[trackIndex];
                        if (track == null) continue;
                        var value = track.EvaluateVector(localFrame);
                        samples++;
                        if (IsFinite(value)) finiteValues++;
                    }
                }

                report.EvaluationSamples = samples;
                report.EvaluationFiniteSamples = finiteValues;
                report.EvaluationProbeSuccess =
                    samples > 0 && finiteValues == samples;

                log?.Invoke(
                    $"[RDR-ANIM] Decode probe '{candidate.Name}': " +
                    $"samples={samples:N0}, finite={finiteValues:N0}, " +
                    $"success={(report.EvaluationProbeSuccess ? "YES" : "NO")}");
            }
            catch (Exception ex)
            {
                report.EvaluationProbeError = $"{ex.GetType().Name}: {ex.Message}";
                log?.Invoke($"[RDR-ANIM] Decode probe failed: {report.EvaluationProbeError}");
            }
        }

        private static bool IsFinite(Vector4 v) =>
            float.IsFinite(v.X) &&
            float.IsFinite(v.Y) &&
            float.IsFinite(v.Z) &&
            float.IsFinite(v.W);

        private static void DiscoverLocomotionYcdGraphs(
            Rpf8FileManager manager,
            string initialYcdPath,
            string pedName,
            HashSet<ushort> skeletonTags,
            Rdr2AnimationDiscoveryReport report,
            HashSet<string> seen,
            Action<string> log)
        {
            var dfm = manager.DataFileMgr;
            var animalTokens = GetAnimalTokens(pedName);
            var ranked = manager.EntryDict.Values
                .OfType<Rpf8FileEntry>()
                .Where(x => x.FileExtId == Rpf8FileExt.ycd)
                .Where(x => !string.Equals(x.Path, initialYcdPath, StringComparison.OrdinalIgnoreCase))
                .Select(x =>
                {
                    var text = ((x.Path ?? string.Empty) + "|" + (x.Name ?? string.Empty)).ToLowerInvariant();
                    return new
                    {
                        Entry = x,
                        Score = ScoreLocomotionText(text, animalTokens),
                        TargetMatch = HasTargetAnimalEvidence(text, animalTokens),
                    };
                })
                .Where(x => x.Score > 0)
                .OrderByDescending(x => x.TargetMatch)
                .ThenByDescending(x => x.Score)
                .ThenBy(x => x.Entry.Path, StringComparer.OrdinalIgnoreCase)
                .Take(160)
                .ToArray();

            report.LocomotionYcdsScanned = ranked.Length;
            var detailed = 0;

            foreach (var candidate in ranked)
            {
                if (detailed >= 60) break;

                try
                {
                    var ycd = manager.LoadFilePack<YcdFile>(candidate.Entry);
                    var clips = ycd?.Clips;
                    if (clips == null) continue;
                    report.LocomotionYcdsLoaded++;

                    var contentText = BuildClipContentText(clips);
                    var contentScore = ScoreLocomotionText(contentText, animalTokens);
                    var totalScore = candidate.Score + contentScore;

                    report.LocomotionYcdCandidates.Add(new Rdr2LocomotionYcdCandidate
                    {
                        Path = candidate.Entry.Path,
                        Name = clips.Name,
                        PathScore = candidate.Score,
                        ContentScore = contentScore,
                        TotalScore = totalScore,
                        TargetAnimalMatch = candidate.TargetMatch || HasTargetAnimalEvidence(contentText, animalTokens),
                        Clips = clips.Clips?.Length ?? 0,
                        AnimMapEntries = (int)clips.AnimMapCount,
                    });

                    if (totalScore < 120 || HasInteractionOnlyEvidence(contentText))
                        continue;

                    detailed++;
                    report.LocomotionDiscoveryUsed = true;
                    CaptureClips(clips, candidate.Entry.Path, report, log: null);

                    if (clips.AnimDicts.Items != null)
                    {
                        for (var i = 0; i < clips.AnimDicts.Items.Length; i++)
                        {
                            var dict = clips.AnimDicts.Items[i];
                            if (dict == null) continue;
                            report.AnimationDictionaries++;
                            AddDictionary(
                                dict,
                                $"locomotion-embedded:{i}",
                                candidate.Entry.Path,
                                skeletonTags,
                                report,
                                seen,
                                log: null);
                        }
                    }

                    if (clips.AnimDictImports.Items != null)
                    {
                        foreach (var import in clips.AnimDictImports.Items)
                        {
                            var yadEntry = dfm?.TryGetStreamEntry(import.Hash, Rpf8FileExt.yad);
                            if (yadEntry == null) continue;
                            var yad = manager.LoadFilePack<YadFile>(yadEntry);
                            var dict = yad?.Anims;
                            if (dict == null) continue;
                            report.AnimationDictionaries++;
                            AddDictionary(
                                dict,
                                "locomotion-import",
                                candidate.Entry.Path + " -> " + yadEntry.Path,
                                skeletonTags,
                                report,
                                seen,
                                log: null);
                        }
                    }
                }
                catch (Exception ex)
                {
                    report.LocomotionScanErrors++;
                    if (report.LocomotionScanErrors <= 5)
                        log?.Invoke($"[RDR-ANIM] locomotion YCD scan skipped '{candidate.Entry.Path}': {ex.GetType().Name}: {ex.Message}");
                }
            }

            report.LocomotionYcdCandidates = report.LocomotionYcdCandidates
                .OrderByDescending(x => x.TotalScore)
                .ThenBy(x => x.Path, StringComparer.OrdinalIgnoreCase)
                .Take(40)
                .ToList();

            log?.Invoke(
                $"[RDR-ANIM] Locomotion discovery: rankedYcds={report.LocomotionYcdsScanned:N0}, " +
                $"loaded={report.LocomotionYcdsLoaded:N0}, detailedGraphs={detailed:N0}, " +
                $"scanErrors={report.LocomotionScanErrors:N0}");

            foreach (var item in report.LocomotionYcdCandidates.Take(15))
            {
                log?.Invoke(
                    $"[RDR-ANIM] loco-ycd score={item.TotalScore,4} target={(item.TargetAnimalMatch ? "YES" : "NO")} path={item.Path} " +
                    $"name={item.Name ?? "(unknown)"} clips={item.Clips:N0} animMap={item.AnimMapEntries:N0}");
            }
        }

        private static void ResolveMovementClipSetReference(
            Rpf8FileManager manager,
            IReadOnlyDictionary<string, string> animationMetadata,
            Rdr2AnimationDiscoveryReport report,
            Action<string> log)
        {
            if (manager == null || report == null) return;

            if (animationMetadata == null ||
                !animationMetadata.TryGetValue("MovementClipSet", out var rawValue) ||
                string.IsNullOrWhiteSpace(rawValue))
            {
                log?.Invoke("[RDR-ANIM] MovementClipSet metadata was not captured; exact movement-reference resolution skipped.");
                return;
            }

            report.MovementClipSetName = rawValue;
            report.MovementClipSetHashParsed =
                TryParseCollisionHash(rawValue, out var requestedHash);

            if (!report.MovementClipSetHashParsed)
                requestedHash = new JenkHash(rawValue.ToLowerInvariant()).Hash;

            report.MovementClipSetHash = requestedHash;

            log?.Invoke(
                $"[RDR-ANIM] MovementClipSet probe: value={rawValue} hash={FormatHash(requestedHash)} " +
                $"parsedCollision={(report.MovementClipSetHashParsed ? "YES" : "NO")}");

            if (requestedHash == 0)
                return;

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void AddMatch(List<Rdr2MovementClipSetMatch> target, string kind, Rpf8FileEntry entry, string evidence)
            {
                if (entry == null) return;
                var key = $"{kind}|{entry.Path}|{evidence}";
                if (!seen.Add(key)) return;
                target.Add(new Rdr2MovementClipSetMatch
                {
                    Kind = kind,
                    Path = entry.Path,
                    Name = entry.Name,
                    FileHash = entry.FileHash.Hash,
                    Evidence = evidence,
                });
            }

            foreach (var entry in manager.EntryDict.Values
                .OfType<Rpf8FileEntry>()
                .Where(x => x.FileHash.Hash == requestedHash))
            {
                AddMatch(report.MovementClipSetDirectMatches, "archive-file-hash", entry, "FileHash exact match");
            }

            var dfm = manager.DataFileMgr;
            if (dfm != null && typeof(Rpf8FileExt).IsEnum)
            {
                foreach (Rpf8FileExt ext in Enum.GetValues(typeof(Rpf8FileExt)))
                {
                    try
                    {
                        var entry = dfm.TryGetStreamEntry(new JenkHash(requestedHash), ext);
                        if (entry != null)
                            AddMatch(report.MovementClipSetDirectMatches, "stream-hash", entry, $"TryGetStreamEntry ext={ext}");
                    }
                    catch
                    {
                        // Some extension/data-file combinations are not stream-backed.
                    }
                }
            }

            // Search the already-ranked target-animal YCD set for an internal hash edge.
            // MovementClipSet may identify a dictionary/clip-set object rather than the physical YCD file name.
            var candidatePaths = report.LocomotionYcdCandidates
                .Where(x => x.TargetAnimalMatch)
                .Select(x => x.Path)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(80)
                .ToArray();

            foreach (var path in candidatePaths)
            {
                try
                {
                    var entry = manager.EntryDict.Values
                        .OfType<Rpf8FileEntry>()
                        .FirstOrDefault(x => string.Equals(x.Path, path, StringComparison.OrdinalIgnoreCase));
                    if (entry == null) continue;

                    var ycd = manager.LoadFilePack<YcdFile>(entry);
                    var clips = ycd?.Clips;
                    if (clips == null) continue;

                    if (!string.IsNullOrWhiteSpace(clips.Name))
                    {
                        var nameHash = new JenkHash(clips.Name.ToLowerInvariant()).Hash;
                        if (nameHash == requestedHash)
                            AddMatch(report.MovementClipSetYcdMatches, "ycd-dictionary-name", entry, $"Jenkins(clips.Name)={FormatHash(nameHash)}");
                    }

                    foreach (var memberMatch in FindHashMembers(clips, requestedHash, maxDepth: 2, maxNodes: 256))
                    {
                        AddMatch(report.MovementClipSetYcdMatches, "ycd-internal-hash", entry, memberMatch);
                    }
                }
                catch (Exception ex)
                {
                    report.MovementClipSetProbeErrors++;
                    if (report.MovementClipSetProbeErrors <= 3)
                        log?.Invoke($"[RDR-ANIM] MovementClipSet YCD probe skipped '{path}': {ex.GetType().Name}: {ex.Message}");
                }
            }

            // If neither the physical archive nor the YCD internals resolve the hash, inspect the
            // enabled DataFileMgr object graph. This is bounded and diagnostic: it helps identify
            // the CodeX metadata container that owns the MovementClipSet hash without guessing a type.
            if (report.MovementClipSetDirectMatches.Count == 0 &&
                report.MovementClipSetYcdMatches.Count == 0 &&
                dfm?.EnabledDataFiles != null)
            {
                try
                {
                    report.MovementClipSetDataFileMatches.AddRange(
                        FindHashMembers(dfm.EnabledDataFiles, requestedHash, maxDepth: 5, maxNodes: 12000)
                            .Take(40));
                }
                catch (Exception ex)
                {
                    report.MovementClipSetProbeErrors++;
                    log?.Invoke($"[RDR-ANIM] MovementClipSet DataFileMgr probe failed: {ex.GetType().Name}: {ex.Message}");
                }
            }

            report.MovementClipSetAuthoritativeYcd = report.MovementClipSetYcdMatches.Count > 0;

            log?.Invoke(
                $"[RDR-ANIM] MovementClipSet result: direct={report.MovementClipSetDirectMatches.Count:N0}, " +
                $"ycd={report.MovementClipSetYcdMatches.Count:N0}, dataFileHints={report.MovementClipSetDataFileMatches.Count:N0}, " +
                $"authoritativeYcd={(report.MovementClipSetAuthoritativeYcd ? "YES" : "NO")}, errors={report.MovementClipSetProbeErrors:N0}");

            foreach (var match in report.MovementClipSetDirectMatches.Take(10))
                log?.Invoke($"[RDR-ANIM] movement-direct kind={match.Kind} path={match.Path} evidence={match.Evidence}");

            foreach (var match in report.MovementClipSetYcdMatches.Take(10))
                log?.Invoke($"[RDR-ANIM] movement-ycd kind={match.Kind} path={match.Path} evidence={match.Evidence}");

            foreach (var hint in report.MovementClipSetDataFileMatches.Take(10))
                log?.Invoke($"[RDR-ANIM] movement-datafile {hint}");
        }

        private static void ProbeMovementMetadataContainers(
            Rpf8FileManager manager,
            IReadOnlyDictionary<string, string> animationMetadata,
            Rdr2AnimationDiscoveryReport report,
            Action<string> log)
        {
            if (manager == null || report == null) return;

            var dfm = manager.DataFileMgr;
            if (dfm?.EnabledDataFiles == null)
            {
                log?.Invoke("[RDR-ANIM] Movement metadata introspection skipped: EnabledDataFiles unavailable.");
                return;
            }

            if (animationMetadata != null &&
                animationMetadata.TryGetValue("MotionTaskDataSetName", out var motionTaskName) &&
                !string.IsNullOrWhiteSpace(motionTaskName))
            {
                report.MotionTaskDataSetName = motionTaskName;
                report.MotionTaskDataSetHash = new JenkHash(motionTaskName.Trim().ToLowerInvariant()).Hash;
            }

            static bool IsInterestingTypeName(string key)
            {
                if (string.IsNullOrWhiteSpace(key)) return false;
                return key.IndexOf("CLIP", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       key.IndexOf("MOTION", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       key.IndexOf("MOVE", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       key.IndexOf("ANIM", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       key.IndexOf("TASK", StringComparison.OrdinalIgnoreCase) >= 0;
            }

            static bool IsRelevantPath(string text)
            {
                if (string.IsNullOrWhiteSpace(text)) return false;
                return text.IndexOf("deer", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       text.IndexOf("buck", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       text.IndexOf("doe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       text.IndexOf("animal", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       text.IndexOf("mammal", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       text.IndexOf("clip", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       text.IndexOf("motion", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       text.IndexOf("move", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       text.IndexOf("task", StringComparison.OrdinalIgnoreCase) >= 0;
            }

            var keys = dfm.EnabledDataFiles.Keys
                .Where(IsInterestingTypeName)
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            log?.Invoke(
                $"[RDR-ANIM] Movement metadata introspection: enabledTypes={dfm.EnabledDataFiles.Count:N0}, " +
                $"interestingTypes={keys.Length:N0}, MotionTaskDataSetName={report.MotionTaskDataSetName ?? "(none)"}, " +
                $"motionHash={FormatHash(report.MotionTaskDataSetHash)}");

            foreach (var key in keys)
            {
                object container = null;
                try
                {
                    container = dfm.EnabledDataFiles[key];
                }
                catch
                {
                    continue;
                }

                var enumerable = container as IEnumerable;
                var items = new List<object>();
                if (enumerable != null)
                {
                    try
                    {
                        foreach (var item in enumerable)
                        {
                            if (item != null) items.Add(item);
                            if (items.Count >= 2048) break;
                        }
                    }
                    catch
                    {
                    }
                }

                var containerType = container?.GetType().FullName ?? "null";
                var itemType = items.FirstOrDefault()?.GetType().FullName ?? "(empty)";
                var typeLine = $"type={key} count={items.Count:N0} container={containerType} itemType={itemType}";
                report.MovementMetadataDataFileTypes.Add(typeLine);
                log?.Invoke($"[RDR-ANIM] movement-meta-type {typeLine}");

                var entryLines = new List<(int Score, string Text)>();
                foreach (var item in items)
                {
                    if (item is Rpf8FileEntry entry)
                    {
                        var path = entry.Path ?? string.Empty;
                        var name = entry.Name ?? string.Empty;
                        var score = 0;
                        if (IsRelevantPath(path) || IsRelevantPath(name)) score += 100;
                        if (entry.FileHash.Hash == report.MovementClipSetHash && report.MovementClipSetHash != 0) score += 1000;
                        if (entry.FileHash.Hash == report.MotionTaskDataSetHash && report.MotionTaskDataSetHash != 0) score += 900;
                        if (key.Equals("CLIP_SETS_FILE", StringComparison.OrdinalIgnoreCase)) score += 60;
                        if (key.Equals("MOTION_TASK_DATA_FILE", StringComparison.OrdinalIgnoreCase)) score += 60;

                        entryLines.Add((score,
                            $"type={key} path={path} name={name} fileHash={FormatHash(entry.FileHash.Hash)} clr={item.GetType().FullName}"));
                    }
                    else
                    {
                        entryLines.Add((0,
                            $"type={key} clr={item.GetType().FullName} value={SafeDiagnosticText(item)}"));
                    }
                }

                foreach (var row in entryLines
                    .OrderByDescending(x => x.Score)
                    .ThenBy(x => x.Text, StringComparer.OrdinalIgnoreCase)
                    .Take(20))
                {
                    report.MovementMetadataEntries.Add(row.Text);
                    log?.Invoke($"[RDR-ANIM] movement-meta-entry {row.Text}");
                }
            }

            Type[] rdrTypes;
            try
            {
                rdrTypes = typeof(RDR2Game).Assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                rdrTypes = ex.Types.Where(x => x != null).ToArray();
            }
            catch
            {
                rdrTypes = Array.Empty<Type>();
            }

            var parserTypes = rdrTypes
                .Where(t =>
                {
                    var n = t.FullName ?? t.Name ?? string.Empty;
                    return n.IndexOf("ClipSet", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           n.IndexOf("MotionTask", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           n.IndexOf("MoveNetwork", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           n.IndexOf("Locomotion", StringComparison.OrdinalIgnoreCase) >= 0;
                })
                .OrderBy(t => t.FullName, StringComparer.OrdinalIgnoreCase)
                .Take(100)
                .Select(t => t.FullName ?? t.Name)
                .ToArray();

            report.MovementMetadataParserTypes.AddRange(parserTypes);
            foreach (var typeName in parserTypes.Take(40))
                log?.Invoke($"[RDR-ANIM] movement-parser-type {typeName}");

            var managerMethods = manager.GetType()
                .GetMethods(BindingFlags.Instance | BindingFlags.Public)
                .Where(m =>
                    m.Name.IndexOf("Load", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    m.Name.IndexOf("Extract", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    m.Name.IndexOf("File", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    m.Name.IndexOf("Data", StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(m => m.GetParameters().Length)
                .Take(80)
                .Select(m =>
                {
                    var generic = m.IsGenericMethodDefinition
                        ? $"<{string.Join(",", m.GetGenericArguments().Select(x => x.Name))}>"
                        : string.Empty;
                    var args = string.Join(", ", m.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"));
                    return $"{m.ReturnType.Name} {m.Name}{generic}({args})";
                })
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            report.MovementMetadataManagerMethods.AddRange(managerMethods);
            foreach (var methodLine in managerMethods.Take(40))
                log?.Invoke($"[RDR-ANIM] movement-manager-method {methodLine}");
        }

        private static void ProbeMovementMetadataContent(
            Rpf8FileManager manager,
            IReadOnlyDictionary<string, string> animationMetadata,
            Rdr2AnimationDiscoveryReport report,
            Action<string> log)
        {
            if (manager == null || report == null) return;

            var dfm = manager.DataFileMgr;
            if (dfm?.EnabledDataFiles == null)
            {
                log?.Invoke("[RDR-ANIM] Movement metadata XML/content probe skipped: EnabledDataFiles unavailable.");
                return;
            }

            // v0.6.9 proved that the movement identifiers live behind metadata containers rather
            // than as direct YCD/file hashes. v0.7.0 therefore asks CodeX to materialize the
            // effective metadata files as XML and searches the decoded content, not the archive name.
            var focusTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "CLIP_SETS_FILE",
                "MOTION_SETS_FILE",
                "MOTION_TASK_DATA_FILE",
                "TASK_LOCO_FILE",
                "ANIMAL_TUNING_FILE",
                "DEFAULT_TASK_DATA_FILE",
                "PED_TASK_DATA_FILE",
                "STRAFE_ANIMATION_FILE",
            };

            var movementRaw = report.MovementClipSetName?.Trim() ?? string.Empty;
            var movementHex = report.MovementClipSetHash != 0
                ? $"0x{report.MovementClipSetHash:X8}"
                : string.Empty;
            var movementHexBare = report.MovementClipSetHash != 0
                ? $"{report.MovementClipSetHash:X8}"
                : string.Empty;
            var movementDecimal = report.MovementClipSetHash != 0
                ? report.MovementClipSetHash.ToString(CultureInfo.InvariantCulture)
                : string.Empty;

            var motionName = report.MotionTaskDataSetName?.Trim() ?? string.Empty;
            var motionHex = report.MotionTaskDataSetHash != 0
                ? $"0x{report.MotionTaskDataSetHash:X8}"
                : string.Empty;
            var motionHexBare = report.MotionTaskDataSetHash != 0
                ? $"{report.MotionTaskDataSetHash:X8}"
                : string.Empty;

            var animalTokens = GetAnimalTokens(report.PedName)
                .Concat(new[] { "deer", "buck", "doe", "animal", "mammal" })
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var targetYcdNames = report.LocomotionYcdCandidates
                .Where(x => x.TargetAnimalMatch && !string.IsNullOrWhiteSpace(x.Name))
                .Select(x => x.Name)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(80)
                .ToArray();

            static bool ContainsIgnoreCase(string text, string token) =>
                !string.IsNullOrWhiteSpace(text) &&
                !string.IsNullOrWhiteSpace(token) &&
                text.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;

            bool ContainsMovementId(string text) =>
                ContainsIgnoreCase(text, movementRaw) ||
                ContainsIgnoreCase(text, movementHex) ||
                ContainsIgnoreCase(text, movementHexBare) ||
                ContainsIgnoreCase(text, movementDecimal);

            bool ContainsMotionTaskId(string text) =>
                ContainsIgnoreCase(text, motionName) ||
                ContainsIgnoreCase(text, motionHex) ||
                ContainsIgnoreCase(text, motionHexBare);

            static string CompactXml(string value, int maxLength = 900)
            {
                if (string.IsNullOrWhiteSpace(value)) return string.Empty;
                var compact = string.Join(" ", value
                    .Replace('\r', ' ')
                    .Replace('\n', ' ')
                    .Replace('\t', ' ')
                    .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
                return compact.Length <= maxLength ? compact : compact.Substring(0, maxLength) + "...";
            }

            static string BuildNodePath(XmlNode node)
            {
                var parts = new Stack<string>();
                var current = node;
                var guard = 0;
                while (current != null && guard++ < 16)
                {
                    if (current.NodeType == XmlNodeType.Element)
                        parts.Push(current.Name);
                    current = current.ParentNode;
                }
                return "/" + string.Join("/", parts);
            }

            static string BuildNodeContext(XmlNode node)
            {
                XmlNode current = node;
                if (current?.NodeType != XmlNodeType.Element)
                    current = current?.ParentNode;

                // A collision-label leaf often needs one or two parents to expose sibling fields
                // containing the actual clip dictionary / locomotion relationship.
                var chosen = current;
                for (var i = 0; i < 2 && chosen?.ParentNode?.NodeType == XmlNodeType.Element; i++)
                {
                    var parent = chosen.ParentNode;
                    var outer = parent?.OuterXml;
                    if (outer != null && outer.Length <= 7000)
                        chosen = parent;
                    else
                        break;
                }
                return CompactXml(chosen?.OuterXml, 1800);
            }

            var seenHits = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void AddHit(
                string kind,
                string dataFileType,
                Rpf8FileEntry entry,
                XmlNode node,
                string matchedValue,
                string evidence)
            {
                if (entry == null) return;
                var nodePath = BuildNodePath(node);
                var key = $"{kind}|{entry.Path}|{nodePath}|{matchedValue}";
                if (!seenHits.Add(key)) return;
                if (report.MovementMetadataXmlHits.Count >= 160) return;

                var hit = new Rdr2MovementMetadataXmlHit
                {
                    Kind = kind,
                    DataFileType = dataFileType,
                    Path = entry.Path,
                    NodePath = nodePath,
                    MatchedValue = CompactXml(matchedValue, 260),
                    Evidence = evidence,
                    Context = BuildNodeContext(node),
                };
                report.MovementMetadataXmlHits.Add(hit);

                if (kind == "movement-clipset-id")
                    report.MovementClipSetExactMetadataHit = true;
                if (kind == "motion-task-dataset")
                    report.MotionTaskDataSetExactMetadataHit = true;

                if (report.MovementMetadataXmlHits.Count <= 60)
                {
                    log?.Invoke(
                        $"[RDR-ANIM] movement-xml-hit kind={kind} type={dataFileType} " +
                        $"path={entry.Path} node={nodePath} value={hit.MatchedValue} evidence={evidence}");
                }
            }

            void WalkXml(string dataFileType, Rpf8FileEntry entry, XmlNode node)
            {
                if (node == null || report.MovementMetadataXmlHits.Count >= 160) return;

                if (node.Attributes != null)
                {
                    foreach (XmlAttribute attr in node.Attributes)
                    {
                        var text = attr?.Value ?? string.Empty;
                        if (ContainsMovementId(text))
                            AddHit("movement-clipset-id", dataFileType, entry, node, text, $"attribute:{attr.Name}");
                        if (ContainsMotionTaskId(text))
                            AddHit("motion-task-dataset", dataFileType, entry, node, text, $"attribute:{attr.Name}");

                        foreach (var ycdName in targetYcdNames)
                        {
                            if (!ContainsIgnoreCase(text, ycdName)) continue;
                            AddHit("target-ycd-name", dataFileType, entry, node, ycdName, $"attribute:{attr.Name}");
                            break;
                        }
                    }
                }

                if (!node.HasChildNodes || node.ChildNodes.Cast<XmlNode>().All(x => x.NodeType != XmlNodeType.Element))
                {
                    var text = node.InnerText ?? string.Empty;
                    if (ContainsMovementId(text))
                        AddHit("movement-clipset-id", dataFileType, entry, node, text, "leaf-text");
                    if (ContainsMotionTaskId(text))
                        AddHit("motion-task-dataset", dataFileType, entry, node, text, "leaf-text");

                    foreach (var ycdName in targetYcdNames)
                    {
                        if (!ContainsIgnoreCase(text, ycdName)) continue;
                        AddHit("target-ycd-name", dataFileType, entry, node, ycdName, "leaf-text");
                        break;
                    }

                    // Record a small number of target-animal clues only in the most relevant files.
                    if (report.MovementMetadataXmlHits.Count < 120 &&
                        (dataFileType.Equals("CLIP_SETS_FILE", StringComparison.OrdinalIgnoreCase) ||
                         dataFileType.Equals("MOTION_TASK_DATA_FILE", StringComparison.OrdinalIgnoreCase) ||
                         dataFileType.Equals("TASK_LOCO_FILE", StringComparison.OrdinalIgnoreCase)))
                    {
                        foreach (var token in animalTokens)
                        {
                            if (!ContainsIgnoreCase(text, token)) continue;
                            AddHit("target-animal-text", dataFileType, entry, node, token, "leaf-text");
                            break;
                        }
                    }
                }

                foreach (XmlNode child in node.ChildNodes)
                    WalkXml(dataFileType, entry, child);
            }

            foreach (var key in focusTypes)
            {
                if (!dfm.EnabledDataFiles.ContainsKey(key)) continue;

                object container;
                try { container = dfm.EnabledDataFiles[key]; }
                catch { continue; }
                if (container is not IEnumerable enumerable) continue;

                foreach (var item in enumerable)
                {
                    if (item is not Rpf8FileEntry entry) continue;
                    report.MovementMetadataXmlFilesProbed++;

                    var fileInfo = new Rdr2MovementMetadataXmlFile
                    {
                        DataFileType = key,
                        Path = entry.Path,
                        Name = entry.Name,
                        FileHash = entry.FileHash.Hash,
                    };
                    report.MovementMetadataXmlFiles.Add(fileInfo);

                    try
                    {
                        var xml = manager.GetFileXml(entry.Path);
                        if (xml?.DocumentElement == null)
                        {
                            fileInfo.Loaded = false;
                            fileInfo.Error = "GetFileXml returned no document element";
                            continue;
                        }

                        fileInfo.Loaded = true;
                        fileInfo.RootName = xml.DocumentElement.Name;
                        report.MovementMetadataXmlFilesLoaded++;

                        var outer = xml.OuterXml ?? string.Empty;
                        fileInfo.XmlLength = outer.Length;
                        fileInfo.ContainsMovementClipSet = ContainsMovementId(outer);
                        fileInfo.ContainsMotionTaskDataSet = ContainsMotionTaskId(outer);
                        fileInfo.ContainsTargetAnimal = animalTokens.Any(x => ContainsIgnoreCase(outer, x));
                        fileInfo.ContainsTargetYcdName = targetYcdNames.Any(x => ContainsIgnoreCase(outer, x));

                        log?.Invoke(
                            $"[RDR-ANIM] movement-xml type={key} path={entry.Path} root={fileInfo.RootName} " +
                            $"chars={fileInfo.XmlLength:N0} movement={(fileInfo.ContainsMovementClipSet ? "YES" : "NO")} " +
                            $"motionTask={(fileInfo.ContainsMotionTaskDataSet ? "YES" : "NO")} " +
                            $"animal={(fileInfo.ContainsTargetAnimal ? "YES" : "NO")} targetYcd={(fileInfo.ContainsTargetYcdName ? "YES" : "NO")}");

                        WalkXml(key, entry, xml.DocumentElement);
                    }
                    catch (Exception ex)
                    {
                        report.MovementMetadataXmlErrors++;
                        fileInfo.Error = $"{ex.GetType().Name}: {ex.Message}";
                        if (report.MovementMetadataXmlErrors <= 12)
                            log?.Invoke($"[RDR-ANIM] movement-xml-error type={key} path={entry.Path} error={fileInfo.Error}");

                        // Some .meta files are already text even when GetFileXml cannot materialize them.
                        // Keep a bounded text fallback to avoid treating an XML conversion limitation as
                        // proof that the metadata relationship is absent.
                        try
                        {
                            var text = manager.GetFileUTF8Text(entry.Path);
                            if (string.IsNullOrWhiteSpace(text)) continue;
                            fileInfo.TextFallbackLoaded = true;
                            fileInfo.XmlLength = text.Length;
                            fileInfo.ContainsMovementClipSet = ContainsMovementId(text);
                            fileInfo.ContainsMotionTaskDataSet = ContainsMotionTaskId(text);
                            fileInfo.ContainsTargetAnimal = animalTokens.Any(x => ContainsIgnoreCase(text, x));
                            fileInfo.ContainsTargetYcdName = targetYcdNames.Any(x => ContainsIgnoreCase(text, x));

                            if (fileInfo.ContainsMovementClipSet)
                            {
                                report.MovementClipSetExactMetadataHit = true;
                                report.MovementMetadataXmlHits.Add(new Rdr2MovementMetadataXmlHit
                                {
                                    Kind = "movement-clipset-id",
                                    DataFileType = key,
                                    Path = entry.Path,
                                    NodePath = "(text-fallback)",
                                    MatchedValue = movementRaw,
                                    Evidence = "UTF8 text fallback",
                                    Context = CompactXml(text, 1800),
                                });
                            }
                            if (fileInfo.ContainsMotionTaskDataSet)
                                report.MotionTaskDataSetExactMetadataHit = true;
                        }
                        catch
                        {
                        }
                    }
                }
            }

            log?.Invoke(
                $"[RDR-ANIM] Movement metadata content result: probed={report.MovementMetadataXmlFilesProbed:N0}, " +
                $"loaded={report.MovementMetadataXmlFilesLoaded:N0}, hits={report.MovementMetadataXmlHits.Count:N0}, " +
                $"movementExact={(report.MovementClipSetExactMetadataHit ? "YES" : "NO")}, " +
                $"motionTaskExact={(report.MotionTaskDataSetExactMetadataHit ? "YES" : "NO")}, " +
                $"errors={report.MovementMetadataXmlErrors:N0}");
        }

        private static List<string> CollectXmlLeafScalars(XmlNode root, string rootPath, int maxScalars = 800)
        {
            var result = new List<string>();
            if (root == null || maxScalars <= 0) return result;

            void Walk(XmlNode node, string path, int depth)
            {
                if (node == null || depth > 18 || result.Count >= maxScalars) return;
                var current = string.IsNullOrWhiteSpace(path) ? node.Name : path + "." + node.Name;

                if (node.Attributes != null)
                {
                    foreach (XmlAttribute attr in node.Attributes)
                    {
                        if (result.Count >= maxScalars) break;
                        if (attr == null || string.IsNullOrWhiteSpace(attr.Value)) continue;
                        result.Add($"{current}.@{attr.Name}={attr.Value.Trim()}");
                    }
                }

                var hasElementChild = false;
                foreach (XmlNode child in node.ChildNodes)
                {
                    if (child?.NodeType != XmlNodeType.Element) continue;
                    hasElementChild = true;
                    Walk(child, current, depth + 1);
                    if (result.Count >= maxScalars) break;
                }

                if (!hasElementChild && result.Count < maxScalars)
                {
                    var text = node.InnerText?.Trim();
                    if (!string.IsNullOrWhiteSpace(text))
                        result.Add($"{current}={text}");
                }
            }

            Walk(root, rootPath, 0);
            return result;
        }

        private static bool IsTaskReferenceScalar(string scalar)
        {
            if (string.IsNullOrWhiteSpace(scalar)) return false;
            return scalar.IndexOf("network", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   scalar.IndexOf("clipset", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   scalar.IndexOf("motion", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   scalar.IndexOf("loco", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   scalar.IndexOf("wander", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   scalar.IndexOf("flee", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   scalar.IndexOf("anim", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   scalar.IndexOf("group", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   scalar.IndexOf("style", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   scalar.IndexOf("collection", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   scalar.IndexOf("type", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void ResolveExactMotionTaskDataset(
            Rpf8FileManager manager,
            Rdr2AnimationDiscoveryReport report,
            Action<string> log)
        {
            if (manager == null || report == null || string.IsNullOrWhiteSpace(report.MotionTaskDataSetName))
                return;

            var dfm = manager.DataFileMgr;
            if (dfm?.EnabledDataFiles == null || !dfm.EnabledDataFiles.ContainsKey("MOTION_TASK_DATA_FILE"))
                return;

            object container;
            try { container = dfm.EnabledDataFiles["MOTION_TASK_DATA_FILE"]; }
            catch { return; }
            if (container is not IEnumerable enumerable) return;

            foreach (var item in enumerable)
            {
                if (item is not Rpf8FileEntry entry) continue;
                try
                {
                    var xml = manager.GetFileXml(entry.Path);
                    var root = xml?.DocumentElement;
                    if (root == null) continue;

                    var candidates = root.SelectNodes("//aMotionTaskData/Item");
                    if (candidates == null) continue;
                    foreach (XmlNode candidate in candidates)
                    {
                        var name = candidate?.SelectSingleNode("Name")?.InnerText?.Trim();
                        if (!string.Equals(name, report.MotionTaskDataSetName, StringComparison.OrdinalIgnoreCase))
                            continue;

                        var onFoot = candidate.SelectSingleNode("onFoot");
                        var inWater = candidate.SelectSingleNode("inWater");
                        var info = new Rdr2MotionTaskDatasetInfo
                        {
                            SourcePath = entry.Path,
                            Name = name,
                            OnFootType = onFoot?.SelectSingleNode("Type")?.InnerText?.Trim(),
                            FallClipSetHash = onFoot?.SelectSingleNode("FallClipSetHash")?.InnerText?.Trim(),
                            QuadIdleNetworkName = onFoot?.SelectSingleNode("QuadIdleNetworkName")?.InnerText?.Trim(),
                            EyeIdleClipSetHash = onFoot?.SelectSingleNode("EyeIdleClipSetHash")?.InnerText?.Trim(),
                            SwimmingNetworkName = onFoot?.SelectSingleNode("SwimmingNetworkName")?.InnerText?.Trim(),
                            DivingNetworkName = onFoot?.SelectSingleNode("DivingNetworkName")?.InnerText?.Trim(),
                            SwimmingClipSetHash = inWater?.SelectSingleNode("SwimmingClipSetHash")?.InnerText?.Trim(),
                            SwimmingClipSetBaseHash = inWater?.SelectSingleNode("SwimmingClipSetBaseHash")?.InnerText?.Trim(),
                        };

                        if (double.TryParse(onFoot?.SelectSingleNode("WalkTurnRate")?.Attributes?["value"]?.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var walk))
                            info.WalkTurnRate = walk;
                        if (double.TryParse(onFoot?.SelectSingleNode("JogTurnRate")?.Attributes?["value"]?.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var jog))
                            info.JogTurnRate = jog;
                        if (double.TryParse(onFoot?.SelectSingleNode("RunTurnRate")?.Attributes?["value"]?.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var run))
                            info.RunTurnRate = run;
                        if (double.TryParse(onFoot?.SelectSingleNode("SprintTurnRate")?.Attributes?["value"]?.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var sprint))
                            info.SprintTurnRate = sprint;

                        var idleClipSets = onFoot?.SelectNodes("IdleClipSets/Item");
                        if (idleClipSets != null)
                        {
                            foreach (XmlNode idle in idleClipSets)
                            {
                                var value = idle?.InnerText?.Trim();
                                if (!string.IsNullOrWhiteSpace(value)) info.IdleClipSets.Add(value);
                            }
                        }

                        info.LeafScalars = CollectXmlLeafScalars(candidate, "motionTask", 1200);
                        report.MotionTaskDatasetResolved = true;
                        report.MotionTaskDataset = info;
                        foreach (var scalar in info.LeafScalars.Where(IsTaskReferenceScalar).Take(100))
                            log?.Invoke($"[RDR-ANIM] motion-task-ref {scalar}");
                        log?.Invoke(
                            $"[RDR-ANIM] motion-task-exact name={info.Name} type={info.OnFootType ?? "-"} " +
                            $"idleNetwork={info.QuadIdleNetworkName ?? "-"} fall={info.FallClipSetHash ?? "-"} " +
                            $"swim={info.SwimmingClipSetHash ?? "-"} source={info.SourcePath}");
                        return;
                    }
                }
                catch (Exception ex)
                {
                    report.MotionTaskDatasetResolveError = $"{ex.GetType().Name}: {ex.Message}";
                }
            }
        }

        private static void ResolveExactPedTaskDataset(
            Rpf8FileManager manager,
            Rdr2AnimationDiscoveryReport report,
            Action<string> log)
        {
            if (manager == null || report == null || string.IsNullOrWhiteSpace(report.MotionTaskDataSetName)) return;
            var dfm = manager.DataFileMgr;
            if (dfm?.EnabledDataFiles == null || !dfm.EnabledDataFiles.ContainsKey("PED_TASK_DATA_FILE")) return;

            object container;
            try { container = dfm.EnabledDataFiles["PED_TASK_DATA_FILE"]; }
            catch { return; }
            if (container is not IEnumerable enumerable) return;

            foreach (var item in enumerable)
            {
                if (item is not Rpf8FileEntry entry) continue;
                try
                {
                    var xml = manager.GetFileXml(entry.Path);
                    var root = xml?.DocumentElement;
                    if (root == null) continue;
                    var candidates = root.SelectNodes("//aTaskData/Item");
                    if (candidates == null) continue;

                    foreach (XmlNode candidate in candidates)
                    {
                        var name = candidate?.SelectSingleNode("Name")?.InnerText?.Trim();
                        if (!string.Equals(name, report.MotionTaskDataSetName, StringComparison.OrdinalIgnoreCase)) continue;

                        var info = new Rdr2PedTaskDatasetInfo
                        {
                            SourcePath = entry.Path,
                            Name = name,
                            LeafScalars = CollectXmlLeafScalars(candidate, "pedTask", 1800),
                        };
                        report.PedTaskDatasetResolved = true;
                        report.PedTaskDataset = info;
                        log?.Invoke($"[RDR-ANIM] ped-task-exact name={info.Name} source={info.SourcePath} leaves={info.LeafScalars.Count:N0}");
                        foreach (var scalar in info.LeafScalars.Where(IsTaskReferenceScalar).Take(140))
                            log?.Invoke($"[RDR-ANIM] ped-task-ref {scalar}");
                        return;
                    }
                }
                catch (Exception ex)
                {
                    report.PedTaskDatasetResolveError = $"{ex.GetType().Name}: {ex.Message}";
                }
            }
        }

        private static void ProbeBinaryMovementMetadataObjects(
            Rpf8FileManager manager,
            Rdr2AnimationDiscoveryReport report,
            Action<string> log)
        {
            if (manager == null || report == null) return;
            var dfm = manager.DataFileMgr;
            if (dfm?.EnabledDataFiles == null) return;

            var focusTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "CLIP_SETS_FILE",
                "MOTION_SETS_FILE",
                "TASK_LOCO_FILE",
                "ANIMAL_TUNING_FILE",
            };

            var movementRaw = report.MovementClipSetName ?? string.Empty;
            var movementHex = report.MovementClipSetHash == 0 ? string.Empty : report.MovementClipSetHash.ToString("X8", CultureInfo.InvariantCulture);
            var motionName = report.MotionTaskDataSetName ?? string.Empty;
            var chainTokens = new List<string>
            {
                motionName,
                report.MotionTaskDataset?.OnFootType,
                report.MotionTaskDataset?.QuadIdleNetworkName,
                report.MotionTaskDataset?.FallClipSetHash,
                report.MotionTaskDataset?.EyeIdleClipSetHash,
                report.MotionTaskDataset?.SwimmingClipSetHash,
                report.MotionTaskDataset?.SwimmingClipSetBaseHash,
                "DEER_ON_FOOT",
                "DeerIdles",
                "deer",
            };
            if (report.MotionTaskDataset?.IdleClipSets != null)
                chainTokens.AddRange(report.MotionTaskDataset.IdleClipSets);
            chainTokens = chainTokens.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            bool ContainsIgnoreCase(string text, string token) =>
                !string.IsNullOrWhiteSpace(text) && !string.IsNullOrWhiteSpace(token) &&
                text.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;

            void InspectRoot(object root, string sourceKind, string dataFileType, Rpf8FileEntry entry)
            {
                if (root == null) return;
                report.MovementMetadataObjectRootsLoaded++;
                var visited = new HashSet<object>(ReferenceObjectComparer.Instance);
                var nodes = 0;

                void Add(string kind, string objectPath, object value)
                {
                    if (report.MovementMetadataObjectHits.Count >= 240) return;
                    var text = SafeDiagnosticText(value);
                    var dedupe = $"{kind}|{dataFileType}|{entry.Path}|{sourceKind}|{objectPath}|{text}";
                    if (report.MovementMetadataObjectHitKeys.Contains(dedupe)) return;
                    report.MovementMetadataObjectHitKeys.Add(dedupe);
                    report.MovementMetadataObjectHits.Add(new Rdr2MovementMetadataObjectHit
                    {
                        Kind = kind,
                        DataFileType = dataFileType,
                        Path = entry.Path,
                        SourceKind = sourceKind,
                        ObjectPath = objectPath,
                        ClrType = value?.GetType().FullName,
                        MatchedValue = text,
                    });
                    if (kind == "movement-clipset-id") report.MovementClipSetExactObjectHit = true;
                    if (kind == "motion-task-chain") report.MotionTaskChainObjectHit = true;
                    if (report.MovementMetadataObjectHits.Count <= 80)
                        log?.Invoke($"[RDR-ANIM] movement-object-hit kind={kind} type={dataFileType} source={sourceKind} path={entry.Path} object={objectPath} value={text}");
                }

                void Walk(object value, string path, int depth)
                {
                    if (value == null || depth > 8 || nodes >= 120000 || report.MovementMetadataObjectHits.Count >= 240) return;
                    nodes++;
                    var type = value.GetType();
                    if (!type.IsValueType && value is not string)
                    {
                        if (!visited.Add(value)) return;
                    }

                    if (report.MovementClipSetHash != 0 && TryExtractHash(value, out var h) && h == report.MovementClipSetHash)
                        Add("movement-clipset-id", path, value);

                    if (value is string text)
                    {
                        if (ContainsIgnoreCase(text, movementRaw) || ContainsIgnoreCase(text, movementHex))
                            Add("movement-clipset-id", path, value);
                        foreach (var token in chainTokens)
                        {
                            if (!ContainsIgnoreCase(text, token)) continue;
                            Add("motion-task-chain", path, value);
                            break;
                        }
                        return;
                    }

                    if (depth == 8) return;
                    if (value is byte[]) return;

                    if (value is IDictionary dictionary)
                    {
                        var i = 0;
                        foreach (DictionaryEntry pair in dictionary)
                        {
                            if (i >= 4096 || nodes >= 120000) break;
                            Walk(pair.Key, path + $".key[{i}]", depth + 1);
                            Walk(pair.Value, path + $".value[{i}]", depth + 1);
                            i++;
                        }
                        return;
                    }
                    if (value is IEnumerable enumerable && value is not string)
                    {
                        var i = 0;
                        foreach (var child in enumerable)
                        {
                            if (i >= 4096 || nodes >= 120000) break;
                            Walk(child, path + $"[{i}]", depth + 1);
                            i++;
                        }
                        return;
                    }

                    var flags = BindingFlags.Instance | BindingFlags.Public;
                    foreach (var property in type.GetProperties(flags))
                    {
                        if (!property.CanRead || property.GetIndexParameters().Length != 0) continue;
                        if (!ShouldInspectHashMember(property.Name, property.PropertyType)) continue;
                        try { Walk(property.GetValue(value), path + "." + property.Name, depth + 1); } catch { }
                    }
                    foreach (var field in type.GetFields(flags))
                    {
                        if (!ShouldInspectHashMember(field.Name, field.FieldType)) continue;
                        try { Walk(field.GetValue(value), path + "." + field.Name, depth + 1); } catch { }
                    }
                }

                Walk(root, "root", 0);
            }

            foreach (var key in focusTypes)
            {
                if (!dfm.EnabledDataFiles.ContainsKey(key)) continue;
                object container;
                try { container = dfm.EnabledDataFiles[key]; } catch { continue; }
                if (container is not IEnumerable enumerable) continue;

                foreach (var item in enumerable)
                {
                    if (item is not Rpf8FileEntry entry) continue;
                    report.MovementMetadataObjectSourcesProbed++;

                    try
                    {
                        var bag = manager.GetFileDataBag(entry.Path);
                        if (bag != null) InspectRoot(bag, "GetFileDataBag", key, entry);
                    }
                    catch (Exception ex)
                    {
                        report.MovementMetadataObjectErrors++;
                        if (report.MovementMetadataObjectErrors <= 20)
                            log?.Invoke($"[RDR-ANIM] movement-object-error type={key} source=GetFileDataBag path={entry.Path} error={ex.GetType().Name}: {ex.Message}");
                    }

                    try
                    {
                        var data = manager.GetFileData(entry.Path);
                        if (data == null || data.Length == 0) continue;
                        var analyze = manager.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public)
                            .FirstOrDefault(m => m.Name == "AnalyzeFile" &&
                                                 m.GetParameters().Length == 2 &&
                                                 m.GetParameters()[1].ParameterType == typeof(byte[]) &&
                                                 m.GetParameters()[0].ParameterType.IsInstanceOfType(entry));
                        if (analyze == null) continue;
                        var analyzed = analyze.Invoke(manager, new object[] { entry, data });
                        if (analyzed != null) InspectRoot(analyzed, "AnalyzeFile", key, entry);
                    }
                    catch (Exception ex)
                    {
                        report.MovementMetadataObjectErrors++;
                        if (report.MovementMetadataObjectErrors <= 20)
                            log?.Invoke($"[RDR-ANIM] movement-object-error type={key} source=AnalyzeFile path={entry.Path} error={ex.GetType().Name}: {ex.Message}");
                    }
                }
            }

            log?.Invoke(
                $"[RDR-ANIM] Movement metadata object result: sources={report.MovementMetadataObjectSourcesProbed:N0}, " +
                $"roots={report.MovementMetadataObjectRootsLoaded:N0}, hits={report.MovementMetadataObjectHits.Count:N0}, " +
                $"movementExact={(report.MovementClipSetExactObjectHit ? "YES" : "NO")}, " +
                $"taskChain={(report.MotionTaskChainObjectHit ? "YES" : "NO")}, errors={report.MovementMetadataObjectErrors:N0}");
        }

        private static void ProbeMovementMetadataEntryContexts(
            Rpf8FileManager manager,
            Rdr2AnimationDiscoveryReport report,
            Action<string> log)
        {
            if (manager == null || report == null || report.MovementMetadataObjectHits == null) return;
            var dfm = manager.DataFileMgr;
            if (dfm?.EnabledDataFiles == null) return;

            var hits = report.MovementMetadataObjectHits
                .Where(x => string.Equals(x.SourceKind, "GetFileDataBag", StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (hits.Count == 0) return;

            var grouped = hits.GroupBy(x => $"{x.DataFileType}|{x.Path}", StringComparer.OrdinalIgnoreCase);
            foreach (var group in grouped)
            {
                var first = group.First();
                if (!dfm.EnabledDataFiles.ContainsKey(first.DataFileType)) continue;

                Rpf8FileEntry entry = null;
                try
                {
                    var container = dfm.EnabledDataFiles[first.DataFileType] as IEnumerable;
                    if (container != null)
                    {
                        foreach (var item in container)
                        {
                            if (item is Rpf8FileEntry e && string.Equals(e.Path, first.Path, StringComparison.OrdinalIgnoreCase))
                            {
                                entry = e;
                                break;
                            }
                        }
                    }
                }
                catch { }
                if (entry == null) continue;

                object bag;
                try { bag = manager.GetFileDataBag(entry.Path); }
                catch (Exception ex)
                {
                    report.MovementMetadataEntryContextErrors++;
                    if (report.MovementMetadataEntryContextErrors <= 10)
                        log?.Invoke($"[RDR-ANIM] movement-entry-error type={first.DataFileType} path={entry.Path} error={ex.GetType().Name}: {ex.Message}");
                    continue;
                }
                if (bag == null) continue;

                foreach (var hit in group)
                {
                    if (report.MovementMetadataEntryContexts.Count >= 80) break;
                    var match = Regex.Match(hit.ObjectPath ?? string.Empty, @"\.Value\[(\d+)\]");
                    if (!match.Success || !int.TryParse(match.Groups[1].Value, out var entryIndex)) continue;

                    if (!TryGetDataBagIndexedEntry(bag, entryIndex, out var indexedEntry)) continue;
                    report.MovementMetadataEntryContextsProbed++;

                    var scalars = FlattenDiagnosticScalars(indexedEntry, 6, 1800, 160);
                    var semanticScalars = FlattenDataBagSemanticScalars(indexedEntry, 10, 8000, 420);
                    if (scalars.Count == 0 && semanticScalars.Count == 0) continue;
                    var joined = string.Join(" | ", scalars);
                    var semanticJoined = string.Join(" | ", semanticScalars);
                    var combined = string.IsNullOrWhiteSpace(semanticJoined) ? joined : semanticJoined + " | " + joined;

                    var knownLocomotion = report.LocomotionYcdCandidates
                        .Where(x => x.TargetAnimalMatch && !string.IsNullOrWhiteSpace(x.Name))
                        .OrderByDescending(x => x.TotalScore)
                        .Take(40)
                        .Select(x => x.Name)
                        .FirstOrDefault(name => combined.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0);

                    var semanticHighSignal =
                        semanticJoined.IndexOf("DEER_ON_FOOT", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        semanticJoined.IndexOf("DeerIdles", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        semanticJoined.IndexOf("CLIPSET@CREATURES_MAMMAL@DEER", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        semanticJoined.IndexOf("mammal_q5@deer", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        semanticJoined.IndexOf("creatures_mammal@deer", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        (!string.IsNullOrWhiteSpace(knownLocomotion) &&
                         semanticJoined.IndexOf(knownLocomotion, StringComparison.OrdinalIgnoreCase) >= 0);

                    var highSignal =
                        combined.IndexOf("DEER_ON_FOOT", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        combined.IndexOf("DeerIdles", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        combined.IndexOf("CLIPSET@CREATURES_MAMMAL@DEER", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        !string.IsNullOrWhiteSpace(knownLocomotion);

                    var exactMovementSemantic =
                        report.MovementClipSetHash != 0 &&
                        (semanticJoined.IndexOf(report.MovementClipSetHash.ToString("X8", CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase) >= 0 ||
                         semanticJoined.IndexOf(report.MovementClipSetHash.ToString(CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase) >= 0);

                    if (exactMovementSemantic)
                    {
                        report.MovementClipSetExactSemanticEntryHit = true;
                        semanticHighSignal = true;
                        highSignal = true;
                    }

                    var context = new Rdr2MovementMetadataEntryContext
                    {
                        DataFileType = first.DataFileType,
                        Path = entry.Path,
                        EntryIndex = entryIndex,
                        TriggerKind = hit.Kind,
                        TriggerValue = hit.MatchedValue,
                        ClrType = indexedEntry.GetType().FullName,
                        HighSignal = highSignal,
                        SemanticHighSignal = semanticHighSignal,
                        ExactMovementClipSetSemanticHit = exactMovementSemantic,
                        KnownLocomotionYcdName = knownLocomotion,
                        Scalars = scalars,
                        SemanticScalars = semanticScalars,
                    };

                    var key = $"{context.DataFileType}|{context.Path}|{context.EntryIndex}";
                    if (!report.MovementMetadataEntryContextKeys.Add(key)) continue;
                    report.MovementMetadataEntryContexts.Add(context);
                    if (highSignal) report.MovementMetadataHighSignalContexts++;
                    if (semanticHighSignal) report.MovementMetadataSemanticHighSignalContexts++;

                    if (report.MovementMetadataEntryContexts.Count <= 40)
                    {
                        var preview = joined.Length <= 700 ? joined : joined.Substring(0, 700) + "...";
                        log?.Invoke(
                            $"[RDR-ANIM] movement-entry-context type={context.DataFileType} index={context.EntryIndex} " +
                            $"highSignal={(context.HighSignal ? "YES" : "NO")} semanticSignal={(context.SemanticHighSignal ? "YES" : "NO")} " +
                            $"trigger={context.TriggerValue} knownYcd={context.KnownLocomotionYcdName ?? "-"} values={preview}");

                        var semanticPreview = semanticJoined.Length <= 1500 ? semanticJoined : semanticJoined.Substring(0, 1500) + "...";
                        log?.Invoke(
                            $"[RDR-ANIM] movement-entry-semantic type={context.DataFileType} index={context.EntryIndex} " +
                            $"semanticSignal={(context.SemanticHighSignal ? "YES" : "NO")} exactMovement={(context.ExactMovementClipSetSemanticHit ? "YES" : "NO")} " +
                            $"trigger={context.TriggerValue} values={semanticPreview}");
                    }
                }
            }

            log?.Invoke(
                $"[RDR-ANIM] Movement entry context result: probed={report.MovementMetadataEntryContextsProbed:N0}, " +
                $"contexts={report.MovementMetadataEntryContexts.Count:N0}, highSignal={report.MovementMetadataHighSignalContexts:N0}, " +
                $"semanticHighSignal={report.MovementMetadataSemanticHighSignalContexts:N0}, " +
                $"movementSemanticExact={(report.MovementClipSetExactSemanticEntryHit ? "YES" : "NO")}, " +
                $"errors={report.MovementMetadataEntryContextErrors:N0}");
        }

        private static void ProbeMotionNetworkReferences(
            Rpf8FileManager manager,
            Rdr2AnimationDiscoveryReport report,
            Action<string> log)
        {
            if (manager == null || report == null) return;
            var dfm = manager.DataFileMgr;
            if (dfm?.EnabledDataFiles == null || report.MotionTaskDataset == null) return;

            // v0.7.6 proved that second-order TASK_LOCO gait keys are mostly state labels:
            // the readable `walk` hash matched unrelated human clip sets, while no derived
            // hash resolved through MOTION_SETS. Switch to the other authoritative edge
            // exposed by motiontaskdata.meta: named motion networks such as DeerIdles and
            // MotionSwimming_Mammal. This probe is diagnostic-only; network hits cannot open
            // the RSC7 bake gate until the network schema is decoded and linked to a YCD.
            var tokens = new List<Rdr2MovementNetworkToken>();
            var tokenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void AddToken(string kind, string name)
            {
                if (string.IsNullOrWhiteSpace(name)) return;
                var trimmed = name.Trim();
                var hash = new JenkHash(trimmed.ToLowerInvariant()).Hash;
                var key = $"{kind}|{trimmed}|{hash}";
                if (!tokenKeys.Add(key)) return;
                tokens.Add(new Rdr2MovementNetworkToken
                {
                    Kind = kind,
                    Name = trimmed,
                    Hash = hash,
                });
            }

            AddToken("quad-idle-network", report.MotionTaskDataset.QuadIdleNetworkName);
            AddToken("swimming-network", report.MotionTaskDataset.SwimmingNetworkName);
            AddToken("diving-network", report.MotionTaskDataset.DivingNetworkName);
            AddToken("on-foot-type", report.MotionTaskDataset.OnFootType);

            report.MovementNetworkTokens.AddRange(tokens);
            report.MovementNetworkProbeTokenCount = tokens.Count;
            log?.Invoke($"[RDR-ANIM] Motion network probe: tokens={tokens.Count:N0}, enabledTypes={dfm.EnabledDataFiles.Count:N0}");
            foreach (var token in tokens)
                log?.Invoke($"[RDR-ANIM] movement-network-token kind={token.Kind} name={token.Name} hash={FormatHash(token.Hash)}");

            if (tokens.Count == 0) return;

            static bool ContainsAny(string text, params string[] values)
            {
                if (string.IsNullOrWhiteSpace(text)) return false;
                return values.Any(v => !string.IsNullOrWhiteSpace(v) && text.IndexOf(v, StringComparison.OrdinalIgnoreCase) >= 0);
            }

            static bool IsNetworkType(string typeName) =>
                ContainsAny(typeName, "NETWORK", "NET_", "_NET", "LOCO", "GRAPH", "STATE", "BLEND", "MOVE_");

            static bool IsNetworkPath(string path) =>
                ContainsAny(path, "network", "loco", "locom", "move_network", "motion_network", "blend", "state_graph");

            bool ScalarMatchesToken(string scalar, Rdr2MovementNetworkToken token)
            {
                if (string.IsNullOrWhiteSpace(scalar) || token == null) return false;
                var eq = scalar.IndexOf('=');
                var value = eq >= 0 ? scalar.Substring(eq + 1).Trim() : scalar.Trim();
                return string.Equals(value, token.Name, StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(value, token.Hash.ToString(CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(value, $"0x{token.Hash:X8}", StringComparison.OrdinalIgnoreCase) ||
                       value.IndexOf(token.Name, StringComparison.OrdinalIgnoreCase) >= 0;
            }

            HashSet<uint> ExtractNetworkHashes(IEnumerable<string> semantic)
            {
                var hashes = new HashSet<uint>();
                if (semantic == null) return hashes;
                foreach (var line in semantic)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var match = Regex.Match(line, @"\.Hash=(?<hash>\d+)$", RegexOptions.IgnoreCase);
                    if (match.Success &&
                        uint.TryParse(match.Groups["hash"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var hash) &&
                        hash != 0)
                        hashes.Add(hash);
                }
                return hashes;
            }

            List<string> MatchingNetworkHashScalars(IEnumerable<string> semantic, uint hash, int max)
            {
                var suffix = ".Hash=" + hash.ToString(CultureInfo.InvariantCulture);
                return (semantic ?? Array.Empty<string>())
                    .Where(x => x != null && x.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                    .Take(max)
                    .ToList();
            }

            var candidateFiles = new List<(string Type, Rpf8FileEntry Entry, int Score)>();
            var typeSummaries = new Dictionary<string, (int Entries, int RelevantPaths)>(StringComparer.OrdinalIgnoreCase);
            var directKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var typeName in dfm.EnabledDataFiles.Keys.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                object container;
                try { container = dfm.EnabledDataFiles[typeName]; }
                catch { continue; }
                if (container is not IEnumerable enumerable) continue;

                var typeRelevant = IsNetworkType(typeName);
                var entries = 0;
                var relevantPaths = 0;
                foreach (var item in enumerable)
                {
                    if (item is not Rpf8FileEntry entry) continue;
                    entries++;
                    if (entries > 4096) break;

                    var path = entry.Path ?? string.Empty;
                    var name = entry.Name ?? string.Empty;
                    var pathRelevant = IsNetworkPath(path) || IsNetworkPath(name);
                    if (pathRelevant) relevantPaths++;

                    foreach (var token in tokens)
                    {
                        var direct = entry.FileHash.Hash == token.Hash ||
                                     path.IndexOf(token.Name, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     name.IndexOf(token.Name, StringComparison.OrdinalIgnoreCase) >= 0;
                        if (!direct) continue;
                        var dkey = $"{typeName}|{entry.Path}|{token.Kind}|{token.Hash}";
                        if (!directKeys.Add(dkey)) continue;
                        report.MovementNetworkDirectHits++;
                        report.MovementNetworkHits.Add(new Rdr2MovementNetworkReferenceHit
                        {
                            DataFileType = typeName,
                            Path = entry.Path,
                            EntryIndex = -1,
                            TokenKind = token.Kind,
                            TokenName = token.Name,
                            TokenHash = token.Hash,
                            Evidence = entry.FileHash.Hash == token.Hash ? "exact-file-hash" : "path-or-name-text",
                        });
                        log?.Invoke($"[RDR-ANIM] movement-network-direct type={typeName} path={entry.Path} token={token.Name} hash={FormatHash(token.Hash)}");
                    }

                    if (!typeRelevant && !pathRelevant) continue;
                    var score = (typeRelevant ? 120 : 0) + (pathRelevant ? 100 : 0);
                    if (ContainsAny(typeName, "NETWORK", "LOCO")) score += 120;
                    if (ContainsAny(path, "network", "loco")) score += 100;
                    candidateFiles.Add((typeName, entry, score));
                }

                if (typeRelevant || relevantPaths > 0)
                {
                    typeSummaries[typeName] = (entries, relevantPaths);
                    report.MovementNetworkDataFileTypes.Add($"{typeName}|entries={entries}|relevantPaths={relevantPaths}");
                    log?.Invoke($"[RDR-ANIM] movement-network-type type={typeName} entries={entries:N0} relevantPaths={relevantPaths:N0}");
                }
            }

            var candidates = candidateFiles
                .GroupBy(x => x.Entry.Path ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.OrderByDescending(x => x.Score).First())
                .OrderByDescending(x => x.Score)
                .ThenBy(x => x.Type, StringComparer.OrdinalIgnoreCase)
                .ThenBy(x => x.Entry.Path, StringComparer.OrdinalIgnoreCase)
                .Take(64)
                .ToArray();

            report.MovementNetworkFilesProbed = candidates.Length;
            foreach (var candidate in candidates.Take(64))
            {
                report.MovementNetworkCandidateFiles.Add($"{candidate.Type}|score={candidate.Score}|{candidate.Entry.Path}");
                log?.Invoke($"[RDR-ANIM] movement-network-file type={candidate.Type} score={candidate.Score} path={candidate.Entry.Path}");
            }
            var hitKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var candidate in candidates)
            {
                if (report.MovementNetworkEntriesScanned >= 30000) break;
                object bag = null;
                try { bag = manager.GetFileDataBag(candidate.Entry.Path); }
                catch (Exception ex)
                {
                    report.MovementNetworkErrors++;
                    if (report.MovementNetworkErrors <= 20)
                        log?.Invoke($"[RDR-ANIM] movement-network-error type={candidate.Type} path={candidate.Entry.Path} error={ex.GetType().Name}: {ex.Message}");
                }
                if (bag == null) continue;

                foreach (var pair in EnumerateDataBagIndexedEntries(bag, 20000))
                {
                    if (report.MovementNetworkEntriesScanned >= 30000) break;
                    report.MovementNetworkEntriesScanned++;

                    var semantic = FlattenDataBagSemanticScalars(pair.Entry, 12, 12000, 900);
                    if (semantic.Count == 0) continue;
                    var hashes = ExtractNetworkHashes(semantic);
                    TryGetDataBagEntryKeyHash(pair.Entry, out var entryKeyHash, out var entryKeyText);

                    foreach (var token in tokens)
                    {
                        var hashMatch = hashes.Contains(token.Hash);
                        var textMatches = semantic.Where(line => ScalarMatchesToken(line, token)).Take(16).ToList();
                        if (!hashMatch && textMatches.Count == 0) continue;

                        var matchingHash = MatchingNetworkHashScalars(semantic, token.Hash, 16);
                        var matching = matchingHash.Concat(textMatches).Distinct(StringComparer.OrdinalIgnoreCase).Take(24).ToList();
                        var hkey = $"{candidate.Type}|{candidate.Entry.Path}|{pair.Index}|{token.Kind}|{token.Hash}";
                        if (!hitKeys.Add(hkey)) continue;

                        report.MovementNetworkExactHits++;
                        report.MovementNetworkHits.Add(new Rdr2MovementNetworkReferenceHit
                        {
                            DataFileType = candidate.Type,
                            Path = candidate.Entry.Path,
                            EntryIndex = pair.Index,
                            EntryKeyHash = entryKeyHash,
                            EntryKeyText = entryKeyText,
                            TokenKind = token.Kind,
                            TokenName = token.Name,
                            TokenHash = token.Hash,
                            Evidence = hashMatch && textMatches.Count > 0 ? "semantic-hash+text" : hashMatch ? "semantic-hash" : "semantic-text",
                            MatchingScalars = matching,
                            SemanticScalars = semantic.Take(500).ToList(),
                        });
                        if (report.MovementNetworkExactHits <= 80)
                            log?.Invoke(
                                $"[RDR-ANIM] movement-network-hit type={candidate.Type} path={candidate.Entry.Path} entry={pair.Index} " +
                                $"key={entryKeyText ?? (entryKeyHash == 0 ? "-" : FormatHash(entryKeyHash))} token={token.Name} hash={FormatHash(token.Hash)} " +
                                $"evidence={(hashMatch && textMatches.Count > 0 ? "hash+text" : hashMatch ? "hash" : "text")} " +
                                $"fields={(matching.Count == 0 ? "-" : string.Join(",", matching.Select(x => x.Split('=')[0]).Take(8)))}");
                    }
                }
            }

            log?.Invoke(
                $"[RDR-ANIM] Motion network result: tokens={report.MovementNetworkProbeTokenCount:N0}, " +
                $"types={report.MovementNetworkDataFileTypes.Count:N0}, files={report.MovementNetworkFilesProbed:N0}, " +
                $"entries={report.MovementNetworkEntriesScanned:N0}, directHits={report.MovementNetworkDirectHits:N0}, " +
                $"exactHits={report.MovementNetworkExactHits:N0}, errors={report.MovementNetworkErrors:N0}");
        }

        private static void ProbeGlobalRawMetadataReferences(
            Rpf8FileManager manager,
            Rdr2AnimationDiscoveryReport report,
            Action<string> log)
        {
            if (manager == null || report == null) return;
            var dfm = manager.DataFileMgr;
            if (dfm?.EnabledDataFiles == null) return;

            // v0.7.7 searched semantic DataBag values only inside data-file families whose
            // type/path looked network-related. The real run found no exact DeerIdles / MotionSwimming_Mammal /
            // DEER_ON_FOOT occurrence. v0.7.8 removed the type-name assumption; v0.7.9 also feeds the
            // Ped MovementClipSet/ClipDictionary collision hashes into that same raw scan. Scan every enabled
            // data-file entry for exact authoritative anchors, then DataBag-decode only hit files. Raw hits remain diagnostic.
            var tokens = new List<Rdr2MovementNetworkToken>();
            var tokenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void AddTokenWithHash(string kind, string name, uint hash)
            {
                if (string.IsNullOrWhiteSpace(name) || hash == 0) return;
                var trimmed = name.Trim();
                if (trimmed.Length < 3 || trimmed.Length > 160) return;
                var key = $"{trimmed}|{hash}";
                if (!tokenKeys.Add(key)) return;
                tokens.Add(new Rdr2MovementNetworkToken { Kind = kind, Name = trimmed, Hash = hash });
            }

            void AddToken(string kind, string name)
            {
                if (string.IsNullOrWhiteSpace(name)) return;
                var trimmed = name.Trim();
                if (trimmed.Length < 3 || trimmed.Length > 160) return;
                var hash = new JenkHash(trimmed.ToLowerInvariant()).Hash;
                AddTokenWithHash(kind, trimmed, hash);
            }

            foreach (var token in report.MovementNetworkTokens ?? new List<Rdr2MovementNetworkToken>())
                AddTokenWithHash(token.Kind, token.Name, token.Hash);

            // v0.7.8 proved the raw scanner can recover exact motion-task clip-set hashes
            // from CLIP_SETS_FILE. Include the two Ped-level collision hashes explicitly;
            // hashing their collision-label strings would be incorrect.
            if (report.MovementClipSetHashParsed && report.MovementClipSetHash != 0)
                AddTokenWithHash("ped-movement-clipset", report.MovementClipSetName ?? FormatHash(report.MovementClipSetHash), report.MovementClipSetHash);
            if (report.RequestedClipDictionaryHash != 0 && !string.IsNullOrWhiteSpace(report.ClipDictionaryName))
                AddTokenWithHash("ped-clip-dictionary", report.ClipDictionaryName, report.RequestedClipDictionaryHash);

            if (report.MotionTaskDataset != null)
            {
                AddToken("motion-task-fall-clipset", report.MotionTaskDataset.FallClipSetHash);
                AddToken("motion-task-eye-clipset", report.MotionTaskDataset.EyeIdleClipSetHash);
                AddToken("motion-task-swim-clipset", report.MotionTaskDataset.SwimmingClipSetHash);
                AddToken("motion-task-swim-base-clipset", report.MotionTaskDataset.SwimmingClipSetBaseHash);
                foreach (var idle in report.MotionTaskDataset.IdleClipSets ?? new List<string>())
                    AddToken("motion-task-idle-clipset", idle);
            }

            // Secondary task anchors are useful for locating hidden task/network resources, but they
            // are not promoted as locomotion authority. Keep the set intentionally small and textual.
            foreach (var scalar in report.PedTaskDataset?.LeafScalars ?? new List<string>())
            {
                if (!IsTaskReferenceScalar(scalar)) continue;
                var eq = scalar.IndexOf('=');
                if (eq < 0 || eq + 1 >= scalar.Length) continue;
                var value = scalar.Substring(eq + 1).Trim();
                if (value.Length < 4 || value.Length > 128 || !value.Any(char.IsLetter)) continue;
                if (string.Equals(value, "deer", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(value, "animal", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(value, "mammal", StringComparison.OrdinalIgnoreCase)) continue;
                AddToken("ped-task-anchor", value);
                if (tokens.Count >= 28) break;
            }

            report.GlobalRawReferenceTokens.AddRange(tokens);
            log?.Invoke($"[RDR-ANIM] Global raw metadata probe: tokens={tokens.Count:N0}, enabledTypes={dfm.EnabledDataFiles.Count:N0}");
            foreach (var token in tokens.Take(40))
                log?.Invoke($"[RDR-ANIM] raw-reference-token kind={token.Kind} name={token.Name} hash={FormatHash(token.Hash)}");
            if (tokens.Count == 0) return;

            static int IndexOfBytes(byte[] data, byte[] needle)
            {
                if (data == null || needle == null || needle.Length == 0 || data.Length < needle.Length) return -1;
                var limit = data.Length - needle.Length;
                for (var i = 0; i <= limit; i++)
                {
                    if (data[i] != needle[0]) continue;
                    var ok = true;
                    for (var j = 1; j < needle.Length; j++)
                    {
                        if (data[i + j] == needle[j]) continue;
                        ok = false;
                        break;
                    }
                    if (ok) return i;
                }
                return -1;
            }

            static uint ReadUInt32LE(byte[] data, int offset) =>
                (uint)data[offset] |
                ((uint)data[offset + 1] << 8) |
                ((uint)data[offset + 2] << 16) |
                ((uint)data[offset + 3] << 24);

            static uint ReadUInt32BE(byte[] data, int offset) =>
                ((uint)data[offset] << 24) |
                ((uint)data[offset + 1] << 16) |
                ((uint)data[offset + 2] << 8) |
                data[offset + 3];

            var anchorPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrWhiteSpace(report.MotionTaskDataset?.SourcePath)) anchorPaths.Add(report.MotionTaskDataset.SourcePath);
            if (!string.IsNullOrWhiteSpace(report.PedTaskDataset?.SourcePath)) anchorPaths.Add(report.PedTaskDataset.SourcePath);

            var allEntries = new Dictionary<string, (string Type, Rpf8FileEntry Entry)>(StringComparer.OrdinalIgnoreCase);
            foreach (var typeName in dfm.EnabledDataFiles.Keys.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                object container;
                try { container = dfm.EnabledDataFiles[typeName]; }
                catch { continue; }
                if (container is not IEnumerable enumerable) continue;
                var count = 0;
                foreach (var item in enumerable)
                {
                    if (item is not Rpf8FileEntry entry || string.IsNullOrWhiteSpace(entry.Path)) continue;
                    count++;
                    if (count > 8192) break;
                    if (!allEntries.ContainsKey(entry.Path)) allEntries.Add(entry.Path, (typeName, entry));
                    if (allEntries.Count >= 24000) break;
                }
                if (allEntries.Count >= 24000) break;
            }

            report.GlobalRawCandidateFiles = allEntries.Count;
            const long maxTotalBytes = 1536L * 1024L * 1024L;
            const int maxFileBytes = 64 * 1024 * 1024;
            var targetHashes = new HashSet<uint>(tokens.Select(x => x.Hash));
            var matchedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var hitKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var pair in allEntries)
            {
                if (report.GlobalRawBytesScanned >= maxTotalBytes)
                {
                    report.GlobalRawScanTruncated = true;
                    break;
                }

                var typeName = pair.Value.Type;
                var entry = pair.Value.Entry;
                byte[] data;
                try { data = manager.GetFileData(entry.Path); }
                catch (Exception ex)
                {
                    report.GlobalRawErrors++;
                    if (report.GlobalRawErrors <= 20)
                        log?.Invoke($"[RDR-ANIM] raw-reference-error type={typeName} path={entry.Path} error={ex.GetType().Name}: {ex.Message}");
                    continue;
                }
                if (data == null || data.Length == 0) continue;
                if (data.Length > maxFileBytes)
                {
                    report.GlobalRawFilesSkippedLarge++;
                    continue;
                }

                report.GlobalRawFilesScanned++;
                report.GlobalRawBytesScanned += data.LongLength;
                var foundHashes = new Dictionary<uint, (int Offset, string Evidence)>();
                if (data.Length >= 4)
                {
                    for (var i = 0; i <= data.Length - 4; i++)
                    {
                        var le = ReadUInt32LE(data, i);
                        if (targetHashes.Contains(le) && !foundHashes.ContainsKey(le))
                            foundHashes.Add(le, (i, "hash-le"));
                        var be = ReadUInt32BE(data, i);
                        if (be != le && targetHashes.Contains(be) && !foundHashes.ContainsKey(be))
                            foundHashes.Add(be, (i, "hash-be"));
                        if (foundHashes.Count == targetHashes.Count) break;
                    }
                }

                foreach (var token in tokens)
                {
                    var offset = -1;
                    var evidence = string.Empty;
                    if (foundHashes.TryGetValue(token.Hash, out var hashHit))
                    {
                        offset = hashHit.Offset;
                        evidence = hashHit.Evidence;
                    }
                    else if (data.Length <= 16 * 1024 * 1024 &&
                             (token.Kind.IndexOf("network", StringComparison.OrdinalIgnoreCase) >= 0 ||
                              string.Equals(token.Kind, "on-foot-type", StringComparison.OrdinalIgnoreCase) ||
                              string.Equals(token.Kind, "ped-task-anchor", StringComparison.OrdinalIgnoreCase)))
                    {
                        var exact = Encoding.UTF8.GetBytes(token.Name);
                        offset = IndexOfBytes(data, exact);
                        if (offset >= 0) evidence = "utf8-text";
                        if (offset < 0)
                        {
                            var lower = token.Name.ToLowerInvariant();
                            if (!string.Equals(lower, token.Name, StringComparison.Ordinal))
                            {
                                offset = IndexOfBytes(data, Encoding.UTF8.GetBytes(lower));
                                if (offset >= 0) evidence = "utf8-lower";
                            }
                        }
                    }
                    if (offset < 0) continue;

                    var downstream = !anchorPaths.Contains(entry.Path);
                    var key = $"{entry.Path}|{token.Hash}|{evidence}";
                    if (!hitKeys.Add(key)) continue;
                    matchedFiles.Add(entry.Path);
                    report.GlobalRawDirectHits++;
                    if (downstream) report.GlobalRawDownstreamHits++;
                    if (report.GlobalRawReferenceHits.Count < 300)
                    {
                        report.GlobalRawReferenceHits.Add(new Rdr2RawMetadataReferenceHit
                        {
                            DataFileType = typeName,
                            Path = entry.Path,
                            FileSize = data.Length,
                            TokenKind = token.Kind,
                            TokenName = token.Name,
                            TokenHash = token.Hash,
                            Evidence = evidence,
                            ByteOffset = offset,
                            Downstream = downstream,
                        });
                    }
                    if (report.GlobalRawDirectHits <= 120)
                        log?.Invoke($"[RDR-ANIM] raw-reference-hit type={typeName} path={entry.Path} token={token.Name} hash={FormatHash(token.Hash)} evidence={evidence} offset={offset:N0} downstream={(downstream ? "YES" : "NO")}");
                }
            }

            // Decode only raw-hit files so obfuscated DataFile type names/path names no longer matter.
            foreach (var path in matchedFiles.Take(80))
            {
                if (!allEntries.TryGetValue(path, out var source)) continue;
                object bag = null;
                try { bag = manager.GetFileDataBag(path); }
                catch (Exception ex)
                {
                    report.GlobalRawErrors++;
                    if (report.GlobalRawErrors <= 20)
                        log?.Invoke($"[RDR-ANIM] raw-reference-databag-error type={source.Type} path={path} error={ex.GetType().Name}: {ex.Message}");
                }
                if (bag == null) continue;
                report.GlobalRawSemanticFilesDecoded++;

                var fileTokens = report.GlobalRawReferenceHits
                    .Where(x => string.Equals(x.Path, path, StringComparison.OrdinalIgnoreCase))
                    .Select(x => tokens.FirstOrDefault(t => t.Hash == x.TokenHash && string.Equals(t.Name, x.TokenName, StringComparison.OrdinalIgnoreCase)))
                    .Where(x => x != null)
                    .Distinct()
                    .ToArray();

                foreach (var indexed in EnumerateDataBagIndexedEntries(bag, 24000))
                {
                    var semantic = FlattenDataBagSemanticScalars(indexed.Entry, 12, 16000, 1100);
                    if (semantic.Count == 0) continue;
                    TryGetDataBagEntryKeyHash(indexed.Entry, out var entryKeyHash, out var entryKeyText);

                    foreach (var token in fileTokens)
                    {
                        var hashSuffix = ".Hash=" + token.Hash.ToString(CultureInfo.InvariantCulture);
                        var matching = semantic.Where(line =>
                        {
                            if (string.IsNullOrWhiteSpace(line)) return false;
                            if (line.EndsWith(hashSuffix, StringComparison.OrdinalIgnoreCase)) return true;
                            var eq = line.IndexOf('=');
                            var value = eq >= 0 ? line.Substring(eq + 1).Trim() : line.Trim();
                            return string.Equals(value, token.Name, StringComparison.OrdinalIgnoreCase);
                        }).Take(24).ToList();
                        if (matching.Count == 0) continue;

                        report.GlobalRawSemanticHits++;
                        if (report.GlobalRawReferenceHits.Count < 400)
                        {
                            report.GlobalRawReferenceHits.Add(new Rdr2RawMetadataReferenceHit
                            {
                                DataFileType = source.Type,
                                Path = path,
                                TokenKind = token.Kind,
                                TokenName = token.Name,
                                TokenHash = token.Hash,
                                Evidence = "databag-semantic",
                                ByteOffset = -1,
                                Downstream = !anchorPaths.Contains(path),
                                EntryIndex = indexed.Index,
                                EntryKeyHash = entryKeyHash,
                                EntryKeyText = entryKeyText,
                                MatchingScalars = matching,
                                SemanticScalars = semantic.Take(700).ToList(),
                            });
                        }
                        if (report.GlobalRawSemanticHits <= 100)
                            log?.Invoke($"[RDR-ANIM] raw-reference-semantic type={source.Type} path={path} entry={indexed.Index} key={entryKeyText ?? (entryKeyHash == 0 ? "-" : FormatHash(entryKeyHash))} token={token.Name} fields={string.Join(",", matching.Select(x => x.Split('=')[0]).Take(10))}");
                    }
                }
            }

            log?.Invoke(
                $"[RDR-ANIM] Global raw metadata result: candidates={report.GlobalRawCandidateFiles:N0}, files={report.GlobalRawFilesScanned:N0}, " +
                $"bytes={report.GlobalRawBytesScanned:N0}, skippedLarge={report.GlobalRawFilesSkippedLarge:N0}, rawHits={report.GlobalRawDirectHits:N0}, " +
                $"downstreamHits={report.GlobalRawDownstreamHits:N0}, semanticFiles={report.GlobalRawSemanticFilesDecoded:N0}, " +
                $"semanticHits={report.GlobalRawSemanticHits:N0}, truncated={(report.GlobalRawScanTruncated ? "YES" : "NO")}, errors={report.GlobalRawErrors:N0}");
        }



        private static Rpf8FileEntry ResolveYcdByLogicalClipDictionaryHash(
            Rpf8FileManager manager,
            uint dictionaryHash,
            string dictionaryName,
            Rdr2AnimationDiscoveryReport report,
            Action<string> log,
            out string resolutionKind)
        {
            resolutionKind = "none";
            if (manager == null || report == null || dictionaryHash == 0) return null;

            // v0.7.12 proved the exact MovementClipSet fwClipSet, but its DictionaryId
            // (0x322DBB3B for the Golden Deer) is not a physical YCD file hash.
            // In RSC8 the authoritative identity can instead be the logical clip-dictionary
            // name/hash stored inside the YCD. Probe stream YCDs for that internal identity.
            const int entryBudget = 40000;
            const long byteBudget = 8L * 1024L * 1024L * 1024L;
            const int familyEntryBudget = 5000;
            report.LogicalYcdDictionaryEntryBudget = entryBudget;
            report.LogicalYcdDictionaryFamilyEntryBudget = familyEntryBudget;

            var ycdEntries = manager.EntryDict.Values
                .OfType<Rpf8FileEntry>()
                .Where(x => x.FileExtId == Rpf8FileExt.ycd)
                .Where(x => !string.IsNullOrWhiteSpace(x.Path))
                .GroupBy(x => x.Path, StringComparer.OrdinalIgnoreCase)
                .Select(x => x.First())
                .OrderBy(x => x.Path, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            report.LogicalYcdDictionaryEntriesTotal = ycdEntries.Length;
            log?.Invoke(
                $"[RDR-ANIM] Logical YCD dictionary scan: dict={dictionaryName ?? FormatHash(dictionaryHash)} " +
                $"hash={FormatHash(dictionaryHash)} totalYcd={ycdEntries.Length:N0} entryBudget={entryBudget:N0}");

            bool ContainsHash(byte[] data, uint target)
            {
                if (data == null || data.Length < 4) return false;
                var le = new byte[]
                {
                    (byte)(target & 0xFF),
                    (byte)((target >> 8) & 0xFF),
                    (byte)((target >> 16) & 0xFF),
                    (byte)((target >> 24) & 0xFF),
                };
                var be = new byte[] { le[3], le[2], le[1], le[0] };
                var span = data.AsSpan();
                return span.IndexOf(le.AsSpan()) >= 0 || span.IndexOf(be.AsSpan()) >= 0;
            }

            uint GetInternalDictionaryHash(object clips, out string internalName, out string evidence)
            {
                internalName = null;
                evidence = null;
                if (clips == null) return 0;

                try { internalName = GetPublicMemberValue(clips, "Name") as string; } catch { }

                foreach (var memberName in new[] { "NameHash", "DictionaryHash", "Hash" })
                {
                    try
                    {
                        var value = GetPublicMemberValue(clips, memberName);
                        if (TryGetHashLikeUInt(value, out var explicitHash, out var explicitText) && explicitHash != 0)
                        {
                            if (string.IsNullOrWhiteSpace(internalName))
                                internalName = explicitText;
                            evidence = $"clips.{memberName}";
                            return explicitHash;
                        }
                    }
                    catch { }
                }

                if (string.IsNullOrWhiteSpace(internalName)) return 0;
                if (TryParseCollisionHash(internalName, out var collisionHash))
                {
                    evidence = "clips.Name-collision";
                    return collisionHash;
                }

                evidence = "jenk(clips.Name)";
                return new JenkHash(internalName.ToLowerInvariant()).Hash;
            }

            var matches = new List<(Rpf8FileEntry Entry, string InternalName, uint InternalHash, string Evidence)>();

            // v0.7.15: the seven verified DEER control dictionaries all live in the
            // clip_creatures_mammal stream family. Before scanning gigabytes of raw YCD
            // bytes, semantically inspect that entire family and compare the loaded
            // clip dictionary identity directly. This catches dictionaries whose logical
            // name is stored as a string rather than as the 32-bit hash in raw bytes.
            var familyEntries = ycdEntries
                .Where(x =>
                {
                    var path = (x.Path ?? string.Empty).Replace('/', '\\');
                    return path.IndexOf("clip_creatures_mammal", StringComparison.OrdinalIgnoreCase) >= 0;
                })
                .ToArray();

            report.LogicalYcdDictionaryFamilyEntriesTotal = familyEntries.Length;
            log?.Invoke(
                $"[RDR-ANIM] Logical YCD family scan: family=clip_creatures_mammal " +
                $"entries={familyEntries.Length:N0} budget={familyEntryBudget:N0} hash={FormatHash(dictionaryHash)}");

            var familyMatches = new List<(Rpf8FileEntry Entry, string InternalName, uint InternalHash, string Evidence)>();
            foreach (var entry in familyEntries.Take(familyEntryBudget))
            {
                try
                {
                    var ycd = manager.LoadFilePack<YcdFile>(entry);
                    var clips = ycd?.Clips;
                    if (clips == null) continue;
                    report.LogicalYcdDictionaryFamilyFilesLoaded++;

                    var internalHash = GetInternalDictionaryHash(clips, out var internalName, out var evidence);
                    if (internalHash != dictionaryHash) continue;

                    var familyEvidence = "clip_creatures_mammal-family:" + (evidence ?? "internal-hash");
                    familyMatches.Add((entry, internalName, internalHash, familyEvidence));
                    if (!matches.Any(x => string.Equals(x.Entry.Path, entry.Path, StringComparison.OrdinalIgnoreCase)))
                        matches.Add((entry, internalName, internalHash, familyEvidence));

                    report.LogicalYcdDictionaryMatches.Add(new Rdr2LogicalYcdDictionaryMatch
                    {
                        DictionaryName = dictionaryName,
                        DictionaryHash = dictionaryHash,
                        YcdPath = entry.Path,
                        YcdFileHash = entry.FileHash.Hash,
                        InternalDictionaryName = internalName,
                        InternalDictionaryHash = internalHash,
                        Evidence = familyEvidence,
                    });

                    log?.Invoke(
                        $"[RDR-ANIM] logical-ycd-family-match hash={FormatHash(dictionaryHash)} " +
                        $"internal={internalName ?? "-"} evidence={familyEvidence} " +
                        $"fileHash=0x{entry.FileHash.Hash:X8} path={entry.Path}");
                }
                catch (Exception ex)
                {
                    report.LogicalYcdDictionaryFamilyErrors++;
                    if (report.LogicalYcdDictionaryFamilyErrors <= 20)
                        log?.Invoke($"[RDR-ANIM] logical-ycd-family-error path={entry.Path} error={ex.GetType().Name}: {ex.Message}");
                }
            }

            report.LogicalYcdDictionaryFamilyExactMatches = familyMatches.Count;
            report.LogicalYcdDictionaryFamilyScanTruncated = familyEntries.Length > familyEntryBudget;
            log?.Invoke(
                $"[RDR-ANIM] Logical YCD family result: loaded={report.LogicalYcdDictionaryFamilyFilesLoaded:N0}, " +
                $"exactMatches={familyMatches.Count:N0}, ambiguous={(familyMatches.Count > 1 ? "YES" : "NO")}, " +
                $"truncated={(report.LogicalYcdDictionaryFamilyScanTruncated ? "YES" : "NO")}, " +
                $"errors={report.LogicalYcdDictionaryFamilyErrors:N0}");

            // A complete unique semantic match inside the exact stream family used by all
            // verified DEER control dictionaries is strong enough to resolve the physical
            // YCD. Keep ambiguity/truncation conservative.
            if (familyMatches.Count == 1 && !report.LogicalYcdDictionaryFamilyScanTruncated)
            {
                report.LogicalYcdDictionaryExactMatches = 1;
                report.LogicalYcdDictionaryAmbiguous = false;
                report.LogicalYcdDictionaryResolvedByFamilyScan = true;
                resolutionKind = "exact-internal-clip-dictionary-hash-creatures-mammal-family";
                return familyMatches[0].Entry;
            }

            foreach (var entry in ycdEntries.Take(entryBudget))
            {
                if (report.LogicalYcdDictionaryBytesScanned >= byteBudget)
                {
                    report.LogicalYcdDictionaryScanTruncated = true;
                    break;
                }

                byte[] raw = null;
                try
                {
                    raw = manager.GetFileData(entry.Path);
                    report.LogicalYcdDictionaryFilesScanned++;
                    if (raw != null) report.LogicalYcdDictionaryBytesScanned += raw.LongLength;
                }
                catch (Exception ex)
                {
                    report.LogicalYcdDictionaryErrors++;
                    if (report.LogicalYcdDictionaryErrors <= 20)
                        log?.Invoke($"[RDR-ANIM] logical-ycd-dictionary-error stage=raw path={entry.Path} error={ex.GetType().Name}: {ex.Message}");
                    continue;
                }

                if (!ContainsHash(raw, dictionaryHash)) continue;
                report.LogicalYcdDictionaryRawHashHits++;

                try
                {
                    var ycd = manager.LoadFilePack<YcdFile>(entry);
                    var clips = ycd?.Clips;
                    if (clips == null) continue;
                    report.LogicalYcdDictionaryFilesLoaded++;

                    var internalHash = GetInternalDictionaryHash(clips, out var internalName, out var evidence);
                    if (internalHash != dictionaryHash) continue;

                    if (!matches.Any(x => string.Equals(x.Entry.Path, entry.Path, StringComparison.OrdinalIgnoreCase)))
                    {
                        matches.Add((entry, internalName, internalHash, evidence));
                        report.LogicalYcdDictionaryMatches.Add(new Rdr2LogicalYcdDictionaryMatch
                        {
                            DictionaryName = dictionaryName,
                            DictionaryHash = dictionaryHash,
                            YcdPath = entry.Path,
                            YcdFileHash = entry.FileHash.Hash,
                            InternalDictionaryName = internalName,
                            InternalDictionaryHash = internalHash,
                            Evidence = evidence,
                        });
                    }

                    log?.Invoke(
                        $"[RDR-ANIM] logical-ycd-dictionary-match hash={FormatHash(dictionaryHash)} " +
                        $"internal={internalName ?? "-"} evidence={evidence ?? "-"} fileHash=0x{entry.FileHash.Hash:X8} path={entry.Path}");
                }
                catch (Exception ex)
                {
                    report.LogicalYcdDictionaryErrors++;
                    if (report.LogicalYcdDictionaryErrors <= 20)
                        log?.Invoke($"[RDR-ANIM] logical-ycd-dictionary-error stage=load path={entry.Path} error={ex.GetType().Name}: {ex.Message}");
                }
            }

            if (ycdEntries.Length > entryBudget)
                report.LogicalYcdDictionaryScanTruncated = true;

            report.LogicalYcdDictionaryExactMatches = matches.Count;
            report.LogicalYcdDictionaryAmbiguous = matches.Count > 1;

            log?.Invoke(
                $"[RDR-ANIM] Logical YCD dictionary result: scanned={report.LogicalYcdDictionaryFilesScanned:N0}, " +
                $"bytes={report.LogicalYcdDictionaryBytesScanned:N0}, rawHits={report.LogicalYcdDictionaryRawHashHits:N0}, " +
                $"loaded={report.LogicalYcdDictionaryFilesLoaded:N0}, exactMatches={matches.Count:N0}, " +
                $"ambiguous={(report.LogicalYcdDictionaryAmbiguous ? "YES" : "NO")}, " +
                $"truncated={(report.LogicalYcdDictionaryScanTruncated ? "YES" : "NO")}, errors={report.LogicalYcdDictionaryErrors:N0}");

            // Only a complete, unique internal-dictionary match is authoritative enough
            // to become the movement YCD. Ambiguous or truncated scans stay diagnostic.
            if (matches.Count == 1 && !report.LogicalYcdDictionaryScanTruncated)
            {
                resolutionKind = "exact-internal-clip-dictionary-hash";
                return matches[0].Entry;
            }

            if (matches.Count > 1) resolutionKind = "ambiguous-internal-clip-dictionary-hash";
            else if (report.LogicalYcdDictionaryScanTruncated) resolutionKind = "incomplete-internal-clip-dictionary-scan";
            return null;
        }

        private static void HydrateAuthoritativeMovementYcd(
            Rpf8FileManager manager,
            HashSet<ushort> skeletonTags,
            HashSet<string> seen,
            Rdr2AnimationDiscoveryReport report,
            Action<string> log)
        {
            if (manager == null || report == null || skeletonTags == null || seen == null) return;
            if (!report.MovementClipSetAuthoritativeYcd) return;

            var paths = report.MovementClipSetYcdMatches
                .Where(x => !string.IsNullOrWhiteSpace(x.Path))
                .Select(x => x.Path)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            foreach (var path in paths)
            {
                try
                {
                    var entry = manager.EntryDict.Values
                        .OfType<Rpf8FileEntry>()
                        .FirstOrDefault(x =>
                            x.FileExtId == Rpf8FileExt.ycd &&
                            string.Equals(x.Path, path, StringComparison.OrdinalIgnoreCase));
                    if (entry == null) continue;

                    var ycd = manager.LoadFilePack<YcdFile>(entry);
                    var clips = ycd?.Clips;
                    if (clips == null) continue;

                    var animationsBefore = report.AnimationEntries.Count;
                    CaptureClips(clips, entry.Path, report, log: null);

                    if (clips.AnimDicts.Items != null)
                    {
                        for (var i = 0; i < clips.AnimDicts.Items.Length; i++)
                        {
                            var dict = clips.AnimDicts.Items[i];
                            if (dict == null) continue;
                            report.AnimationDictionaries++;
                            AddDictionary(
                                dict,
                                $"authoritative-movement-embedded:{i}",
                                entry.Path,
                                skeletonTags,
                                report,
                                seen,
                                log: null);
                        }
                    }

                    if (clips.AnimDictImports.Items != null)
                    {
                        foreach (var import in clips.AnimDictImports.Items)
                        {
                            var yadEntry = manager.DataFileMgr?.TryGetStreamEntry(import.Hash, Rpf8FileExt.yad);
                            if (yadEntry == null) continue;
                            var yad = manager.LoadFilePack<YadFile>(yadEntry);
                            var dict = yad?.Anims;
                            if (dict == null) continue;
                            report.AnimationDictionaries++;
                            AddDictionary(
                                dict,
                                "authoritative-movement-import",
                                entry.Path + " -> " + yadEntry.Path,
                                skeletonTags,
                                report,
                                seen,
                                log: null);
                        }
                    }

                    report.AuthoritativeMovementYcdGraphsLoaded++;
                    var added = Math.Max(0, report.AnimationEntries.Count - animationsBefore);
                    report.AuthoritativeMovementYcdAnimationsAdded += added;

                    log?.Invoke(
                        $"[RDR-ANIM] authoritative-movement-ycd-hydrate path={entry.Path} " +
                        $"clipDictionary={clips.Name ?? "(unknown)"} addedAnimations={added:N0}");
                }
                catch (Exception ex)
                {
                    report.AuthoritativeMovementYcdHydrationErrors++;
                    if (report.AuthoritativeMovementYcdHydrationErrors <= 20)
                        log?.Invoke($"[RDR-ANIM] authoritative-movement-ycd-hydrate-error path={path} error={ex.GetType().Name}: {ex.Message}");
                }
            }

            if (paths.Length > 0)
            {
                log?.Invoke(
                    $"[RDR-ANIM] Authoritative movement YCD hydration result: requested={paths.Length:N0}, " +
                    $"loaded={report.AuthoritativeMovementYcdGraphsLoaded:N0}, addedAnimations={report.AuthoritativeMovementYcdAnimationsAdded:N0}, " +
                    $"errors={report.AuthoritativeMovementYcdHydrationErrors:N0}");
            }
        }

        private static void ProbeAuthoritativeClipSetChains(
            Rpf8FileManager manager,
            Rdr2AnimationDiscoveryReport report,
            Action<string> log)
        {
            if (manager == null || report == null) return;
            var dfm = manager.DataFileMgr;
            if (dfm?.EnabledDataFiles == null || !dfm.EnabledDataFiles.ContainsKey("CLIP_SETS_FILE"))
                return;

            // v0.7.8 produced the first deterministic downstream edge:
            // DEER motion-task clip-set identifiers -> exact CLIP_SETS_FILE keys.
            // v0.7.9 follows those exact fwClipSet entries to DictionaryIds and then to
            // exact streamed YCDs. Crucially, it also tests Ped MovementClipSet=0xBB22CDED
            // as a CLIP_SETS key for the first time. Only that Ped MovementClipSet branch
            // may be promoted to MovementClipSetAuthoritativeYcd; fall/swim/idle controls
            // remain proof/diagnostic chains and cannot by themselves open the bake gate.

            var anchors = new List<(string Kind, string Name, uint Hash)>();
            var anchorKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void AddAnchorHash(string kind, string name, uint hash)
            {
                if (string.IsNullOrWhiteSpace(name) || hash == 0) return;
                var key = $"{kind}|{hash}";
                if (!anchorKeys.Add(key)) return;
                anchors.Add((kind, name.Trim(), hash));
            }

            void AddAnchor(string kind, string name)
            {
                if (string.IsNullOrWhiteSpace(name)) return;
                var trimmed = name.Trim();
                uint hash;
                if (!TryParseCollisionHash(trimmed, out hash))
                    hash = new JenkHash(trimmed.ToLowerInvariant()).Hash;
                AddAnchorHash(kind, trimmed, hash);
            }

            if (report.MovementClipSetHashParsed && report.MovementClipSetHash != 0)
                AddAnchorHash("ped-movement-clipset", report.MovementClipSetName ?? FormatHash(report.MovementClipSetHash), report.MovementClipSetHash);

            if (report.MotionTaskDataset != null)
            {
                AddAnchor("motion-task-fall-clipset", report.MotionTaskDataset.FallClipSetHash);
                AddAnchor("motion-task-eye-clipset", report.MotionTaskDataset.EyeIdleClipSetHash);
                AddAnchor("motion-task-swim-clipset", report.MotionTaskDataset.SwimmingClipSetHash);
                AddAnchor("motion-task-swim-base-clipset", report.MotionTaskDataset.SwimmingClipSetBaseHash);
                foreach (var idle in report.MotionTaskDataset.IdleClipSets ?? new List<string>())
                    AddAnchor("motion-task-idle-clipset", idle);
            }

            // v0.7.11 proved the movement clip-set key exists at CLIP_SETS entry 28062.
            // The previous 28,000-entry ceiling therefore produced a false negative.
            // Keep the scan bounded but above the verified high-water mark.
            const int clipSetEntryBudget = 40000;
            report.AuthoritativeClipSetEntryBudget = clipSetEntryBudget;

            report.AuthoritativeClipSetAnchorCount = anchors.Count;
            log?.Invoke($"[RDR-ANIM] Authoritative clip-set chain probe: anchors={anchors.Count:N0}, entryBudget={clipSetEntryBudget:N0}");
            foreach (var anchor in anchors)
                log?.Invoke($"[RDR-ANIM] authoritative-clipset-anchor kind={anchor.Kind} name={anchor.Name} hash={FormatHash(anchor.Hash)}");
            if (anchors.Count == 0) return;

            var targetHashes = anchors.Select(x => x.Hash).ToHashSet();
            var matchedEntries = new List<(string Path, int Index, uint KeyHash, string KeyText, object Entry)>();

            object container;
            try { container = dfm.EnabledDataFiles["CLIP_SETS_FILE"]; }
            catch { return; }
            if (container is not IEnumerable enumerable) return;

            foreach (var item in enumerable)
            {
                if (item is not Rpf8FileEntry fileEntry || string.IsNullOrWhiteSpace(fileEntry.Path)) continue;
                object bag = null;
                try { bag = manager.GetFileDataBag(fileEntry.Path); }
                catch (Exception ex)
                {
                    report.AuthoritativeClipSetErrors++;
                    if (report.AuthoritativeClipSetErrors <= 20)
                        log?.Invoke($"[RDR-ANIM] authoritative-clipset-error path={fileEntry.Path} error={ex.GetType().Name}: {ex.Message}");
                }
                if (bag == null) continue;

                foreach (var indexed in EnumerateDataBagIndexedEntries(bag, clipSetEntryBudget))
                {
                    if (!TryGetDataBagEntryKeyHash(indexed.Entry, out var keyHash, out var keyText) || keyHash == 0)
                        continue;
                    if (!targetHashes.Contains(keyHash)) continue;
                    matchedEntries.Add((fileEntry.Path, indexed.Index, keyHash, keyText, indexed.Entry));
                }
            }

            report.AuthoritativeClipSetExactEntries = matchedEntries.Count;

            Rpf8FileEntry ResolveExactYcd(string dictionaryName, out uint dictHash, out string kind)
            {
                dictHash = 0;
                kind = "none";
                if (string.IsNullOrWhiteSpace(dictionaryName)) return null;
                var trimmed = dictionaryName.Trim();
                if (!TryParseCollisionHash(trimmed, out dictHash))
                    dictHash = new JenkHash(trimmed.ToLowerInvariant()).Hash;
                if (dictHash == 0) return null;

                var stream = dfm.TryGetStreamEntry(new JenkHash(dictHash), Rpf8FileExt.ycd);
                if (stream != null)
                {
                    kind = "exact-stream-hash";
                    return stream;
                }

                // CS1628 guard: never capture an out parameter inside LINQ/lambdas.
                // Copy the resolved hash to an ordinary local first.
                var resolvedDictHash = dictHash;
                var byHash = manager.EntryDict.Values
                    .OfType<Rpf8FileEntry>()
                    .FirstOrDefault(x => x.FileExtId == Rpf8FileExt.ycd && x.FileHash.Hash == resolvedDictHash);
                if (byHash != null)
                {
                    kind = "exact-file-hash";
                    return byHash;
                }

                if (!TryParseCollisionHash(trimmed, out _))
                {
                    var byName = manager.EntryDict.Values
                        .OfType<Rpf8FileEntry>()
                        .FirstOrDefault(x =>
                            x.FileExtId == Rpf8FileExt.ycd &&
                            string.Equals(Path.GetFileNameWithoutExtension(x.Name), trimmed, StringComparison.OrdinalIgnoreCase));
                    if (byName != null)
                    {
                        kind = "exact-name";
                        return byName;
                    }
                }
                return null;
            }

            foreach (var matched in matchedEntries)
            {
                var isMovementEntry =
                    report.MovementClipSetHashParsed &&
                    report.MovementClipSetHash != 0 &&
                    matched.KeyHash == report.MovementClipSetHash;

                // The authoritative movement fwClipSet can be substantially larger than
                // the simple fall/swim/idle controls. Expand only this exact entry with a
                // larger semantic budget so DictionaryIds / Groups are not silently cut.
                var semantic = isMovementEntry
                    ? FlattenDataBagSemanticScalars(matched.Entry, 18, 120000, 12000)
                    : FlattenDataBagSemanticScalars(matched.Entry, 14, 24000, 1800);

                if (isMovementEntry)
                {
                    report.MovementClipSetExactEntryIndex = matched.Index;
                    report.MovementClipSetExactEntryKeyText = matched.KeyText;
                    report.MovementClipSetExpandedSemanticScalarCount = semantic.Count;
                    log?.Invoke(
                        $"[RDR-ANIM] authoritative-movement-clipset-entry entry={matched.Index} " +
                        $"key={matched.KeyText ?? FormatHash(matched.KeyHash)} semanticScalars={semantic.Count:N0} " +
                        $"entryBudget={clipSetEntryBudget:N0}");
                }

                var dictNames = new List<string>();

                foreach (var scalar in semantic)
                {
                    if (string.IsNullOrWhiteSpace(scalar)) continue;
                    var m = Regex.Match(
                        scalar,
                        @"^entry\.Item\.(?:DictionaryIds\[\d+\]|Groups\[\d+\]\.DictId)=(?<value>.+)$",
                        RegexOptions.IgnoreCase);
                    if (!m.Success) continue;
                    var value = m.Groups["value"].Value?.Trim();
                    if (string.IsNullOrWhiteSpace(value)) continue;
                    if (!dictNames.Any(x => string.Equals(x, value, StringComparison.OrdinalIgnoreCase)))
                        dictNames.Add(value);
                }

                foreach (var anchor in anchors.Where(x => x.Hash == matched.KeyHash))
                {
                    if (string.Equals(anchor.Kind, "ped-movement-clipset", StringComparison.OrdinalIgnoreCase))
                    {
                        report.MovementClipSetExactSemanticEntryHit = true;
                        report.MovementClipSetExactMetadataHit = true;
                    }

                    if (dictNames.Count == 0)
                    {
                        report.AuthoritativeClipSetLinks.Add(new Rdr2AuthoritativeClipSetLink
                        {
                            AnchorKind = anchor.Kind,
                            AnchorName = anchor.Name,
                            AnchorHash = anchor.Hash,
                            ClipSetPath = matched.Path,
                            ClipSetEntryIndex = matched.Index,
                            ClipSetKeyHash = matched.KeyHash,
                            ClipSetKeyText = matched.KeyText,
                            Evidence = "exact-clipset-key-no-dictionary",
                            ClipSetSemanticScalars = semantic.Take(900).ToList(),
                        });
                        log?.Invoke(
                            $"[RDR-ANIM] authoritative-clipset-link kind={anchor.Kind} hash={FormatHash(anchor.Hash)} " +
                            $"entry={matched.Index} key={matched.KeyText ?? FormatHash(matched.KeyHash)} dict=- ycd=-");
                        continue;
                    }

                    foreach (var dictName in dictNames)
                    {
                        var ycd = ResolveExactYcd(dictName, out var dictHash, out var resolution);

                        // v0.7.13: the Golden Deer movement fwClipSet resolves to
                        // DictionaryId 0x322DBB3B, which is not a physical YCD file hash.
                        // For this exact movement branch only, resolve the logical clip-
                        // dictionary identity stored inside stream YCDs.
                        if (ycd == null &&
                            string.Equals(anchor.Kind, "ped-movement-clipset", StringComparison.OrdinalIgnoreCase) &&
                            dictHash != 0)
                        {
                            var logicalYcd = ResolveYcdByLogicalClipDictionaryHash(
                                manager,
                                dictHash,
                                dictName,
                                report,
                                log,
                                out var logicalResolution);
                            if (logicalYcd != null)
                            {
                                ycd = logicalYcd;
                                resolution = logicalResolution;
                            }
                            else if (!string.Equals(logicalResolution, "none", StringComparison.OrdinalIgnoreCase))
                            {
                                resolution = logicalResolution;
                            }
                        }

                        var link = new Rdr2AuthoritativeClipSetLink
                        {
                            AnchorKind = anchor.Kind,
                            AnchorName = anchor.Name,
                            AnchorHash = anchor.Hash,
                            ClipSetPath = matched.Path,
                            ClipSetEntryIndex = matched.Index,
                            ClipSetKeyHash = matched.KeyHash,
                            ClipSetKeyText = matched.KeyText,
                            DictionaryName = dictName,
                            DictionaryHash = dictHash,
                            YcdPath = ycd?.Path,
                            YcdName = ycd == null ? null : Path.GetFileNameWithoutExtension(ycd.Name),
                            YcdFileHash = ycd?.FileHash.Hash ?? 0,
                            YcdResolutionKind = resolution,
                            ExactYcd = ycd != null,
                            Evidence = "motion-task/ped-anchor -> exact CLIP_SETS key -> DictionaryId -> exact YCD",
                            ClipSetSemanticScalars = semantic.Take(900).ToList(),
                        };
                        report.AuthoritativeClipSetLinks.Add(link);
                        report.AuthoritativeClipSetDictionaryReferences++;
                        if (ycd != null) report.AuthoritativeClipSetExactYcdLinks++;

                        if (string.Equals(anchor.Kind, "ped-movement-clipset", StringComparison.OrdinalIgnoreCase) && ycd != null)
                        {
                            report.MovementClipSetAuthoritativeYcd = true;
                            if (!report.MovementClipSetYcdMatches.Any(x =>
                                string.Equals(x.Path, ycd.Path, StringComparison.OrdinalIgnoreCase) &&
                                x.FileHash == ycd.FileHash.Hash))
                            {
                                report.MovementClipSetYcdMatches.Add(new Rdr2MovementClipSetMatch
                                {
                                    Kind = "metadata-clipset-dictionary",
                                    Path = ycd.Path,
                                    Name = dictName,
                                    FileHash = ycd.FileHash.Hash,
                                    Evidence = $"MovementClipSet {FormatHash(anchor.Hash)} -> CLIP_SETS[{matched.Index}] -> DictionaryId {dictName} ({FormatHash(dictHash)}) -> {resolution}",
                                });
                            }
                        }

                        log?.Invoke(
                            $"[RDR-ANIM] authoritative-clipset-link kind={anchor.Kind} hash={FormatHash(anchor.Hash)} " +
                            $"entry={matched.Index} key={matched.KeyText ?? FormatHash(matched.KeyHash)} " +
                            $"dict={dictName} dictHash={FormatHash(dictHash)} ycd={ycd?.Path ?? "-"} exactYcd={(ycd != null ? "YES" : "NO")}");
                    }
                }
            }

            log?.Invoke(
                $"[RDR-ANIM] Authoritative clip-set chain result: anchors={report.AuthoritativeClipSetAnchorCount:N0}, " +
                $"exactEntries={report.AuthoritativeClipSetExactEntries:N0}, dictionaries={report.AuthoritativeClipSetDictionaryReferences:N0}, " +
                $"exactYcdLinks={report.AuthoritativeClipSetExactYcdLinks:N0}, movementEntry={(report.MovementClipSetExactSemanticEntryHit ? "YES" : "NO")}, " +
                $"movementYcd={(report.MovementClipSetAuthoritativeYcd ? "YES" : "NO")}, errors={report.AuthoritativeClipSetErrors:N0}");
        }

        private static void ProbeAuthoritativeLocoCollectionGraph(
            Rpf8FileManager manager,
            Rdr2AnimationDiscoveryReport report,
            Action<string> log)
        {
            if (manager == null || report == null) return;
            var dfm = manager.DataFileMgr;
            if (dfm?.EnabledDataFiles == null) return;

            // v0.7.10 did not find Ped MovementClipSet=0xBB22CDED as a
            // CLIP_SETS top-level key under the then-bounded authoritative scan.
            // v0.7.11 corrected that conclusion: the TASK_LOCO -> motions graph
            // found an exact CLIP_SETS key at entry 28062, beyond the older 28,000
            // entry scan ceiling. The same real run also preserved the exact DEER edge:
            //   deer -> CollectionIdentifier 0xC780FE33 (selector normal)
            // and motions.ymt contains an exact top-level collection 0xC780FE33.
            // Follow that relationship explicitly instead of forcing MovementClipSet
            // into the wrong metadata level. This checkpoint is proof-only and does
            // not promote ReadyForRsc7Bake.

            const uint deerHash = 0x31E50E10;
            const string motionsSuffix = @"\data\loco\collections\motions.ymt";

            var taskEntries = new List<(string Path, int Index, object Entry, List<string> Semantic)>();
            var targetTaskEntries = new Dictionary<string, HashSet<int>>(StringComparer.OrdinalIgnoreCase);
            foreach (var context in report.MovementMetadataEntryContexts)
            {
                if (!string.Equals(context.DataFileType, "TASK_LOCO_FILE", StringComparison.OrdinalIgnoreCase) ||
                    string.IsNullOrWhiteSpace(context.Path) || context.SemanticScalars == null)
                    continue;

                var deer = context.SemanticScalars.Any(line =>
                    !string.IsNullOrWhiteSpace(line) &&
                    (line.Equals("entry.eHUWMZA_0x95DDA1DE=deer", StringComparison.OrdinalIgnoreCase) ||
                     line.Equals("entry.eHUWMZA_0x95DDA1DE.Hash=" + deerHash.ToString(CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase)));
                var mammal = context.SemanticScalars.Any(line =>
                    string.Equals(line, "entry.FilterSetId=creature_mammal", StringComparison.OrdinalIgnoreCase));
                if (!deer || !mammal) continue;

                if (!targetTaskEntries.TryGetValue(context.Path, out var indices))
                {
                    indices = new HashSet<int>();
                    targetTaskEntries[context.Path] = indices;
                }
                indices.Add(context.EntryIndex);
            }

            // Re-open only the already-proven DEER TASK_LOCO entries with a much larger
            // semantic budget. This keeps the probe bounded while recovering references
            // that were beyond the generic v0.7.3 context limit (notably fallback entry 68).
            foreach (var target in targetTaskEntries)
            {
                object bag = null;
                try { bag = manager.GetFileDataBag(target.Key); }
                catch (Exception ex)
                {
                    report.LocoCollectionErrors++;
                    if (report.LocoCollectionErrors <= 20)
                        log?.Invoke($"[RDR-ANIM] loco-collection-error stage=task-loco path={target.Key} error={ex.GetType().Name}: {ex.Message}");
                }
                if (bag == null) continue;

                foreach (var indexed in EnumerateDataBagIndexedEntries(bag, 2400))
                {
                    if (!target.Value.Contains(indexed.Index)) continue;
                    var semantic = FlattenDataBagSemanticScalars(indexed.Entry, 16, 70000, 6500);
                    taskEntries.Add((target.Key, indexed.Index, indexed.Entry, semantic));
                }
            }

            report.LocoCollectionTaskEntries = taskEntries.Count;

            Dictionary<string, string> ToScalarMap(IEnumerable<string> semantic)
            {
                var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (semantic == null) return map;
                foreach (var line in semantic)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    var key = line.Substring(0, eq).Trim();
                    var value = line.Substring(eq + 1).Trim();
                    if (!map.ContainsKey(key)) map[key] = value;
                }
                return map;
            }

            string GetScalar(Dictionary<string, string> map, string path)
            {
                return map != null && map.TryGetValue(path, out var value) ? value : null;
            }

            uint GetHash(Dictionary<string, string> map, string path)
            {
                var raw = GetScalar(map, path + ".Hash");
                return uint.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : 0;
            }

            int? GetInt(Dictionary<string, string> map, string path)
            {
                var raw = GetScalar(map, path);
                return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : null;
            }

            double? GetDouble(Dictionary<string, string> map, string path)
            {
                var raw = GetScalar(map, path);
                return double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;
            }

            var seedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var task in taskEntries)
            {
                var map = ToScalarMap(task.Semantic);
                foreach (var line in task.Semantic)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var match = Regex.Match(
                        line,
                        @"^entry\.(?<array>[^\[]+)\[(?<index>\d+)\]\.CollectionIdentifier\.Hash=(?<hash>\d+)$",
                        RegexOptions.IgnoreCase);
                    if (!match.Success ||
                        !uint.TryParse(match.Groups["hash"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var collectionHash) ||
                        collectionHash == 0)
                        continue;

                    var arrayName = match.Groups["array"].Value;
                    var refIndex = int.Parse(match.Groups["index"].Value, CultureInfo.InvariantCulture);
                    var prefix = $"entry.{arrayName}[{refIndex}]";
                    var collectionText = GetScalar(map, prefix + ".CollectionIdentifier");
                    var selectorText = GetScalar(map, prefix + ".OdAJOFA_0xE532732B");
                    var selectorHash = GetHash(map, prefix + ".OdAJOFA_0xE532732B");
                    var seedKey = $"{task.Path}|{task.Index}|{collectionHash}|{selectorHash}";
                    if (!seedKeys.Add(seedKey)) continue;

                    var seed = new Rdr2LocoCollectionSeed
                    {
                        TaskLocoPath = task.Path,
                        TaskLocoEntryIndex = task.Index,
                        DeerHash = deerHash,
                        FilterSetId = "creature_mammal",
                        CollectionIdentifier = collectionHash,
                        CollectionText = collectionText,
                        SelectorHash = selectorHash,
                        SelectorText = selectorText,
                        SourceFieldPath = prefix,
                    };
                    report.LocoCollectionSeeds.Add(seed);
                    log?.Invoke(
                        $"[RDR-ANIM] loco-task-collection taskEntry={task.Index} collection={FormatHash(collectionHash)} " +
                        $"selector={(string.IsNullOrWhiteSpace(selectorText) ? (selectorHash == 0 ? "-" : FormatHash(selectorHash)) : selectorText)} " +
                        $"selectorHash={(selectorHash == 0 ? "-" : FormatHash(selectorHash))} source={task.Path}");
                }
            }
            report.LocoCollectionTaskSeedCount = report.LocoCollectionSeeds.Count;

            string motionsDataFileType = null;
            Rpf8FileEntry motionsFile = null;
            foreach (var typeName in dfm.EnabledDataFiles.Keys)
            {
                var container = dfm.EnabledDataFiles[typeName] as IEnumerable;
                if (container == null) continue;
                foreach (var item in container)
                {
                    if (item is not Rpf8FileEntry fileEntry || string.IsNullOrWhiteSpace(fileEntry.Path)) continue;
                    var normalized = fileEntry.Path.Replace('/', '\\');
                    if (!normalized.EndsWith(motionsSuffix, StringComparison.OrdinalIgnoreCase)) continue;
                    motionsDataFileType = typeName;
                    motionsFile = fileEntry;
                    break;
                }
                if (motionsFile != null) break;
            }

            report.LocoCollectionMotionsDataFileType = motionsDataFileType;
            report.LocoCollectionMotionsPath = motionsFile?.Path;
            log?.Invoke(
                $"[RDR-ANIM] Authoritative loco collection graph: taskEntries={report.LocoCollectionTaskEntries:N0}, " +
                $"seeds={report.LocoCollectionTaskSeedCount:N0}, motionsType={motionsDataFileType ?? "-"}, motionsPath={motionsFile?.Path ?? "-"}");

            if (report.LocoCollectionSeeds.Count == 0 || motionsFile == null) return;

            object motionsBag = null;
            try { motionsBag = manager.GetFileDataBag(motionsFile.Path); }
            catch (Exception ex)
            {
                report.LocoCollectionErrors++;
                log?.Invoke($"[RDR-ANIM] loco-collection-error stage=motions-databag path={motionsFile.Path} error={ex.GetType().Name}: {ex.Message}");
            }
            if (motionsBag == null) return;

            var motionsIndex = new Dictionary<uint, List<(int Index, string KeyText, object Entry)>>();
            foreach (var indexed in EnumerateDataBagIndexedEntries(motionsBag, 6000))
            {
                if (!TryGetDataBagEntryKeyHash(indexed.Entry, out var keyHash, out var keyText) || keyHash == 0)
                    continue;
                if (!motionsIndex.TryGetValue(keyHash, out var list))
                {
                    list = new List<(int Index, string KeyText, object Entry)>();
                    motionsIndex[keyHash] = list;
                }
                list.Add((indexed.Index, keyText, indexed.Entry));
            }
            report.LocoCollectionMotionsIndexKeys = motionsIndex.Count;

            Dictionary<uint, List<Rdr2LocoResourceKeyLink>> BuildResourceIndex(string dataFileType, int maxEntries)
            {
                var index = new Dictionary<uint, List<Rdr2LocoResourceKeyLink>>();
                if (!dfm.EnabledDataFiles.ContainsKey(dataFileType)) return index;
                var container = dfm.EnabledDataFiles[dataFileType] as IEnumerable;
                if (container == null) return index;

                foreach (var item in container)
                {
                    if (item is not Rpf8FileEntry fileEntry || string.IsNullOrWhiteSpace(fileEntry.Path)) continue;
                    object bag = null;
                    try { bag = manager.GetFileDataBag(fileEntry.Path); }
                    catch (Exception ex)
                    {
                        report.LocoCollectionErrors++;
                        if (report.LocoCollectionErrors <= 20)
                            log?.Invoke($"[RDR-ANIM] loco-collection-error stage={dataFileType} path={fileEntry.Path} error={ex.GetType().Name}: {ex.Message}");
                    }
                    if (bag == null) continue;

                    foreach (var indexed in EnumerateDataBagIndexedEntries(bag, maxEntries))
                    {
                        if (!TryGetDataBagEntryKeyHash(indexed.Entry, out var keyHash, out var keyText) || keyHash == 0)
                            continue;
                        if (!index.TryGetValue(keyHash, out var list))
                        {
                            list = new List<Rdr2LocoResourceKeyLink>();
                            index[keyHash] = list;
                        }
                        list.Add(new Rdr2LocoResourceKeyLink
                        {
                            ResourceKind = dataFileType,
                            Hash = keyHash,
                            Path = fileEntry.Path,
                            EntryIndex = indexed.Index,
                            KeyText = keyText,
                        });
                    }
                }
                return index;
            }

            var clipIndex = BuildResourceIndex("CLIP_SETS_FILE", 40000);
            var motionSetIndex = BuildResourceIndex("MOTION_SETS_FILE", 12000);
            report.LocoCollectionClipSetIndexKeys = clipIndex.Count;
            report.LocoCollectionMotionSetIndexKeys = motionSetIndex.Count;

            Rdr2LocoMotionNode ReadNode(Dictionary<string, string> map, string prefix)
            {
                if (map == null || string.IsNullOrWhiteSpace(prefix)) return null;
                var node = new Rdr2LocoMotionNode
                {
                    Name = GetScalar(map, prefix + ".Name"),
                    NameHash = GetHash(map, prefix + ".Name"),
                    Motion = GetScalar(map, prefix + ".Motion"),
                    MotionHash = GetHash(map, prefix + ".Motion"),
                    MotionSet = GetScalar(map, prefix + ".MotionSet"),
                    MotionSetHash = GetHash(map, prefix + ".MotionSet"),
                    ClipSet = GetScalar(map, prefix + ".ClipSet"),
                    ClipSetHash = GetHash(map, prefix + ".ClipSet"),
                    MoveNetwork = GetScalar(map, prefix + ".MoveNetwork"),
                    MoveNetworkHash = GetHash(map, prefix + ".MoveNetwork"),
                    MinGait = GetInt(map, prefix + ".MinGait"),
                    MaxGait = GetInt(map, prefix + ".MaxGait"),
                    CurrentGait = GetInt(map, prefix + ".CurrentGait"),
                    MinCurrentGait = GetInt(map, prefix + ".MinCurrentGait"),
                    MaxCurrentGait = GetInt(map, prefix + ".MaxCurrentGait"),
                    Score = GetDouble(map, prefix + ".Score"),
                };

                if (string.IsNullOrWhiteSpace(node.Name) && node.NameHash == 0 &&
                    string.IsNullOrWhiteSpace(node.Motion) && node.MotionHash == 0 &&
                    string.IsNullOrWhiteSpace(node.MotionSet) && node.MotionSetHash == 0 &&
                    string.IsNullOrWhiteSpace(node.ClipSet) && node.ClipSetHash == 0 &&
                    string.IsNullOrWhiteSpace(node.MoveNetwork) && node.MoveNetworkHash == 0 &&
                    node.MinGait == null && node.MaxGait == null && node.Score == null)
                    return null;
                return node;
            }

            string HashOrText(string text, uint hash)
            {
                if (!string.IsNullOrWhiteSpace(text)) return text;
                return hash == 0 ? "-" : FormatHash(hash);
            }

            var graphKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var resourceLinkKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var seed in report.LocoCollectionSeeds)
            {
                if (!motionsIndex.TryGetValue(seed.CollectionIdentifier, out var matchedCollections)) continue;
                foreach (var matched in matchedCollections)
                {
                    var graphKey = $"{seed.TaskLocoPath}|{seed.TaskLocoEntryIndex}|{seed.CollectionIdentifier}|{seed.SelectorHash}|{matched.Index}";
                    if (!graphKeys.Add(graphKey)) continue;

                    var semantic = FlattenDataBagSemanticScalars(matched.Entry, 18, 140000, 14000);
                    var map = ToScalarMap(semantic);
                    var graph = new Rdr2LocoCollectionGraphEntry
                    {
                        TaskLocoPath = seed.TaskLocoPath,
                        TaskLocoEntryIndex = seed.TaskLocoEntryIndex,
                        CollectionIdentifier = seed.CollectionIdentifier,
                        CollectionText = seed.CollectionText,
                        SelectorHash = seed.SelectorHash,
                        SelectorText = seed.SelectorText,
                        MotionsDataFileType = motionsDataFileType,
                        MotionsPath = motionsFile.Path,
                        MotionsEntryIndex = matched.Index,
                        MotionsEntryKeyText = matched.KeyText,
                        ExactCollectionMatch = true,
                    };

                    var motionIndices = new SortedSet<int>();
                    foreach (var line in semantic)
                    {
                        if (string.IsNullOrWhiteSpace(line)) continue;
                        var m = Regex.Match(line, @"^entry\.Item\.Motions\[(?<index>\d+)\]\.", RegexOptions.IgnoreCase);
                        if (m.Success && int.TryParse(m.Groups["index"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var motionIndex))
                            motionIndices.Add(motionIndex);
                    }

                    var clipHashes = new HashSet<uint>();
                    var motionSetHashes = new HashSet<uint>();
                    foreach (var motionIndex in motionIndices)
                    {
                        var prefix = $"entry.Item.Motions[{motionIndex}]";
                        var def = new Rdr2LocoMotionDefinition
                        {
                            MotionIndex = motionIndex,
                            Key = GetScalar(map, prefix + ".Key"),
                            KeyHash = GetHash(map, prefix + ".Key"),
                            Item = ReadNode(map, prefix + ".Item"),
                            Base = ReadNode(map, prefix + ".Item.Base"),
                        };

                        var variantIndices = new SortedSet<int>();
                        foreach (var line in semantic)
                        {
                            if (string.IsNullOrWhiteSpace(line)) continue;
                            var m = Regex.Match(
                                line,
                                "^" + Regex.Escape(prefix + ".Item.Variants[") + @"(?<index>\d+)\]\.",
                                RegexOptions.IgnoreCase);
                            if (m.Success && int.TryParse(m.Groups["index"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var variantIndex))
                                variantIndices.Add(variantIndex);
                        }
                        foreach (var variantIndex in variantIndices)
                        {
                            var variant = ReadNode(map, $"{prefix}.Item.Variants[{variantIndex}]");
                            if (variant == null) continue;
                            variant.VariantIndex = variantIndex;
                            def.Variants.Add(variant);
                        }

                        void CollectNode(Rdr2LocoMotionNode node)
                        {
                            if (node == null) return;
                            if (node.ClipSetHash != 0) clipHashes.Add(node.ClipSetHash);
                            if (node.MotionSetHash != 0) motionSetHashes.Add(node.MotionSetHash);
                            if (report.MovementClipSetHash != 0 && node.ClipSetHash == report.MovementClipSetHash)
                            {
                                graph.UsesMovementClipSet = true;
                                report.LocoCollectionMovementClipSetUses++;
                            }
                        }
                        CollectNode(def.Item);
                        CollectNode(def.Base);
                        foreach (var variant in def.Variants) CollectNode(variant);

                        graph.Motions.Add(def);
                        report.LocoCollectionMotionDefinitions++;

                        log?.Invoke(
                            $"[RDR-ANIM] loco-motion collection={FormatHash(seed.CollectionIdentifier)} selector={HashOrText(seed.SelectorText, seed.SelectorHash)} " +
                            $"index={motionIndex} key={HashOrText(def.Key, def.KeyHash)} " +
                            $"name={HashOrText(def.Item?.Name, def.Item?.NameHash ?? 0)} motion={HashOrText(def.Item?.Motion, def.Item?.MotionHash ?? 0)} " +
                            $"motionSet={HashOrText(def.Item?.MotionSet, def.Item?.MotionSetHash ?? 0)} clipSet={HashOrText(def.Item?.ClipSet, def.Item?.ClipSetHash ?? 0)} " +
                            $"moveNetwork={HashOrText(def.Item?.MoveNetwork, def.Item?.MoveNetworkHash ?? 0)} " +
                            $"baseName={HashOrText(def.Base?.Name, def.Base?.NameHash ?? 0)} baseClipSet={HashOrText(def.Base?.ClipSet, def.Base?.ClipSetHash ?? 0)} " +
                            $"baseMoveNetwork={HashOrText(def.Base?.MoveNetwork, def.Base?.MoveNetworkHash ?? 0)} variants={def.Variants.Count:N0} " +
                            $"movementClipSet={(new[] { def.Item, def.Base }.Concat(def.Variants).Any(x => x != null && report.MovementClipSetHash != 0 && x.ClipSetHash == report.MovementClipSetHash) ? "YES" : "NO")}");
                    }

                    graph.ReferencedClipSetHashes = clipHashes.OrderBy(x => x).ToList();
                    graph.ReferencedMotionSetHashes = motionSetHashes.OrderBy(x => x).ToList();

                    foreach (var clipHash in graph.ReferencedClipSetHashes)
                    {
                        report.LocoCollectionClipSetReferences++;
                        if (!clipIndex.TryGetValue(clipHash, out var links)) continue;
                        foreach (var source in links.Take(8))
                        {
                            var key = $"clip|{seed.CollectionIdentifier}|{clipHash}|{source.Path}|{source.EntryIndex}";
                            if (!resourceLinkKeys.Add(key)) continue;
                            var link = new Rdr2LocoResourceKeyLink
                            {
                                ResourceKind = "CLIP_SETS_FILE",
                                Hash = clipHash,
                                Path = source.Path,
                                EntryIndex = source.EntryIndex,
                                KeyText = source.KeyText,
                                SourceCollectionIdentifier = seed.CollectionIdentifier,
                            };
                            graph.ClipSetKeyLinks.Add(link);
                            report.LocoCollectionClipSetKeyLinks++;
                            log?.Invoke(
                                $"[RDR-ANIM] loco-clipset-key collection={FormatHash(seed.CollectionIdentifier)} clipSet={FormatHash(clipHash)} " +
                                $"entry={source.EntryIndex} key={source.KeyText ?? FormatHash(clipHash)} exact=YES");
                        }
                    }

                    foreach (var motionSetHash in graph.ReferencedMotionSetHashes)
                    {
                        report.LocoCollectionMotionSetReferences++;
                        if (!motionSetIndex.TryGetValue(motionSetHash, out var links)) continue;
                        foreach (var source in links.Take(8))
                        {
                            var key = $"motion-set|{seed.CollectionIdentifier}|{motionSetHash}|{source.Path}|{source.EntryIndex}";
                            if (!resourceLinkKeys.Add(key)) continue;
                            var link = new Rdr2LocoResourceKeyLink
                            {
                                ResourceKind = "MOTION_SETS_FILE",
                                Hash = motionSetHash,
                                Path = source.Path,
                                EntryIndex = source.EntryIndex,
                                KeyText = source.KeyText,
                                SourceCollectionIdentifier = seed.CollectionIdentifier,
                            };
                            graph.MotionSetKeyLinks.Add(link);
                            report.LocoCollectionMotionSetKeyLinks++;
                            log?.Invoke(
                                $"[RDR-ANIM] loco-motionset-key collection={FormatHash(seed.CollectionIdentifier)} motionSet={FormatHash(motionSetHash)} " +
                                $"entry={source.EntryIndex} key={source.KeyText ?? FormatHash(motionSetHash)} exact=YES");
                        }
                    }

                    report.LocoCollectionGraphEntries.Add(graph);
                    report.LocoCollectionExactMatches++;
                    log?.Invoke(
                        $"[RDR-ANIM] loco-collection-link taskEntry={seed.TaskLocoEntryIndex} deer={FormatHash(deerHash)} " +
                        $"selector={HashOrText(seed.SelectorText, seed.SelectorHash)} collection={FormatHash(seed.CollectionIdentifier)} " +
                        $"motionsEntry={matched.Index} key={matched.KeyText ?? FormatHash(seed.CollectionIdentifier)} exact=YES " +
                        $"motions={graph.Motions.Count:N0} movementClipSet={(graph.UsesMovementClipSet ? "YES" : "NO")} " +
                        $"clipRefs={graph.ReferencedClipSetHashes.Count:N0} clipKeyLinks={graph.ClipSetKeyLinks.Count:N0} " +
                        $"motionSetRefs={graph.ReferencedMotionSetHashes.Count:N0} motionSetKeyLinks={graph.MotionSetKeyLinks.Count:N0}");
                }
            }

            log?.Invoke(
                $"[RDR-ANIM] Authoritative loco collection result: taskEntries={report.LocoCollectionTaskEntries:N0}, " +
                $"seeds={report.LocoCollectionTaskSeedCount:N0}, motionsIndex={report.LocoCollectionMotionsIndexKeys:N0}, " +
                $"exactMatches={report.LocoCollectionExactMatches:N0}, motionDefs={report.LocoCollectionMotionDefinitions:N0}, " +
                $"movementUses={report.LocoCollectionMovementClipSetUses:N0}, clipRefs={report.LocoCollectionClipSetReferences:N0}, " +
                $"clipKeyLinks={report.LocoCollectionClipSetKeyLinks:N0}, motionSetRefs={report.LocoCollectionMotionSetReferences:N0}, " +
                $"motionSetKeyLinks={report.LocoCollectionMotionSetKeyLinks:N0}, errors={report.LocoCollectionErrors:N0}");
        }


        private static void ProbeAuthoritativeGaitClipSetChains(
            Rpf8FileManager manager,
            HashSet<ushort> skeletonTags,
            HashSet<string> seen,
            Rdr2AnimationDiscoveryReport report,
            Action<string> log)
        {
            if (manager == null || skeletonTags == null || seen == null || report == null) return;
            var dfm = manager.DataFileMgr;
            if (dfm == null) return;

            // v0.7.19 proved that the exact MotionSet DictionaryIds have no downstream
            // DataFile references and are not streamed YAD internal NameHash identities.
            // Stop assigning resource semantics to those IDs. Instead follow the concrete
            // per-motion ClipSet references already present in the exact normal deer
            // motions collection. Trot and canter are especially high signal because the
            // metadata names the gait and the ClipSet on the same motion record.
            const uint normalDeerCollection = 0xC780FE33;
            const uint normalSelector = 0x4F485502;

            var graph = report.LocoCollectionGraphEntries.FirstOrDefault(x =>
                x != null && x.ExactCollectionMatch &&
                x.CollectionIdentifier == normalDeerCollection &&
                x.SelectorHash == normalSelector);
            if (graph == null || graph.Motions == null || graph.ClipSetKeyLinks == null) return;

            var refs = new List<(int MotionIndex, string SourceKind, Rdr2LocoMotionNode Node)>();
            void AddRef(int motionIndex, string sourceKind, Rdr2LocoMotionNode node)
            {
                if (node == null || node.ClipSetHash == 0) return;
                refs.Add((motionIndex, sourceKind, node));
            }

            foreach (var motion in graph.Motions)
            {
                if (motion == null) continue;
                AddRef(motion.MotionIndex, "item", motion.Item);
                AddRef(motion.MotionIndex, "base", motion.Base);
                foreach (var variant in motion.Variants ?? new List<Rdr2LocoMotionNode>())
                    AddRef(motion.MotionIndex, "variant", variant);
            }

            report.AuthoritativeGaitClipSetReferences = refs.Count;
            var groups = refs
                .GroupBy(x => x.Node.ClipSetHash)
                .OrderBy(g => g.Key)
                .ToList();
            report.AuthoritativeGaitClipSetUniqueHashes = groups.Count;

            log?.Invoke(
                $"[RDR-ANIM] Authoritative gait clip-set probe: collection={FormatHash(graph.CollectionIdentifier)}, " +
                $"selector={graph.SelectorText ?? FormatHash(graph.SelectorHash)}, refs={refs.Count:N0}, uniqueClipSets={groups.Count:N0}");

            var loadedYcds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            Rpf8FileEntry ResolveExactYcd(string dictionaryName, out uint dictHash, out string kind)
            {
                dictHash = 0;
                kind = "none";
                if (string.IsNullOrWhiteSpace(dictionaryName)) return null;
                var trimmed = dictionaryName.Trim();
                if (!TryParseCollisionHash(trimmed, out dictHash))
                    dictHash = new JenkHash(trimmed.ToLowerInvariant()).Hash;
                if (dictHash == 0) return null;

                Rpf8FileEntry stream = null;
                try { stream = dfm.TryGetStreamEntry(new JenkHash(dictHash), Rpf8FileExt.ycd); }
                catch { }
                if (stream != null)
                {
                    kind = "exact-stream-hash";
                    return stream;
                }

                var localHash = dictHash;
                var byHash = manager.EntryDict.Values
                    .OfType<Rpf8FileEntry>()
                    .FirstOrDefault(x => x.FileExtId == Rpf8FileExt.ycd && x.FileHash.Hash == localHash);
                if (byHash != null)
                {
                    kind = "exact-file-hash";
                    return byHash;
                }

                if (!TryParseCollisionHash(trimmed, out _))
                {
                    var byName = manager.EntryDict.Values
                        .OfType<Rpf8FileEntry>()
                        .FirstOrDefault(x =>
                            x.FileExtId == Rpf8FileExt.ycd &&
                            string.Equals(Path.GetFileNameWithoutExtension(x.Name), trimmed, StringComparison.OrdinalIgnoreCase));
                    if (byName != null)
                    {
                        kind = "exact-name";
                        return byName;
                    }
                }
                return null;
            }

            (int Index, string KeyText, object Entry) ResolveExactClipSetEntry(string path, uint hash)
            {
                if (string.IsNullOrWhiteSpace(path) || hash == 0) return (-1, null, null);
                object clipBag = null;
                try { clipBag = manager.GetFileDataBag(path); }
                catch { }
                if (clipBag == null) return (-1, null, null);

                foreach (var indexed in EnumerateDataBagIndexedEntries(clipBag, 40000))
                {
                    if (!TryGetDataBagEntryKeyHash(indexed.Entry, out var keyHash, out var keyText)) continue;
                    if (keyHash != hash) continue;
                    return (indexed.Index, keyText, indexed.Entry);
                }
                return (-1, null, null);
            }

            foreach (var group in groups)
            {
                var clipHash = group.Key;
                var keyLink = graph.ClipSetKeyLinks.FirstOrDefault(x =>
                    x != null &&
                    string.Equals(x.ResourceKind, "CLIP_SETS_FILE", StringComparison.OrdinalIgnoreCase) &&
                    x.Hash == clipHash &&
                    !string.IsNullOrWhiteSpace(x.Path) &&
                    x.EntryIndex >= 0);

                var sourceLabels = group
                    .Select(x =>
                    {
                        var motion = !string.IsNullOrWhiteSpace(x.Node.Motion) ? x.Node.Motion : x.Node.Name;
                        if (string.IsNullOrWhiteSpace(motion)) motion = FormatHash(x.Node.MotionHash != 0 ? x.Node.MotionHash : x.Node.NameHash);
                        return $"motion[{x.MotionIndex}]/{x.SourceKind}:{motion}";
                    })
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var clipName = group.Select(x => x.Node.ClipSet).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));
                var gaitNames = group
                    .SelectMany(x => new[] { x.Node.Motion, x.Node.Name })
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Where(x => x.Equals("walk", StringComparison.OrdinalIgnoreCase) ||
                                x.Equals("walk_stop", StringComparison.OrdinalIgnoreCase) ||
                                x.Equals("trot", StringComparison.OrdinalIgnoreCase) ||
                                x.Equals("canter", StringComparison.OrdinalIgnoreCase) ||
                                x.Equals("gallop", StringComparison.OrdinalIgnoreCase) ||
                                x.Equals("idle", StringComparison.OrdinalIgnoreCase) ||
                                x.Equals("idle_base", StringComparison.OrdinalIgnoreCase))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                if (keyLink == null)
                {
                    report.AuthoritativeGaitClipSetErrors++;
                    report.AuthoritativeGaitClipSetLinks.Add(new Rdr2AuthoritativeGaitClipSetLink
                    {
                        SourceCollectionIdentifier = graph.CollectionIdentifier,
                        SelectorHash = graph.SelectorHash,
                        SelectorText = graph.SelectorText,
                        ClipSetHash = clipHash,
                        ClipSetName = clipName,
                        SourceMotions = sourceLabels,
                        GaitLabels = gaitNames,
                        ExactClipSetEntry = false,
                        Evidence = "normal deer motion -> ClipSet hash; exact CLIP_SETS key missing",
                    });
                    log?.Invoke(
                        $"[RDR-ANIM] authoritative-gait-clipset clip={FormatHash(clipHash)} entry=- exact=NO " +
                        $"gaits={(gaitNames.Count == 0 ? "-" : string.Join(",", gaitNames))}");
                    continue;
                }

                object bag = null;
                object exactEntry = null;
                try { bag = manager.GetFileDataBag(keyLink.Path); }
                catch (Exception ex)
                {
                    report.AuthoritativeGaitClipSetErrors++;
                    if (report.AuthoritativeGaitClipSetErrors <= 20)
                        log?.Invoke($"[RDR-ANIM] authoritative-gait-clipset-error stage=bag path={keyLink.Path} error={ex.GetType().Name}: {ex.Message}");
                }

                if (bag != null)
                {
                    foreach (var indexed in EnumerateDataBagIndexedEntries(bag, Math.Max(keyLink.EntryIndex + 1, 40000)))
                    {
                        if (indexed.Index != keyLink.EntryIndex) continue;
                        if (!TryGetDataBagEntryKeyHash(indexed.Entry, out var exactHash, out _) || exactHash != clipHash) break;
                        exactEntry = indexed.Entry;
                        break;
                    }
                }

                if (exactEntry == null)
                {
                    report.AuthoritativeGaitClipSetErrors++;
                    log?.Invoke(
                        $"[RDR-ANIM] authoritative-gait-clipset-error stage=exact-entry clip={FormatHash(clipHash)} " +
                        $"expectedEntry={keyLink.EntryIndex} path={keyLink.Path}");
                    continue;
                }

                report.AuthoritativeGaitClipSetExactEntries++;
                var semantic = FlattenDataBagSemanticScalars(exactEntry, 18, 120000, 12000);
                var dictNames = new List<string>();
                uint fallbackHash = 0;
                string fallbackName = null;

                foreach (var scalar in semantic)
                {
                    if (string.IsNullOrWhiteSpace(scalar)) continue;
                    var dictMatch = Regex.Match(
                        scalar,
                        @"^entry\.Item\.(?:DictionaryIds\[\d+\]|Groups\[\d+\]\.DictId)=(?<value>.+)$",
                        RegexOptions.IgnoreCase);
                    if (dictMatch.Success)
                    {
                        var value = dictMatch.Groups["value"].Value?.Trim();
                        if (!string.IsNullOrWhiteSpace(value) &&
                            !dictNames.Any(x => string.Equals(x, value, StringComparison.OrdinalIgnoreCase)))
                            dictNames.Add(value);
                        continue;
                    }

                    if (scalar.StartsWith("entry.Item.FallbackId=", StringComparison.OrdinalIgnoreCase))
                        fallbackName = scalar.Substring("entry.Item.FallbackId=".Length).Trim();
                    else if (scalar.StartsWith("entry.Item.FallbackId.Hash=", StringComparison.OrdinalIgnoreCase))
                    {
                        var raw = scalar.Substring("entry.Item.FallbackId.Hash=".Length).Trim();
                        uint.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out fallbackHash);
                    }
                }

                log?.Invoke(
                    $"[RDR-ANIM] authoritative-gait-clipset clip={FormatHash(clipHash)} " +
                    $"entry={keyLink.EntryIndex} key={keyLink.KeyText ?? clipName ?? FormatHash(clipHash)} exact=YES " +
                    $"gaits={(gaitNames.Count == 0 ? "-" : string.Join(",", gaitNames))} " +
                    $"dicts={dictNames.Count:N0} fallback={(fallbackHash != 0 ? FormatHash(fallbackHash) : (fallbackName ?? "-"))} scalars={semantic.Count:N0}");

                if (dictNames.Count == 0)
                {
                    report.AuthoritativeGaitClipSetLinks.Add(new Rdr2AuthoritativeGaitClipSetLink
                    {
                        SourceCollectionIdentifier = graph.CollectionIdentifier,
                        SelectorHash = graph.SelectorHash,
                        SelectorText = graph.SelectorText,
                        ClipSetHash = clipHash,
                        ClipSetName = clipName,
                        ClipSetPath = keyLink.Path,
                        ClipSetEntryIndex = keyLink.EntryIndex,
                        ClipSetKeyText = keyLink.KeyText,
                        ExactClipSetEntry = true,
                        FallbackName = fallbackName,
                        FallbackHash = fallbackHash,
                        SourceMotions = sourceLabels,
                        GaitLabels = gaitNames,
                        Evidence = "normal deer motion -> exact CLIP_SETS key; no DictionaryId in expanded entry",
                        ClipSetSemanticScalars = semantic.Take(1200).ToList(),
                    });
                    continue;
                }

                var primaryResolvedAny = false;
                foreach (var dictName in dictNames)
                {
                    report.AuthoritativeGaitClipSetDictionaryReferences++;
                    var ycd = ResolveExactYcd(dictName, out var dictHash, out var resolution);
                    var link = new Rdr2AuthoritativeGaitClipSetLink
                    {
                        SourceCollectionIdentifier = graph.CollectionIdentifier,
                        SelectorHash = graph.SelectorHash,
                        SelectorText = graph.SelectorText,
                        ClipSetHash = clipHash,
                        ClipSetName = clipName,
                        ClipSetPath = keyLink.Path,
                        ClipSetEntryIndex = keyLink.EntryIndex,
                        ClipSetKeyText = keyLink.KeyText,
                        ExactClipSetEntry = true,
                        DictionaryName = dictName,
                        DictionaryHash = dictHash,
                        FallbackName = fallbackName,
                        FallbackHash = fallbackHash,
                        YcdPath = ycd?.Path,
                        YcdName = ycd == null ? null : Path.GetFileNameWithoutExtension(ycd.Name),
                        YcdFileHash = ycd?.FileHash.Hash ?? 0,
                        YcdResolutionKind = resolution,
                        ExactYcd = ycd != null,
                        SourceMotions = sourceLabels,
                        GaitLabels = gaitNames,
                        Evidence = "normal deer motion -> exact CLIP_SETS key -> DictionaryId -> exact YCD",
                        ClipSetSemanticScalars = semantic.Take(1200).ToList(),
                    };
                    report.AuthoritativeGaitClipSetLinks.Add(link);
                    if (ycd != null)
                    {
                        report.AuthoritativeGaitClipSetExactYcdLinks++;
                        primaryResolvedAny = true;
                    }

                    log?.Invoke(
                        $"[RDR-ANIM] authoritative-gait-clipset-link clip={FormatHash(clipHash)} " +
                        $"gaits={(gaitNames.Count == 0 ? "-" : string.Join(",", gaitNames))} " +
                        $"dict={dictName} dictHash={FormatHash(dictHash)} ycd={ycd?.Path ?? "-"} exactYcd={(ycd != null ? "YES" : "NO")}");

                    if (ycd == null || string.IsNullOrWhiteSpace(ycd.Path) || !loadedYcds.Add(ycd.Path)) continue;

                    try
                    {
                        var before = report.AnimationEntries.Count;
                        var ycdFile = manager.LoadFilePack<YcdFile>(ycd);
                        var clips = ycdFile?.Clips;
                        if (clips == null) continue;

                        report.AuthoritativeGaitYcdsLoaded++;
                        CaptureClips(clips, ycd.Path, report, log: null);

                        if (clips.AnimDicts.Items != null)
                        {
                            for (var i = 0; i < clips.AnimDicts.Items.Length; i++)
                            {
                                var dict = clips.AnimDicts.Items[i];
                                if (dict == null) continue;
                                report.AnimationDictionaries++;
                                AddDictionary(
                                    dict,
                                    $"authoritative-gait-ycd-embedded:{i}",
                                    ycd.Path,
                                    skeletonTags,
                                    report,
                                    seen,
                                    log: null);
                            }
                        }

                        if (clips.AnimDictImports.Items != null)
                        {
                            foreach (var import in clips.AnimDictImports.Items)
                            {
                                Rpf8FileEntry yadEntry = null;
                                try { yadEntry = dfm.TryGetStreamEntry(import.Hash, Rpf8FileExt.yad); }
                                catch { }
                                if (yadEntry == null) continue;
                                var yad = manager.LoadFilePack<YadFile>(yadEntry);
                                var dict = yad?.Anims;
                                if (dict == null) continue;
                                report.AnimationDictionaries++;
                                AddDictionary(
                                    dict,
                                    "authoritative-gait-ycd-import",
                                    ycd.Path + " -> " + yadEntry.Path,
                                    skeletonTags,
                                    report,
                                    seen,
                                    log: null);
                            }
                        }

                        var added = Math.Max(0, report.AnimationEntries.Count - before);
                        report.AuthoritativeGaitAnimationsAdded += added;
                        log?.Invoke(
                            $"[RDR-ANIM] authoritative-gait-ycd path={ycd.Path} dict={clips.Name ?? "(unknown)"} " +
                            $"clips={(clips.Clips?.Length ?? 0):N0} animMap={(int)clips.AnimMapCount:N0} added={added:N0}");
                    }
                    catch (Exception ex)
                    {
                        report.AuthoritativeGaitClipSetErrors++;
                        if (report.AuthoritativeGaitClipSetErrors <= 20)
                            log?.Invoke(
                                $"[RDR-ANIM] authoritative-gait-clipset-error stage=hydrate ycd={ycd.Path} " +
                                $"error={ex.GetType().Name}: {ex.Message}");
                    }
                }

                // v0.7.20 proved that the named trot_slow/canter_slow dictionaries are
                // authoritative fwClipSet DictionaryIds but do not resolve directly to
                // physical YCDs. Their fwClipSet entries also provide FallbackId. Follow
                // that explicit metadata edge recursively rather than guessing another
                // hash namespace. Fallback YCDs are useful runtime evidence only and do
                // not upgrade the primary gait source or open the production bake gate.
                if (!primaryResolvedAny && fallbackHash != 0)
                {
                    var visitedFallbacks = new HashSet<uint> { clipHash };
                    var currentFallback = fallbackHash;

                    for (var depth = 1; depth <= 4 && currentFallback != 0; depth++)
                    {
                        if (!visitedFallbacks.Add(currentFallback))
                        {
                            log?.Invoke(
                                $"[RDR-ANIM] authoritative-gait-fallback-cycle rootClip={FormatHash(clipHash)} " +
                                $"fallback={FormatHash(currentFallback)} depth={depth}");
                            break;
                        }

                        var resolvedFallback = ResolveExactClipSetEntry(keyLink.Path, currentFallback);
                        if (resolvedFallback.Entry == null)
                        {
                            report.AuthoritativeGaitFallbackErrors++;
                            log?.Invoke(
                                $"[RDR-ANIM] authoritative-gait-fallback rootClip={FormatHash(clipHash)} " +
                                $"gaits={(gaitNames.Count == 0 ? "-" : string.Join(",", gaitNames))} " +
                                $"depth={depth} clip={FormatHash(currentFallback)} entry=- exact=NO");
                            break;
                        }

                        report.AuthoritativeGaitFallbackExactEntries++;
                        var fallbackSemantic = FlattenDataBagSemanticScalars(resolvedFallback.Entry, 18, 120000, 12000);
                        var fallbackDicts = new List<string>();
                        uint nextFallbackHash = 0;
                        string nextFallbackName = null;

                        foreach (var scalar in fallbackSemantic)
                        {
                            if (string.IsNullOrWhiteSpace(scalar)) continue;
                            var fallbackDictMatch = Regex.Match(
                                scalar,
                                @"^entry\.Item\.(?:DictionaryIds\[\d+\]|Groups\[\d+\]\.DictId)=(?<value>.+)$",
                                RegexOptions.IgnoreCase);
                            if (fallbackDictMatch.Success)
                            {
                                var value = fallbackDictMatch.Groups["value"].Value?.Trim();
                                if (!string.IsNullOrWhiteSpace(value) &&
                                    !fallbackDicts.Any(x => string.Equals(x, value, StringComparison.OrdinalIgnoreCase)))
                                    fallbackDicts.Add(value);
                                continue;
                            }

                            if (scalar.StartsWith("entry.Item.FallbackId=", StringComparison.OrdinalIgnoreCase))
                                nextFallbackName = scalar.Substring("entry.Item.FallbackId=".Length).Trim();
                            else if (scalar.StartsWith("entry.Item.FallbackId.Hash=", StringComparison.OrdinalIgnoreCase))
                            {
                                var raw = scalar.Substring("entry.Item.FallbackId.Hash=".Length).Trim();
                                uint.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out nextFallbackHash);
                            }
                        }

                        log?.Invoke(
                            $"[RDR-ANIM] authoritative-gait-fallback rootClip={FormatHash(clipHash)} " +
                            $"gaits={(gaitNames.Count == 0 ? "-" : string.Join(",", gaitNames))} depth={depth} " +
                            $"clip={FormatHash(currentFallback)} entry={resolvedFallback.Index} " +
                            $"key={resolvedFallback.KeyText ?? FormatHash(currentFallback)} exact=YES " +
                            $"dicts={fallbackDicts.Count:N0} next={(nextFallbackHash != 0 ? FormatHash(nextFallbackHash) : (nextFallbackName ?? "-"))} " +
                            $"scalars={fallbackSemantic.Count:N0}");

                        var fallbackResolvedYcd = false;
                        foreach (var fallbackDict in fallbackDicts)
                        {
                            report.AuthoritativeGaitFallbackDictionaryReferences++;
                            var fallbackYcd = ResolveExactYcd(fallbackDict, out var fallbackDictHash, out var fallbackResolution);

                            var fallbackLink = new Rdr2AuthoritativeGaitFallbackLink
                            {
                                SourceCollectionIdentifier = graph.CollectionIdentifier,
                                SelectorHash = graph.SelectorHash,
                                SelectorText = graph.SelectorText,
                                RootClipSetHash = clipHash,
                                RootClipSetName = clipName,
                                RootGaitLabels = gaitNames.ToList(),
                                Depth = depth,
                                FallbackClipSetHash = currentFallback,
                                FallbackClipSetEntryIndex = resolvedFallback.Index,
                                FallbackClipSetKeyText = resolvedFallback.KeyText,
                                DictionaryName = fallbackDict,
                                DictionaryHash = fallbackDictHash,
                                NextFallbackName = nextFallbackName,
                                NextFallbackHash = nextFallbackHash,
                                YcdPath = fallbackYcd?.Path,
                                YcdName = fallbackYcd == null ? null : Path.GetFileNameWithoutExtension(fallbackYcd.Name),
                                YcdFileHash = fallbackYcd?.FileHash.Hash ?? 0,
                                YcdResolutionKind = fallbackResolution,
                                ExactYcd = fallbackYcd != null,
                                Evidence = "normal deer gait ClipSet -> fwClipSet FallbackId -> exact fallback CLIP_SETS key -> DictionaryId -> exact YCD",
                                SemanticScalars = fallbackSemantic.Take(1200).ToList(),
                            };
                            report.AuthoritativeGaitFallbackLinks.Add(fallbackLink);

                            if (fallbackYcd != null)
                            {
                                report.AuthoritativeGaitFallbackExactYcdLinks++;
                                fallbackResolvedYcd = true;
                            }

                            log?.Invoke(
                                $"[RDR-ANIM] authoritative-gait-fallback-link rootClip={FormatHash(clipHash)} " +
                                $"gaits={(gaitNames.Count == 0 ? "-" : string.Join(",", gaitNames))} depth={depth} " +
                                $"fallbackClip={FormatHash(currentFallback)} dict={fallbackDict} " +
                                $"dictHash={FormatHash(fallbackDictHash)} ycd={fallbackYcd?.Path ?? "-"} " +
                                $"exactYcd={(fallbackYcd != null ? "YES" : "NO")}");

                            if (fallbackYcd == null || string.IsNullOrWhiteSpace(fallbackYcd.Path) ||
                                !loadedYcds.Add(fallbackYcd.Path)) continue;

                            try
                            {
                                var before = report.AnimationEntries.Count;
                                var ycdFile = manager.LoadFilePack<YcdFile>(fallbackYcd);
                                var clips = ycdFile?.Clips;
                                if (clips == null) continue;

                                report.AuthoritativeGaitFallbackYcdsLoaded++;
                                CaptureClips(clips, fallbackYcd.Path, report, log: null);

                                if (clips.AnimDicts.Items != null)
                                {
                                    for (var i = 0; i < clips.AnimDicts.Items.Length; i++)
                                    {
                                        var dict = clips.AnimDicts.Items[i];
                                        if (dict == null) continue;
                                        report.AnimationDictionaries++;
                                        AddDictionary(
                                            dict,
                                            $"authoritative-gait-fallback-ycd-embedded:{i}",
                                            fallbackYcd.Path,
                                            skeletonTags,
                                            report,
                                            seen,
                                            log: null);
                                    }
                                }

                                if (clips.AnimDictImports.Items != null)
                                {
                                    foreach (var import in clips.AnimDictImports.Items)
                                    {
                                        Rpf8FileEntry yadEntry = null;
                                        try { yadEntry = dfm.TryGetStreamEntry(import.Hash, Rpf8FileExt.yad); }
                                        catch { }
                                        if (yadEntry == null) continue;
                                        var yad = manager.LoadFilePack<YadFile>(yadEntry);
                                        var dict = yad?.Anims;
                                        if (dict == null) continue;
                                        report.AnimationDictionaries++;
                                        AddDictionary(
                                            dict,
                                            "authoritative-gait-fallback-ycd-import",
                                            fallbackYcd.Path + " -> " + yadEntry.Path,
                                            skeletonTags,
                                            report,
                                            seen,
                                            log: null);
                                    }
                                }

                                var added = Math.Max(0, report.AnimationEntries.Count - before);
                                report.AuthoritativeGaitFallbackAnimationsAdded += added;
                                report.AuthoritativeGaitAnimationsAdded += added;
                                log?.Invoke(
                                    $"[RDR-ANIM] authoritative-gait-fallback-ycd rootClip={FormatHash(clipHash)} " +
                                    $"gaits={(gaitNames.Count == 0 ? "-" : string.Join(",", gaitNames))} depth={depth} " +
                                    $"path={fallbackYcd.Path} dict={clips.Name ?? "(unknown)"} " +
                                    $"clips={(clips.Clips?.Length ?? 0):N0} animMap={(int)clips.AnimMapCount:N0} added={added:N0}");
                            }
                            catch (Exception ex)
                            {
                                report.AuthoritativeGaitFallbackErrors++;
                                if (report.AuthoritativeGaitFallbackErrors <= 20)
                                    log?.Invoke(
                                        $"[RDR-ANIM] authoritative-gait-fallback-error stage=hydrate " +
                                        $"rootClip={FormatHash(clipHash)} ycd={fallbackYcd.Path} " +
                                        $"error={ex.GetType().Name}: {ex.Message}");
                            }
                        }

                        if (fallbackResolvedYcd) break;
                        currentFallback = nextFallbackHash;
                    }
                }
            }

            log?.Invoke(
                $"[RDR-ANIM] Authoritative gait clip-set result: refs={report.AuthoritativeGaitClipSetReferences:N0}, " +
                $"unique={report.AuthoritativeGaitClipSetUniqueHashes:N0}, exactEntries={report.AuthoritativeGaitClipSetExactEntries:N0}, " +
                $"dictionaries={report.AuthoritativeGaitClipSetDictionaryReferences:N0}, exactYcdLinks={report.AuthoritativeGaitClipSetExactYcdLinks:N0}, " +
                $"loadedYcds={report.AuthoritativeGaitYcdsLoaded:N0}, animationsAdded={report.AuthoritativeGaitAnimationsAdded:N0}, " +
                $"fallbackEntries={report.AuthoritativeGaitFallbackExactEntries:N0}, fallbackDicts={report.AuthoritativeGaitFallbackDictionaryReferences:N0}, " +
                $"fallbackYcdLinks={report.AuthoritativeGaitFallbackExactYcdLinks:N0}, fallbackLoaded={report.AuthoritativeGaitFallbackYcdsLoaded:N0}, " +
                $"fallbackAnimations={report.AuthoritativeGaitFallbackAnimationsAdded:N0}, " +
                $"errors={(report.AuthoritativeGaitClipSetErrors + report.AuthoritativeGaitFallbackErrors):N0}");
        }


        private static void ProbeAuthoritativeGaitDictionaryResources(
            Rpf8FileManager manager,
            HashSet<ushort> skeletonTags,
            HashSet<string> seen,
            Rdr2AnimationDiscoveryReport report,
            Action<string> log)
        {
            if (manager == null || skeletonTags == null || seen == null || report == null) return;
            var dfm = manager.DataFileMgr;
            if (dfm == null) return;

            // v0.7.21 proved that the explicit trot/canter FallbackIds resolve to exact
            // fallback fwClipSets, but the resulting logical dictionary names still do not
            // map to physical YCD filenames/hashes. Test the remaining precise resource
            // interpretations directly: internal YCD Clips identity and internal YAD Anims
            // identity. This probe is diagnostic/hydration only and never opens the bake gate.
            var targets = new Dictionary<uint, (string Name, HashSet<string> Sources, HashSet<uint> RootClips, HashSet<string> Gaits)>();

            void AddTarget(uint hash, string name, string source, uint rootClip, IEnumerable<string> gaits)
            {
                if (hash == 0) return;
                if (!targets.TryGetValue(hash, out var target))
                {
                    target = (
                        name,
                        new HashSet<string>(StringComparer.OrdinalIgnoreCase),
                        new HashSet<uint>(),
                        new HashSet<string>(StringComparer.OrdinalIgnoreCase));
                    targets[hash] = target;
                }
                if (string.IsNullOrWhiteSpace(target.Name) && !string.IsNullOrWhiteSpace(name))
                    target.Name = name;
                if (!string.IsNullOrWhiteSpace(source)) target.Sources.Add(source);
                if (rootClip != 0) target.RootClips.Add(rootClip);
                foreach (var gait in gaits ?? Array.Empty<string>())
                    if (!string.IsNullOrWhiteSpace(gait)) target.Gaits.Add(gait);
                targets[hash] = target;
            }

            foreach (var link in report.AuthoritativeGaitClipSetLinks ?? new List<Rdr2AuthoritativeGaitClipSetLink>())
            {
                if (link == null || link.DictionaryHash == 0 || link.ExactYcd) continue;
                if (link.GaitLabels == null || link.GaitLabels.Count == 0) continue;
                AddTarget(link.DictionaryHash, link.DictionaryName, "primary-fwclipset-dictionary", link.ClipSetHash, link.GaitLabels);
            }

            foreach (var link in report.AuthoritativeGaitFallbackLinks ?? new List<Rdr2AuthoritativeGaitFallbackLink>())
            {
                if (link == null || link.DictionaryHash == 0 || link.ExactYcd) continue;
                AddTarget(link.DictionaryHash, link.DictionaryName, "fallback-fwclipset-dictionary", link.RootClipSetHash, link.RootGaitLabels);
            }

            if (targets.Count == 0) return;
            report.AuthoritativeGaitDictionaryResourceTargets = targets.Count;

            uint GetYcdInternalHash(object clips, out string internalName, out string evidence)
            {
                internalName = null;
                evidence = null;
                if (clips == null) return 0;
                try { internalName = GetPublicMemberValue(clips, "Name") as string; } catch { }
                foreach (var memberName in new[] { "NameHash", "DictionaryHash", "Hash" })
                {
                    try
                    {
                        var value = GetPublicMemberValue(clips, memberName);
                        if (TryGetHashLikeUInt(value, out var explicitHash, out var explicitText) && explicitHash != 0)
                        {
                            if (string.IsNullOrWhiteSpace(internalName)) internalName = explicitText;
                            evidence = "clips." + memberName;
                            return explicitHash;
                        }
                    }
                    catch { }
                }
                if (string.IsNullOrWhiteSpace(internalName)) return 0;
                if (TryParseCollisionHash(internalName, out var collisionHash))
                {
                    evidence = "clips.Name-collision";
                    return collisionHash;
                }
                evidence = "jenk(clips.Name)";
                return new JenkHash(internalName.ToLowerInvariant()).Hash;
            }

            uint GetYadInternalHash(Rsc8AnimDictionary dict, out string internalName, out string evidence)
            {
                internalName = dict?.Name;
                evidence = null;
                if (dict == null) return 0;
                if (TryGetHashLikeUInt(dict.NameHash, out var explicitHash, out var explicitText) && explicitHash != 0)
                {
                    if (string.IsNullOrWhiteSpace(internalName)) internalName = explicitText;
                    evidence = "anims.NameHash";
                    return explicitHash;
                }
                if (string.IsNullOrWhiteSpace(internalName)) return 0;
                if (TryParseCollisionHash(internalName, out var collisionHash))
                {
                    evidence = "anims.Name-collision";
                    return collisionHash;
                }
                evidence = "jenk(anims.Name)";
                return new JenkHash(internalName.ToLowerInvariant()).Hash;
            }

            const int ycdBudget = 5000;
            const int yadBudget = 50000;
            var ycdEntries = manager.EntryDict.Values
                .OfType<Rpf8FileEntry>()
                .Where(x => x.FileExtId == Rpf8FileExt.ycd && !string.IsNullOrWhiteSpace(x.Path))
                .Where(x => (x.Path ?? string.Empty).Replace('/', '\\').IndexOf("clip_creatures_mammal", StringComparison.OrdinalIgnoreCase) >= 0)
                .GroupBy(x => x.Path, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .OrderBy(x => x.Path, StringComparer.OrdinalIgnoreCase)
                .ToList();
            var yadEntries = manager.EntryDict.Values
                .OfType<Rpf8FileEntry>()
                .Where(x => x.FileExtId == Rpf8FileExt.yad)
                .GroupBy(x => x.Path ?? (x.FileHash.Hash.ToString(CultureInfo.InvariantCulture) + ".yad"), StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .OrderBy(x => x.Path, StringComparer.OrdinalIgnoreCase)
                .ToList();

            report.AuthoritativeGaitDictionaryYcdEntriesTotal = ycdEntries.Count;
            report.AuthoritativeGaitDictionaryYadEntriesTotal = yadEntries.Count;
            report.AuthoritativeGaitDictionaryYcdScanTruncated = ycdEntries.Count > ycdBudget;
            report.AuthoritativeGaitDictionaryYadScanTruncated = yadEntries.Count > yadBudget;

            log?.Invoke(
                $"[RDR-ANIM] Authoritative gait dictionary resource probe: targets={targets.Count:N0}, " +
                $"familyYcd={ycdEntries.Count:N0}, yad={yadEntries.Count:N0}");
            foreach (var pair in targets.OrderBy(x => x.Key))
            {
                log?.Invoke(
                    $"[RDR-ANIM] authoritative-gait-dictionary-target hash={FormatHash(pair.Key)} " +
                    $"name={pair.Value.Name ?? "-"} sources={string.Join(",", pair.Value.Sources.OrderBy(x => x))} " +
                    $"gaits={(pair.Value.Gaits.Count == 0 ? "-" : string.Join(",", pair.Value.Gaits.OrderBy(x => x)))}");
            }

            foreach (var entry in ycdEntries.Take(ycdBudget))
            {
                report.AuthoritativeGaitDictionaryYcdFilesScanned++;
                try
                {
                    var ycd = manager.LoadFilePack<YcdFile>(entry);
                    var clips = ycd?.Clips;
                    if (clips == null) continue;
                    var internalHash = GetYcdInternalHash(clips, out var internalName, out var evidence);
                    if (internalHash == 0 || !targets.TryGetValue(internalHash, out var target)) continue;

                    report.AuthoritativeGaitDictionaryYcdMatches++;
                    var match = new Rdr2AuthoritativeGaitDictionaryResourceMatch
                    {
                        DictionaryName = target.Name,
                        DictionaryHash = internalHash,
                        SourceKinds = target.Sources.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(),
                        RootClipSetHashes = target.RootClips.OrderBy(x => x).ToList(),
                        GaitLabels = target.Gaits.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(),
                        ResourceKind = "YCD",
                        ResourcePath = entry.Path,
                        ResourceFileHash = entry.FileHash.Hash,
                        InternalDictionaryName = internalName,
                        InternalDictionaryHash = internalHash,
                        ClipCount = clips.Clips?.Length ?? 0,
                        AnimationCount = 0,
                        Evidence = "exact loaded YCD Clips internal identity == authoritative gait fwClipSet DictionaryId (" + (evidence ?? "internal-hash") + ")",
                    };
                    report.AuthoritativeGaitDictionaryResourceMatches.Add(match);
                    log?.Invoke(
                        $"[RDR-ANIM] authoritative-gait-dictionary-resource-match kind=YCD target={FormatHash(internalHash)} " +
                        $"internal={internalName ?? "-"} clips={match.ClipCount:N0} fileHash={FormatHash(entry.FileHash.Hash)} path={entry.Path}");
                }
                catch (Exception ex)
                {
                    report.AuthoritativeGaitDictionaryResourceErrors++;
                    if (report.AuthoritativeGaitDictionaryResourceErrors <= 20)
                        log?.Invoke($"[RDR-ANIM] authoritative-gait-dictionary-resource-error kind=YCD path={entry.Path} error={ex.GetType().Name}: {ex.Message}");
                }
            }

            foreach (var entry in yadEntries.Take(yadBudget))
            {
                report.AuthoritativeGaitDictionaryYadFilesScanned++;
                try
                {
                    var yad = manager.LoadFilePack<YadFile>(entry);
                    var dict = yad?.Anims;
                    if (dict == null) continue;
                    var internalHash = GetYadInternalHash(dict, out var internalName, out var evidence);
                    if (internalHash == 0 || !targets.TryGetValue(internalHash, out var target)) continue;

                    report.AuthoritativeGaitDictionaryYadMatches++;
                    var match = new Rdr2AuthoritativeGaitDictionaryResourceMatch
                    {
                        DictionaryName = target.Name,
                        DictionaryHash = internalHash,
                        SourceKinds = target.Sources.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(),
                        RootClipSetHashes = target.RootClips.OrderBy(x => x).ToList(),
                        GaitLabels = target.Gaits.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(),
                        ResourceKind = "YAD",
                        ResourcePath = entry.Path,
                        ResourceFileHash = entry.FileHash.Hash,
                        InternalDictionaryName = internalName,
                        InternalDictionaryHash = internalHash,
                        ClipCount = 0,
                        AnimationCount = dict.Animations?.Length ?? 0,
                        Evidence = "exact loaded YAD Anims internal identity == authoritative gait fwClipSet DictionaryId (" + (evidence ?? "internal-hash") + ")",
                    };
                    report.AuthoritativeGaitDictionaryResourceMatches.Add(match);
                    log?.Invoke(
                        $"[RDR-ANIM] authoritative-gait-dictionary-resource-match kind=YAD target={FormatHash(internalHash)} " +
                        $"internal={internalName ?? "-"} animations={match.AnimationCount:N0} fileHash={FormatHash(entry.FileHash.Hash)} path={entry.Path}");
                }
                catch (Exception ex)
                {
                    report.AuthoritativeGaitDictionaryResourceErrors++;
                    if (report.AuthoritativeGaitDictionaryResourceErrors <= 20)
                        log?.Invoke($"[RDR-ANIM] authoritative-gait-dictionary-resource-error kind=YAD path={entry.Path} error={ex.GetType().Name}: {ex.Message}");
                }
            }

            var complete = !report.AuthoritativeGaitDictionaryYcdScanTruncated && !report.AuthoritativeGaitDictionaryYadScanTruncated;
            var loadedResources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var pair in targets.OrderBy(x => x.Key))
            {
                var matches = report.AuthoritativeGaitDictionaryResourceMatches
                    .Where(x => x.DictionaryHash == pair.Key)
                    .ToList();
                var unique = complete && matches.Count == 1;
                log?.Invoke(
                    $"[RDR-ANIM] authoritative-gait-dictionary-target-result hash={FormatHash(pair.Key)} " +
                    $"matches={matches.Count:N0} authoritative={(unique ? "YES" : "NO")}");
                if (!unique) continue;

                report.AuthoritativeGaitDictionaryUniqueTargets++;
                var match = matches[0];
                if (string.IsNullOrWhiteSpace(match.ResourcePath) || !loadedResources.Add(match.ResourcePath)) continue;

                if (string.Equals(match.ResourceKind, "YAD", StringComparison.OrdinalIgnoreCase))
                {
                    var entry = yadEntries.FirstOrDefault(x => string.Equals(x.Path, match.ResourcePath, StringComparison.OrdinalIgnoreCase));
                    if (entry == null) continue;
                    try
                    {
                        var yad = manager.LoadFilePack<YadFile>(entry);
                        var dict = yad?.Anims;
                        if (dict == null) continue;
                        var before = report.AnimationEntries.Count;
                        report.AnimationDictionaries++;
                        AddDictionary(dict, "authoritative-gait-dictionary-yad-internal", entry.Path, skeletonTags, report, seen, log: null);
                        var added = Math.Max(0, report.AnimationEntries.Count - before);
                        report.AuthoritativeGaitDictionaryResourcesLoaded++;
                        report.AuthoritativeGaitDictionaryAnimationsAdded += added;
                        log?.Invoke(
                            $"[RDR-ANIM] authoritative-gait-dictionary-resource kind=YAD hash={FormatHash(pair.Key)} " +
                            $"path={entry.Path} dict={dict.Name ?? "(unknown)"} animations={(dict.Animations?.Length ?? 0):N0} added={added:N0}");
                        foreach (var anim in (dict.Animations ?? Array.Empty<Rsc8Anim>()).Where(x => x != null).Take(24))
                        {
                            log?.Invoke(
                                $"[RDR-ANIM] authoritative-gait-dictionary-animation target={FormatHash(pair.Key)} " +
                                $"name={anim.Name ?? "(unknown)"} frames={anim.FrameCount:N0} duration={anim.Duration:0.000}s " +
                                $"tracks={anim.BoneIds.Items?.Length ?? 0:N0}");
                        }
                    }
                    catch (Exception ex)
                    {
                        report.AuthoritativeGaitDictionaryResourceErrors++;
                        log?.Invoke($"[RDR-ANIM] authoritative-gait-dictionary-resource-error stage=hydrate-yad path={match.ResourcePath} error={ex.GetType().Name}: {ex.Message}");
                    }
                }
                else if (string.Equals(match.ResourceKind, "YCD", StringComparison.OrdinalIgnoreCase))
                {
                    var entry = ycdEntries.FirstOrDefault(x => string.Equals(x.Path, match.ResourcePath, StringComparison.OrdinalIgnoreCase));
                    if (entry == null) continue;
                    try
                    {
                        var ycd = manager.LoadFilePack<YcdFile>(entry);
                        var clips = ycd?.Clips;
                        if (clips == null) continue;
                        var before = report.AnimationEntries.Count;
                        CaptureClips(clips, entry.Path, report, log: null);
                        if (clips.AnimDicts.Items != null)
                        {
                            for (var i = 0; i < clips.AnimDicts.Items.Length; i++)
                            {
                                var dict = clips.AnimDicts.Items[i];
                                if (dict == null) continue;
                                report.AnimationDictionaries++;
                                AddDictionary(dict, $"authoritative-gait-dictionary-ycd-embedded:{i}", entry.Path, skeletonTags, report, seen, log: null);
                            }
                        }
                        if (clips.AnimDictImports.Items != null)
                        {
                            foreach (var import in clips.AnimDictImports.Items)
                            {
                                Rpf8FileEntry yadEntry = null;
                                try { yadEntry = dfm.TryGetStreamEntry(import.Hash, Rpf8FileExt.yad); } catch { }
                                if (yadEntry == null) continue;
                                var yad = manager.LoadFilePack<YadFile>(yadEntry);
                                var dict = yad?.Anims;
                                if (dict == null) continue;
                                report.AnimationDictionaries++;
                                AddDictionary(dict, "authoritative-gait-dictionary-ycd-import", entry.Path + " -> " + yadEntry.Path, skeletonTags, report, seen, log: null);
                            }
                        }
                        var added = Math.Max(0, report.AnimationEntries.Count - before);
                        report.AuthoritativeGaitDictionaryResourcesLoaded++;
                        report.AuthoritativeGaitDictionaryAnimationsAdded += added;
                        log?.Invoke(
                            $"[RDR-ANIM] authoritative-gait-dictionary-resource kind=YCD hash={FormatHash(pair.Key)} " +
                            $"path={entry.Path} dict={clips.Name ?? "(unknown)"} clips={(clips.Clips?.Length ?? 0):N0} added={added:N0}");
                    }
                    catch (Exception ex)
                    {
                        report.AuthoritativeGaitDictionaryResourceErrors++;
                        log?.Invoke($"[RDR-ANIM] authoritative-gait-dictionary-resource-error stage=hydrate-ycd path={match.ResourcePath} error={ex.GetType().Name}: {ex.Message}");
                    }
                }
            }

            log?.Invoke(
                $"[RDR-ANIM] Authoritative gait dictionary resource result: targets={report.AuthoritativeGaitDictionaryResourceTargets:N0}, " +
                $"ycdScan={report.AuthoritativeGaitDictionaryYcdFilesScanned:N0}/{report.AuthoritativeGaitDictionaryYcdEntriesTotal:N0}, " +
                $"ycdMatches={report.AuthoritativeGaitDictionaryYcdMatches:N0}, " +
                $"yadScan={report.AuthoritativeGaitDictionaryYadFilesScanned:N0}/{report.AuthoritativeGaitDictionaryYadEntriesTotal:N0}, " +
                $"yadMatches={report.AuthoritativeGaitDictionaryYadMatches:N0}, uniqueTargets={report.AuthoritativeGaitDictionaryUniqueTargets:N0}, " +
                $"loaded={report.AuthoritativeGaitDictionaryResourcesLoaded:N0}, animationsAdded={report.AuthoritativeGaitDictionaryAnimationsAdded:N0}, " +
                $"truncated={(complete ? "NO" : "YES")}, errors={report.AuthoritativeGaitDictionaryResourceErrors:N0}");
        }




        private static void ProbeAuthoritativeGaitClipEntries(
            Rpf8FileManager manager,
            HashSet<ushort> skeletonTags,
            HashSet<string> seen,
            Rdr2AnimationDiscoveryReport report,
            Action<string> log)
        {
            if (manager == null || skeletonTags == null || seen == null || report == null) return;
            var dfm = manager.DataFileMgr;
            if (dfm == null) return;

            // v0.7.22 completed both resource-level identity scans for the exact gait
            // DictionaryIds (top-level YCD Clips identity and YAD Anims identity) with
            // zero matches. The resolved idle-variation YCDs show the missing semantic
            // level: individual RSC8 clip entries carry DictHash equal to the fwClipSet
            // DictionaryId, while clip.NameHash carries the logical motion/clip name.
            // Probe that exact pair for the authoritative normal-deer gait dictionaries.
            const uint normalDeerCollection = 0xC780FE33;
            const uint normalSelector = 0x4F485502;

            var graph = report.LocoCollectionGraphEntries.FirstOrDefault(x =>
                x != null && x.ExactCollectionMatch &&
                x.CollectionIdentifier == normalDeerCollection &&
                x.SelectorHash == normalSelector);
            if (graph == null || graph.Motions == null) return;

            var targets = new Dictionary<uint, (string Name, HashSet<string> Sources, HashSet<uint> RootClips, HashSet<string> Gaits)>();

            void AddTarget(uint hash, string name, string source, uint rootClip, IEnumerable<string> gaits)
            {
                if (hash == 0) return;
                if (!targets.TryGetValue(hash, out var target))
                {
                    target = (
                        name,
                        new HashSet<string>(StringComparer.OrdinalIgnoreCase),
                        new HashSet<uint>(),
                        new HashSet<string>(StringComparer.OrdinalIgnoreCase));
                }
                if (string.IsNullOrWhiteSpace(target.Name) && !string.IsNullOrWhiteSpace(name)) target.Name = name;
                if (!string.IsNullOrWhiteSpace(source)) target.Sources.Add(source);
                if (rootClip != 0) target.RootClips.Add(rootClip);
                foreach (var gait in gaits ?? Array.Empty<string>())
                    if (!string.IsNullOrWhiteSpace(gait)) target.Gaits.Add(gait);
                targets[hash] = target;
            }

            foreach (var link in report.AuthoritativeGaitClipSetLinks ?? new List<Rdr2AuthoritativeGaitClipSetLink>())
            {
                if (link == null || link.DictionaryHash == 0 || link.ExactYcd) continue;
                if (link.GaitLabels == null || link.GaitLabels.Count == 0) continue;
                AddTarget(link.DictionaryHash, link.DictionaryName, "primary-fwclipset-dictionary", link.ClipSetHash, link.GaitLabels);
            }

            foreach (var link in report.AuthoritativeGaitFallbackLinks ?? new List<Rdr2AuthoritativeGaitFallbackLink>())
            {
                if (link == null || link.DictionaryHash == 0 || link.ExactYcd) continue;
                AddTarget(link.DictionaryHash, link.DictionaryName, "fallback-fwclipset-dictionary", link.RootClipSetHash, link.RootGaitLabels);
            }

            if (targets.Count == 0) return;
            report.AuthoritativeGaitClipEntryTargets = targets.Count;

            string NormalizeClipToken(string value)
            {
                if (string.IsNullOrWhiteSpace(value)) return null;
                var text = value.Trim().Replace('\\', '/').ToLowerInvariant();
                if (text.StartsWith("pack:/", StringComparison.Ordinal)) text = text.Substring("pack:/".Length);
                if (text.EndsWith(".clip", StringComparison.Ordinal)) text = text.Substring(0, text.Length - ".clip".Length);
                var slash = text.LastIndexOf('/');
                if (slash >= 0 && slash + 1 < text.Length) text = text.Substring(slash + 1);
                return text;
            }

            var expectedByGait = new Dictionary<string, HashSet<uint>>(StringComparer.OrdinalIgnoreCase);
            void AddExpected(string label, uint hash)
            {
                var normalized = NormalizeClipToken(label);
                if (string.IsNullOrWhiteSpace(normalized)) return;
                if (hash == 0) hash = new JenkHash(normalized).Hash;
                if (hash == 0) return;
                if (!expectedByGait.TryGetValue(normalized, out var set))
                {
                    set = new HashSet<uint>();
                    expectedByGait[normalized] = set;
                }
                set.Add(hash);
            }

            void AddNode(Rdr2LocoMotionNode node)
            {
                if (node == null) return;
                AddExpected(node.Motion, node.MotionHash);
                AddExpected(node.Name, node.NameHash);
            }

            foreach (var motion in graph.Motions)
            {
                if (motion == null) continue;
                AddNode(motion.Item);
                AddNode(motion.Base);
                foreach (var variant in motion.Variants ?? new List<Rdr2LocoMotionNode>()) AddNode(variant);
            }

            // Runtime idle ClipSets use an idle dictionary with a clip named "idle" even
            // when the motion-collection source label is "idle_base".
            AddExpected("idle", new JenkHash("idle").Hash);

            HashSet<uint> GetExpectedHashes(IEnumerable<string> gaits)
            {
                var result = new HashSet<uint>();
                foreach (var gait in gaits ?? Array.Empty<string>())
                {
                    var normalized = NormalizeClipToken(gait);
                    if (string.IsNullOrWhiteSpace(normalized)) continue;
                    if (expectedByGait.TryGetValue(normalized, out var set)) result.UnionWith(set);
                    if (string.Equals(normalized, "idle_base", StringComparison.OrdinalIgnoreCase) &&
                        expectedByGait.TryGetValue("idle", out var idleSet)) result.UnionWith(idleSet);
                }
                return result;
            }

            const int ycdBudget = 5000;
            var ycdEntries = manager.EntryDict.Values
                .OfType<Rpf8FileEntry>()
                .Where(x => x.FileExtId == Rpf8FileExt.ycd && !string.IsNullOrWhiteSpace(x.Path))
                .Where(x => (x.Path ?? string.Empty).Replace('/', '\\').IndexOf("clip_creatures_mammal", StringComparison.OrdinalIgnoreCase) >= 0)
                .GroupBy(x => x.Path, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .OrderBy(x => x.Path, StringComparer.OrdinalIgnoreCase)
                .ToList();

            report.AuthoritativeGaitClipEntryYcdEntriesTotal = ycdEntries.Count;
            report.AuthoritativeGaitClipEntryScanTruncated = ycdEntries.Count > ycdBudget;

            log?.Invoke(
                $"[RDR-ANIM] Authoritative gait clip-entry probe: targets={targets.Count:N0}, familyYcd={ycdEntries.Count:N0}");

            foreach (var pair in targets.OrderBy(x => x.Key))
            {
                var expected = GetExpectedHashes(pair.Value.Gaits);
                log?.Invoke(
                    $"[RDR-ANIM] authoritative-gait-clip-entry-target dictHash={FormatHash(pair.Key)} " +
                    $"dict={pair.Value.Name ?? "-"} gaits={(pair.Value.Gaits.Count == 0 ? "-" : string.Join(",", pair.Value.Gaits.OrderBy(x => x)))} " +
                    $"expectedClipHashes={(expected.Count == 0 ? "-" : string.Join(",", expected.OrderBy(x => x).Select(FormatHash)))}");
            }

            var matchedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var entry in ycdEntries.Take(ycdBudget))
            {
                report.AuthoritativeGaitClipEntryYcdFilesScanned++;
                try
                {
                    var ycd = manager.LoadFilePack<YcdFile>(entry);
                    var clips = ycd?.Clips;
                    if (clips?.Clips == null) continue;

                    foreach (var clip in clips.Clips)
                    {
                        if (clip == null) continue;
                        report.AuthoritativeGaitClipEntriesScanned++;

                        if (!TryGetHashLikeUInt(clip.DictHash, out var dictHash, out var dictText) || dictHash == 0) continue;
                        if (!targets.TryGetValue(dictHash, out var target)) continue;

                        report.AuthoritativeGaitClipEntryDictionaryMatches++;

                        TryGetHashLikeUInt(clip.NameHash, out var clipNameHash, out var clipNameHashText);
                        var clipName = clip.Name;
                        if (clipNameHash == 0)
                        {
                            var normalizedClip = NormalizeClipToken(clipName);
                            if (!string.IsNullOrWhiteSpace(normalizedClip)) clipNameHash = new JenkHash(normalizedClip).Hash;
                        }

                        var expectedHashes = GetExpectedHashes(target.Gaits);
                        var motionMatch = clipNameHash != 0 && expectedHashes.Contains(clipNameHash);
                        if (motionMatch) report.AuthoritativeGaitClipEntryMotionMatches++;

                        var animationHashes = new List<string>();
                        if (clip is Rsc8ClipSingle single)
                        {
                            animationHashes.Add(single.AnimationHash.ToString());
                        }
                        else if (clip is Rsc8ClipMulti multi && multi.Parts.Items != null)
                        {
                            foreach (var part in multi.Parts.Items)
                            {
                                if (part?.Clips.Items == null) continue;
                                foreach (var sub in part.Clips.Items)
                                {
                                    if (sub == null) continue;
                                    var text = sub.AnimationHash.ToString();
                                    if (!animationHashes.Contains(text, StringComparer.OrdinalIgnoreCase)) animationHashes.Add(text);
                                }
                            }
                        }

                        var match = new Rdr2AuthoritativeGaitClipEntryMatch
                        {
                            DictionaryName = target.Name,
                            DictionaryHash = dictHash,
                            SourceKinds = target.Sources.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(),
                            RootClipSetHashes = target.RootClips.OrderBy(x => x).ToList(),
                            GaitLabels = target.Gaits.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(),
                            YcdPath = entry.Path,
                            YcdFileHash = entry.FileHash.Hash,
                            YcdDictionaryName = clips.Name,
                            ClipName = clipName,
                            ClipNameHash = clipNameHash,
                            ClipType = clip.Type.ToString(),
                            MotionNameMatch = motionMatch,
                            AnimationHashes = animationHashes,
                            Evidence = "loaded RSC8 clip.DictHash == authoritative gait fwClipSet DictionaryId; motion match compares clip.NameHash to exact normal-deer motion hash",
                        };
                        report.AuthoritativeGaitClipEntryMatches.Add(match);
                        matchedPaths.Add(entry.Path);

                        log?.Invoke(
                            $"[RDR-ANIM] authoritative-gait-clip-entry-match dict={target.Name ?? (dictText ?? FormatHash(dictHash))} " +
                            $"dictHash={FormatHash(dictHash)} clip={clipName ?? clipNameHashText ?? "-"} clipHash={FormatHash(clipNameHash)} " +
                            $"motionMatch={(motionMatch ? "YES" : "NO")} type={clip.Type} anims={animationHashes.Count:N0} " +
                            $"fileHash={FormatHash(entry.FileHash.Hash)} path={entry.Path}");
                    }
                }
                catch (Exception ex)
                {
                    report.AuthoritativeGaitClipEntryErrors++;
                    if (report.AuthoritativeGaitClipEntryErrors <= 20)
                        log?.Invoke($"[RDR-ANIM] authoritative-gait-clip-entry-error stage=scan path={entry.Path} error={ex.GetType().Name}: {ex.Message}");
                }
            }

            var loaded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var path in matchedPaths.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                if (!loaded.Add(path)) continue;
                var entry = ycdEntries.FirstOrDefault(x => string.Equals(x.Path, path, StringComparison.OrdinalIgnoreCase));
                if (entry == null) continue;

                try
                {
                    var before = report.AnimationEntries.Count;
                    var ycd = manager.LoadFilePack<YcdFile>(entry);
                    var clips = ycd?.Clips;
                    if (clips == null) continue;

                    report.AuthoritativeGaitClipEntryYcdsLoaded++;
                    CaptureClips(clips, entry.Path, report, log: null);

                    if (clips.AnimDicts.Items != null)
                    {
                        for (var i = 0; i < clips.AnimDicts.Items.Length; i++)
                        {
                            var dict = clips.AnimDicts.Items[i];
                            if (dict == null) continue;
                            report.AnimationDictionaries++;
                            AddDictionary(dict, $"authoritative-gait-clip-entry-ycd-embedded:{i}", entry.Path, skeletonTags, report, seen, log: null);
                        }
                    }

                    if (clips.AnimDictImports.Items != null)
                    {
                        foreach (var import in clips.AnimDictImports.Items)
                        {
                            Rpf8FileEntry yadEntry = null;
                            try { yadEntry = dfm.TryGetStreamEntry(import.Hash, Rpf8FileExt.yad); }
                            catch { }
                            if (yadEntry == null) continue;
                            var yad = manager.LoadFilePack<YadFile>(yadEntry);
                            var dict = yad?.Anims;
                            if (dict == null) continue;
                            report.AnimationDictionaries++;
                            AddDictionary(dict, "authoritative-gait-clip-entry-ycd-import", entry.Path + " -> " + yadEntry.Path, skeletonTags, report, seen, log: null);
                        }
                    }

                    var added = Math.Max(0, report.AnimationEntries.Count - before);
                    report.AuthoritativeGaitClipEntryAnimationsAdded += added;
                    log?.Invoke(
                        $"[RDR-ANIM] authoritative-gait-clip-entry-ycd path={entry.Path} dict={clips.Name ?? "(unknown)"} " +
                        $"clips={(clips.Clips?.Length ?? 0):N0} animMap={(int)clips.AnimMapCount:N0} added={added:N0}");
                }
                catch (Exception ex)
                {
                    report.AuthoritativeGaitClipEntryErrors++;
                    if (report.AuthoritativeGaitClipEntryErrors <= 20)
                        log?.Invoke($"[RDR-ANIM] authoritative-gait-clip-entry-error stage=hydrate path={entry.Path} error={ex.GetType().Name}: {ex.Message}");
                }
            }

            log?.Invoke(
                $"[RDR-ANIM] Authoritative gait clip-entry result: targets={report.AuthoritativeGaitClipEntryTargets:N0}, " +
                $"ycdScan={report.AuthoritativeGaitClipEntryYcdFilesScanned:N0}/{report.AuthoritativeGaitClipEntryYcdEntriesTotal:N0}, " +
                $"clipsScanned={report.AuthoritativeGaitClipEntriesScanned:N0}, dictMatches={report.AuthoritativeGaitClipEntryDictionaryMatches:N0}, " +
                $"motionMatches={report.AuthoritativeGaitClipEntryMotionMatches:N0}, loadedYcds={report.AuthoritativeGaitClipEntryYcdsLoaded:N0}, " +
                $"animationsAdded={report.AuthoritativeGaitClipEntryAnimationsAdded:N0}, truncated={(report.AuthoritativeGaitClipEntryScanTruncated ? "YES" : "NO")}, " +
                $"errors={report.AuthoritativeGaitClipEntryErrors:N0}");
        }


        private static void ProbeGlobalAuthoritativeGaitClipEntries(
            Rpf8FileManager manager,
            HashSet<ushort> skeletonTags,
            HashSet<string> seen,
            Rdr2AnimationDiscoveryReport report,
            Action<string> log)
        {
            if (manager == null || skeletonTags == null || seen == null || report == null) return;
            var dfm = manager.DataFileMgr;
            if (dfm == null) return;

            // v0.7.23 proved that none of the five authoritative gait DictionaryIds
            // appear as clip.DictHash inside the complete clip_creatures_mammal family.
            // However the older complete global YCD raw scan already found three raw
            // occurrences of the normal-deer idle DictionaryId 0x322DBB3B outside the
            // family-level identity proof. Combine both observations: raw-prefilter the
            // complete streamed YCD set for every unresolved gait DictionaryId, then
            // semantically inspect individual Rsc8Clip entries only in raw-hit YCDs.
            // This is diagnostic/hydration only and never opens ReadyForRsc7Bake.
            const uint normalDeerCollection = 0xC780FE33;
            const uint normalSelector = 0x4F485502;

            var graph = report.LocoCollectionGraphEntries.FirstOrDefault(x =>
                x != null && x.ExactCollectionMatch &&
                x.CollectionIdentifier == normalDeerCollection &&
                x.SelectorHash == normalSelector);
            if (graph == null || graph.Motions == null) return;

            var targets = new Dictionary<uint, (string Name, HashSet<string> Sources, HashSet<uint> RootClips, HashSet<string> Gaits)>();

            void AddTarget(uint hash, string name, string source, uint rootClip, IEnumerable<string> gaits)
            {
                if (hash == 0) return;
                if (!targets.TryGetValue(hash, out var target))
                {
                    target = (
                        name,
                        new HashSet<string>(StringComparer.OrdinalIgnoreCase),
                        new HashSet<uint>(),
                        new HashSet<string>(StringComparer.OrdinalIgnoreCase));
                }
                if (string.IsNullOrWhiteSpace(target.Name) && !string.IsNullOrWhiteSpace(name)) target.Name = name;
                if (!string.IsNullOrWhiteSpace(source)) target.Sources.Add(source);
                if (rootClip != 0) target.RootClips.Add(rootClip);
                foreach (var gait in gaits ?? Array.Empty<string>())
                    if (!string.IsNullOrWhiteSpace(gait)) target.Gaits.Add(gait);
                targets[hash] = target;
            }

            foreach (var link in report.AuthoritativeGaitClipSetLinks ?? new List<Rdr2AuthoritativeGaitClipSetLink>())
            {
                if (link == null || link.DictionaryHash == 0 || link.ExactYcd) continue;
                if (link.GaitLabels == null || link.GaitLabels.Count == 0) continue;
                AddTarget(link.DictionaryHash, link.DictionaryName, "primary-fwclipset-dictionary", link.ClipSetHash, link.GaitLabels);
            }

            foreach (var link in report.AuthoritativeGaitFallbackLinks ?? new List<Rdr2AuthoritativeGaitFallbackLink>())
            {
                if (link == null || link.DictionaryHash == 0 || link.ExactYcd) continue;
                AddTarget(link.DictionaryHash, link.DictionaryName, "fallback-fwclipset-dictionary", link.RootClipSetHash, link.RootGaitLabels);
            }

            if (targets.Count == 0) return;
            report.AuthoritativeGaitGlobalClipEntryTargets = targets.Count;

            string NormalizeClipToken(string value)
            {
                if (string.IsNullOrWhiteSpace(value)) return null;
                var text = value.Trim().Replace('\\', '/').ToLowerInvariant();
                if (text.StartsWith("pack:/", StringComparison.Ordinal)) text = text.Substring("pack:/".Length);
                if (text.EndsWith(".clip", StringComparison.Ordinal)) text = text.Substring(0, text.Length - ".clip".Length);
                var slash = text.LastIndexOf('/');
                if (slash >= 0 && slash + 1 < text.Length) text = text.Substring(slash + 1);
                return text;
            }

            var expectedByGait = new Dictionary<string, HashSet<uint>>(StringComparer.OrdinalIgnoreCase);
            void AddExpected(string label, uint hash)
            {
                var normalized = NormalizeClipToken(label);
                if (string.IsNullOrWhiteSpace(normalized)) return;
                if (hash == 0) hash = new JenkHash(normalized).Hash;
                if (hash == 0) return;
                if (!expectedByGait.TryGetValue(normalized, out var set))
                {
                    set = new HashSet<uint>();
                    expectedByGait[normalized] = set;
                }
                set.Add(hash);
            }

            void AddNode(Rdr2LocoMotionNode node)
            {
                if (node == null) return;
                AddExpected(node.Motion, node.MotionHash);
                AddExpected(node.Name, node.NameHash);
            }

            foreach (var motion in graph.Motions)
            {
                if (motion == null) continue;
                AddNode(motion.Item);
                AddNode(motion.Base);
                foreach (var variant in motion.Variants ?? new List<Rdr2LocoMotionNode>()) AddNode(variant);
            }

            AddExpected("idle", new JenkHash("idle").Hash);

            HashSet<uint> GetExpectedHashes(IEnumerable<string> gaits)
            {
                var result = new HashSet<uint>();
                foreach (var gait in gaits ?? Array.Empty<string>())
                {
                    var normalized = NormalizeClipToken(gait);
                    if (string.IsNullOrWhiteSpace(normalized)) continue;
                    if (expectedByGait.TryGetValue(normalized, out var set)) result.UnionWith(set);
                    if (string.Equals(normalized, "idle_base", StringComparison.OrdinalIgnoreCase) &&
                        expectedByGait.TryGetValue("idle", out var idleSet)) result.UnionWith(idleSet);
                }
                return result;
            }

            bool ContainsHash(byte[] data, uint target)
            {
                if (data == null || data.Length < 4) return false;
                var le = new byte[]
                {
                    (byte)(target & 0xFF),
                    (byte)((target >> 8) & 0xFF),
                    (byte)((target >> 16) & 0xFF),
                    (byte)((target >> 24) & 0xFF),
                };
                var be = new byte[] { le[3], le[2], le[1], le[0] };
                var span = data.AsSpan();
                return span.IndexOf(le.AsSpan()) >= 0 || span.IndexOf(be.AsSpan()) >= 0;
            }

            const int ycdBudget = 40000;
            const long byteBudget = 8L * 1024L * 1024L * 1024L;
            report.AuthoritativeGaitGlobalClipEntryYcdBudget = ycdBudget;
            report.AuthoritativeGaitGlobalClipEntryByteBudget = byteBudget;

            var ycdEntries = manager.EntryDict.Values
                .OfType<Rpf8FileEntry>()
                .Where(x => x.FileExtId == Rpf8FileExt.ycd && !string.IsNullOrWhiteSpace(x.Path))
                .GroupBy(x => x.Path, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .OrderBy(x => x.Path, StringComparer.OrdinalIgnoreCase)
                .ToList();

            report.AuthoritativeGaitGlobalClipEntryYcdEntriesTotal = ycdEntries.Count;

            log?.Invoke(
                $"[RDR-ANIM] Global authoritative gait clip-entry probe: targets={targets.Count:N0}, " +
                $"totalYcd={ycdEntries.Count:N0}, entryBudget={ycdBudget:N0}, byteBudget={byteBudget:N0}");

            foreach (var pair in targets.OrderBy(x => x.Key))
            {
                var expected = GetExpectedHashes(pair.Value.Gaits);
                log?.Invoke(
                    $"[RDR-ANIM] global-gait-clip-entry-target dictHash={FormatHash(pair.Key)} " +
                    $"dict={pair.Value.Name ?? "-"} gaits={(pair.Value.Gaits.Count == 0 ? "-" : string.Join(",", pair.Value.Gaits.OrderBy(x => x)))} " +
                    $"expectedClipHashes={(expected.Count == 0 ? "-" : string.Join(",", expected.OrderBy(x => x).Select(FormatHash)))}");
            }

            var matchedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var entry in ycdEntries.Take(ycdBudget))
            {
                if (report.AuthoritativeGaitGlobalClipEntryBytesScanned >= byteBudget)
                {
                    report.AuthoritativeGaitGlobalClipEntryScanTruncated = true;
                    break;
                }

                byte[] raw = null;
                try
                {
                    raw = manager.GetFileData(entry.Path);
                    report.AuthoritativeGaitGlobalClipEntryYcdFilesScanned++;
                    if (raw != null) report.AuthoritativeGaitGlobalClipEntryBytesScanned += raw.LongLength;
                }
                catch (Exception ex)
                {
                    report.AuthoritativeGaitGlobalClipEntryErrors++;
                    if (report.AuthoritativeGaitGlobalClipEntryErrors <= 20)
                        log?.Invoke($"[RDR-ANIM] global-gait-clip-entry-error stage=raw path={entry.Path} error={ex.GetType().Name}: {ex.Message}");
                    continue;
                }

                if (raw == null || raw.Length < 4) continue;

                var rawTargets = targets.Keys.Where(hash => ContainsHash(raw, hash)).OrderBy(x => x).ToList();
                if (rawTargets.Count == 0) continue;

                report.AuthoritativeGaitGlobalClipEntryRawHitFiles++;
                report.AuthoritativeGaitGlobalClipEntryRawTargetHits += rawTargets.Count;

                try
                {
                    var ycd = manager.LoadFilePack<YcdFile>(entry);
                    var clips = ycd?.Clips;
                    if (clips?.Clips == null) continue;

                    report.AuthoritativeGaitGlobalClipEntryRawHitYcdsLoaded++;

                    var observedDictHashes = new HashSet<uint>();
                    var observedNameHashes = new HashSet<uint>();
                    var exactBefore = report.AuthoritativeGaitGlobalClipEntryDictionaryMatches;
                    var motionBefore = report.AuthoritativeGaitGlobalClipEntryMotionMatches;

                    foreach (var clip in clips.Clips)
                    {
                        if (clip == null) continue;
                        report.AuthoritativeGaitGlobalClipEntriesScanned++;

                        TryGetHashLikeUInt(clip.DictHash, out var dictHash, out var dictText);
                        TryGetHashLikeUInt(clip.NameHash, out var clipNameHash, out var clipNameHashText);
                        var clipName = clip.Name;

                        if (dictHash != 0) observedDictHashes.Add(dictHash);
                        if (clipNameHash == 0)
                        {
                            var normalizedClip = NormalizeClipToken(clipName);
                            if (!string.IsNullOrWhiteSpace(normalizedClip)) clipNameHash = new JenkHash(normalizedClip).Hash;
                        }
                        if (clipNameHash != 0) observedNameHashes.Add(clipNameHash);

                        if (dictHash == 0 || !targets.TryGetValue(dictHash, out var target)) continue;

                        report.AuthoritativeGaitGlobalClipEntryDictionaryMatches++;

                        var expectedHashes = GetExpectedHashes(target.Gaits);
                        var motionMatch = clipNameHash != 0 && expectedHashes.Contains(clipNameHash);
                        if (motionMatch) report.AuthoritativeGaitGlobalClipEntryMotionMatches++;

                        var animationHashes = new List<string>();
                        if (clip is Rsc8ClipSingle single)
                        {
                            animationHashes.Add(single.AnimationHash.ToString());
                        }
                        else if (clip is Rsc8ClipMulti multi && multi.Parts.Items != null)
                        {
                            foreach (var part in multi.Parts.Items)
                            {
                                if (part?.Clips.Items == null) continue;
                                foreach (var sub in part.Clips.Items)
                                {
                                    if (sub == null) continue;
                                    var text = sub.AnimationHash.ToString();
                                    if (!animationHashes.Contains(text, StringComparer.OrdinalIgnoreCase))
                                        animationHashes.Add(text);
                                }
                            }
                        }

                        report.AuthoritativeGaitGlobalClipEntryMatches.Add(new Rdr2AuthoritativeGaitClipEntryMatch
                        {
                            DictionaryName = target.Name,
                            DictionaryHash = dictHash,
                            SourceKinds = target.Sources.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(),
                            RootClipSetHashes = target.RootClips.OrderBy(x => x).ToList(),
                            GaitLabels = target.Gaits.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(),
                            YcdPath = entry.Path,
                            YcdFileHash = entry.FileHash.Hash,
                            YcdDictionaryName = clips.Name,
                            ClipName = clipName,
                            ClipNameHash = clipNameHash,
                            ClipType = clip.Type.ToString(),
                            MotionNameMatch = motionMatch,
                            AnimationHashes = animationHashes,
                            Evidence = "global raw-assisted YCD hit; loaded RSC8 clip.DictHash == authoritative gait fwClipSet DictionaryId",
                        });
                        matchedPaths.Add(entry.Path);

                        log?.Invoke(
                            $"[RDR-ANIM] global-gait-clip-entry-match dict={target.Name ?? dictText ?? FormatHash(dictHash)} " +
                            $"dictHash={FormatHash(dictHash)} clip={clipName ?? clipNameHashText ?? "-"} clipHash={FormatHash(clipNameHash)} " +
                            $"motionMatch={(motionMatch ? "YES" : "NO")} type={clip.Type} anims={animationHashes.Count:N0} " +
                            $"fileHash={FormatHash(entry.FileHash.Hash)} path={entry.Path}");
                    }

                    var exactInFile = report.AuthoritativeGaitGlobalClipEntryDictionaryMatches - exactBefore;
                    var motionInFile = report.AuthoritativeGaitGlobalClipEntryMotionMatches - motionBefore;

                    report.AuthoritativeGaitGlobalClipEntryRawYcdHits.Add(new Rdr2AuthoritativeGaitRawYcdHit
                    {
                        YcdPath = entry.Path,
                        YcdFileHash = entry.FileHash.Hash,
                        YcdDictionaryName = clips.Name,
                        TargetHashes = rawTargets,
                        ClipCount = clips.Clips.Length,
                        ObservedClipDictionaryHashes = observedDictHashes.OrderBy(x => x).ToList(),
                        ObservedClipNameHashes = observedNameHashes.OrderBy(x => x).ToList(),
                        ExactClipDictionaryMatches = exactInFile,
                        ExactMotionMatches = motionInFile,
                        Evidence = exactInFile > 0
                            ? "raw gait DictionaryId occurs in YCD and exact loaded clip.DictHash match was found"
                            : "raw gait DictionaryId occurs in YCD but no loaded clip.DictHash equals the target; hash belongs to another RSC8 field",
                    });

                    log?.Invoke(
                        $"[RDR-ANIM] global-gait-clip-entry-rawhit targets={string.Join(",", rawTargets.Select(FormatHash))} " +
                        $"clips={clips.Clips.Length:N0} observedDicts={observedDictHashes.Count:N0} exactDictMatches={exactInFile:N0} " +
                        $"motionMatches={motionInFile:N0} fileHash={FormatHash(entry.FileHash.Hash)} path={entry.Path}");
                }
                catch (Exception ex)
                {
                    report.AuthoritativeGaitGlobalClipEntryErrors++;
                    if (report.AuthoritativeGaitGlobalClipEntryErrors <= 20)
                        log?.Invoke($"[RDR-ANIM] global-gait-clip-entry-error stage=load path={entry.Path} error={ex.GetType().Name}: {ex.Message}");
                }
            }

            if (ycdEntries.Count > ycdBudget)
                report.AuthoritativeGaitGlobalClipEntryScanTruncated = true;

            var loaded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var path in matchedPaths.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                if (!loaded.Add(path)) continue;
                var entry = ycdEntries.FirstOrDefault(x => string.Equals(x.Path, path, StringComparison.OrdinalIgnoreCase));
                if (entry == null) continue;

                try
                {
                    var before = report.AnimationEntries.Count;
                    var ycd = manager.LoadFilePack<YcdFile>(entry);
                    var clips = ycd?.Clips;
                    if (clips == null) continue;

                    report.AuthoritativeGaitGlobalClipEntryYcdsLoaded++;
                    CaptureClips(clips, entry.Path, report, log: null);

                    if (clips.AnimDicts.Items != null)
                    {
                        for (var i = 0; i < clips.AnimDicts.Items.Length; i++)
                        {
                            var dict = clips.AnimDicts.Items[i];
                            if (dict == null) continue;
                            report.AnimationDictionaries++;
                            AddDictionary(dict, $"authoritative-gait-global-clip-entry-ycd-embedded:{i}", entry.Path, skeletonTags, report, seen, log: null);
                        }
                    }

                    if (clips.AnimDictImports.Items != null)
                    {
                        foreach (var import in clips.AnimDictImports.Items)
                        {
                            Rpf8FileEntry yadEntry = null;
                            try { yadEntry = dfm.TryGetStreamEntry(import.Hash, Rpf8FileExt.yad); }
                            catch { }
                            if (yadEntry == null) continue;
                            var yad = manager.LoadFilePack<YadFile>(yadEntry);
                            var dict = yad?.Anims;
                            if (dict == null) continue;
                            report.AnimationDictionaries++;
                            AddDictionary(dict, "authoritative-gait-global-clip-entry-ycd-import", entry.Path + " -> " + yadEntry.Path, skeletonTags, report, seen, log: null);
                        }
                    }

                    var added = Math.Max(0, report.AnimationEntries.Count - before);
                    report.AuthoritativeGaitGlobalClipEntryAnimationsAdded += added;
                    log?.Invoke(
                        $"[RDR-ANIM] global-gait-clip-entry-ycd path={entry.Path} dict={clips.Name ?? "(unknown)"} " +
                        $"clips={(clips.Clips?.Length ?? 0):N0} animMap={(int)clips.AnimMapCount:N0} added={added:N0}");
                }
                catch (Exception ex)
                {
                    report.AuthoritativeGaitGlobalClipEntryErrors++;
                    if (report.AuthoritativeGaitGlobalClipEntryErrors <= 20)
                        log?.Invoke($"[RDR-ANIM] global-gait-clip-entry-error stage=hydrate path={entry.Path} error={ex.GetType().Name}: {ex.Message}");
                }
            }

            log?.Invoke(
                $"[RDR-ANIM] Global authoritative gait clip-entry result: targets={report.AuthoritativeGaitGlobalClipEntryTargets:N0}, " +
                $"ycdScan={report.AuthoritativeGaitGlobalClipEntryYcdFilesScanned:N0}/{report.AuthoritativeGaitGlobalClipEntryYcdEntriesTotal:N0}, " +
                $"bytes={report.AuthoritativeGaitGlobalClipEntryBytesScanned:N0}, rawHitFiles={report.AuthoritativeGaitGlobalClipEntryRawHitFiles:N0}, " +
                $"rawTargetHits={report.AuthoritativeGaitGlobalClipEntryRawTargetHits:N0}, loadedRawHitYcds={report.AuthoritativeGaitGlobalClipEntryRawHitYcdsLoaded:N0}, " +
                $"clipsScanned={report.AuthoritativeGaitGlobalClipEntriesScanned:N0}, dictMatches={report.AuthoritativeGaitGlobalClipEntryDictionaryMatches:N0}, " +
                $"motionMatches={report.AuthoritativeGaitGlobalClipEntryMotionMatches:N0}, loadedYcds={report.AuthoritativeGaitGlobalClipEntryYcdsLoaded:N0}, " +
                $"animationsAdded={report.AuthoritativeGaitGlobalClipEntryAnimationsAdded:N0}, truncated={(report.AuthoritativeGaitGlobalClipEntryScanTruncated ? "YES" : "NO")}, " +
                $"errors={report.AuthoritativeGaitGlobalClipEntryErrors:N0}");
        }


        private static void ProbeAuthoritativeGaitMegaContainerMappings(
            Rdr2AnimationDiscoveryReport report,
            Action<string> log)
        {
            if (report == null) return;

            var matches = report.AuthoritativeGaitGlobalClipEntryMatches?
                .Where(x => x != null && x.DictionaryHash != 0 && x.YcdFileHash != 0)
                .ToList() ?? new List<Rdr2AuthoritativeGaitClipEntryMatch>();
            if (matches.Count == 0) return;

            var required = new Dictionary<uint, string>();
            void AddRequired(uint hash, string name)
            {
                if (hash == 0) return;
                if (!required.ContainsKey(hash) || string.IsNullOrWhiteSpace(required[hash]))
                    required[hash] = name;
            }

            foreach (var link in report.AuthoritativeGaitClipSetLinks ?? new List<Rdr2AuthoritativeGaitClipSetLink>())
            {
                if (link == null || link.ExactYcd || link.DictionaryHash == 0) continue;
                if (link.GaitLabels == null || link.GaitLabels.Count == 0) continue;
                AddRequired(link.DictionaryHash, link.DictionaryName);
            }
            foreach (var link in report.AuthoritativeGaitFallbackLinks ?? new List<Rdr2AuthoritativeGaitFallbackLink>())
            {
                if (link == null || link.ExactYcd || link.DictionaryHash == 0) continue;
                AddRequired(link.DictionaryHash, link.DictionaryName);
            }
            if (required.Count == 0) return;

            string ClipLeaf(string value)
            {
                if (string.IsNullOrWhiteSpace(value)) return null;
                var s = value.Trim().Replace('\\', '/').ToLowerInvariant();
                if (s.StartsWith("pack:/", StringComparison.Ordinal)) s = s.Substring(6);
                if (s.EndsWith(".clip", StringComparison.Ordinal)) s = s.Substring(0, s.Length - 5);
                var slash = s.LastIndexOf('/');
                return slash >= 0 ? s.Substring(slash + 1) : s;
            }

            string AnimLeaf(string value)
            {
                if (string.IsNullOrWhiteSpace(value)) return null;
                var s = value.Trim().Replace('\\', '/').ToLowerInvariant();
                if (s.StartsWith("pack:/", StringComparison.Ordinal)) s = s.Substring(6);
                if (s.EndsWith(".anim", StringComparison.Ordinal)) s = s.Substring(0, s.Length - 5);
                var slash = s.LastIndexOf('/');
                return slash >= 0 ? s.Substring(slash + 1) : s;
            }

            bool FiniteProbe(Rsc8Anim anim, out int samples, out int finite)
            {
                samples = 0;
                finite = 0;
                if (anim?.Sequences.Items == null || anim.Sequences.Items.Length == 0 ||
                    anim.BoneIds.Items == null || anim.BoneIds.Items.Length == 0)
                    return false;

                try
                {
                    var frames = new[] { 0, Math.Max(0, anim.FrameCount / 2), Math.Max(0, anim.FrameCount - 1) }
                        .Distinct().ToArray();
                    var tracks = Math.Min(anim.BoneIds.Items.Length, 16);
                    var sequenceSize = Math.Max(1, (int)anim.SequenceSize);

                    foreach (var frameIndex in frames)
                    {
                        var sequenceIndex = Math.Min(anim.Sequences.Items.Length - 1, frameIndex / sequenceSize);
                        var localFrame = frameIndex % sequenceSize;
                        var seq = anim.Sequences.Items[sequenceIndex];
                        if (seq?.Tracks == null) continue;
                        localFrame = Math.Min(localFrame, Math.Max(0, seq.FrameCount - 1));

                        for (var trackIndex = 0; trackIndex < Math.Min(tracks, seq.Tracks.Length); trackIndex++)
                        {
                            var track = seq.Tracks[trackIndex];
                            if (track == null) continue;
                            samples++;
                            if (IsFinite(track.EvaluateVector(localFrame))) finite++;
                        }
                    }
                    return samples > 0 && samples == finite;
                }
                catch
                {
                    return false;
                }
            }

            var resources = matches
                .GroupBy(x => $"{x.YcdFileHash:X8}|{x.YcdDictionaryName ?? string.Empty}", StringComparer.OrdinalIgnoreCase)
                .Select(g => new
                {
                    FileHash = g.First().YcdFileHash,
                    DictionaryName = g.First().YcdDictionaryName,
                    Matches = g.ToList(),
                    Paths = g.Select(x => x.YcdPath).Where(x => !string.IsNullOrWhiteSpace(x))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(),
                    Targets = g.Select(x => x.DictionaryHash).Distinct().ToHashSet(),
                })
                .ToList();

            report.AuthoritativeGaitMegaContainerCandidates = resources.Count;
            var complete = resources.Where(r => required.Keys.All(r.Targets.Contains)).ToList();
            report.AuthoritativeGaitMegaCompleteContainers = complete.Count;

            log?.Invoke(
                $"[RDR-ANIM] Authoritative gait mega-container probe: requiredTargets={required.Count:N0}, " +
                $"resourceCandidates={resources.Count:N0}, completeContainers={complete.Count:N0}, " +
                $"globalScanComplete={(report.AuthoritativeGaitGlobalClipEntryScanTruncated ? "NO" : "YES")}");

            if (complete.Count != 1 ||
                report.AuthoritativeGaitGlobalClipEntryScanTruncated ||
                report.AuthoritativeGaitGlobalClipEntryErrors != 0)
                return;

            var selected = complete[0];
            report.AuthoritativeGaitMegaFileHash = selected.FileHash;
            report.AuthoritativeGaitMegaDictionaryName = selected.DictionaryName;
            report.AuthoritativeGaitMegaPaths = selected.Paths;

            var allResolved = true;
            foreach (var pair in required.OrderBy(x => x.Key))
            {
                var dictMatches = selected.Matches.Where(x => x.DictionaryHash == pair.Key).ToList();
                var dictName = dictMatches.Select(x => x.DictionaryName)
                    .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) ?? pair.Value;
                var leaf = !string.IsNullOrWhiteSpace(dictName) &&
                           dictName.EndsWith("@idle", StringComparison.OrdinalIgnoreCase)
                    ? "idle" : "move";

                var canonical = dictMatches
                    .Where(x => string.Equals(ClipLeaf(x.ClipName), leaf, StringComparison.OrdinalIgnoreCase))
                    .GroupBy(
                        x => $"{x.DictionaryHash:X8}|{x.ClipNameHash:X8}|{x.ClipName ?? string.Empty}|" +
                             string.Join(",", x.AnimationHashes ?? new List<string>()),
                        StringComparer.OrdinalIgnoreCase)
                    .Select(g => g.First())
                    .ToList();

                if (canonical.Count != 1)
                {
                    allResolved = false;
                    report.AuthoritativeGaitMegaErrors++;
                    log?.Invoke(
                        $"[RDR-ANIM] gait-mega-canonical-miss dict={dictName ?? FormatHash(pair.Key)} " +
                        $"dictHash={FormatHash(pair.Key)} leaf={leaf} logicalMatches={canonical.Count:N0}");
                    continue;
                }

                var map = canonical[0];
                report.AuthoritativeGaitMegaCanonicalMappings.Add(map);
                var anims = map.AnimationHashes?.Distinct(StringComparer.OrdinalIgnoreCase).ToList()
                    ?? new List<string>();
                report.AuthoritativeGaitMegaCanonicalAnimationReferences += anims.Count;

                log?.Invoke(
                    $"[RDR-ANIM] gait-mega-canonical dict={dictName ?? FormatHash(pair.Key)} " +
                    $"dictHash={FormatHash(pair.Key)} clip={map.ClipName ?? "-"} " +
                    $"clipHash={FormatHash(map.ClipNameHash)} anims={string.Join(",", anims)}");

                foreach (var hash in anims)
                {
                    var normalized = AnimLeaf(hash);
                    var entries = report.AnimationEntries
                        .Where(x => x != null &&
                            selected.Paths.Contains(x.SourcePath, StringComparer.OrdinalIgnoreCase) &&
                            string.Equals(AnimLeaf(x.Name), normalized, StringComparison.OrdinalIgnoreCase))
                        .OrderByDescending(x => x.MatchedSkeletonTags)
                        .ThenBy(x => x.MissingSkeletonTags)
                        .ThenByDescending(x => x.Tracks)
                        .ToList();

                    if (entries.Count == 0)
                    {
                        allResolved = false;
                        report.AuthoritativeGaitMegaErrors++;
                        log?.Invoke(
                            $"[RDR-ANIM] gait-mega-animation-miss dictHash={FormatHash(pair.Key)} anim={hash}");
                        continue;
                    }

                    var entry = entries[0];
                    var ok = FiniteProbe(entry.RuntimeAnimation, out var samples, out var finite);
                    report.AuthoritativeGaitMegaCanonicalAnimationResolved++;
                    report.AuthoritativeGaitMegaDecodeAnimations++;
                    report.AuthoritativeGaitMegaDecodeSamples += samples;
                    report.AuthoritativeGaitMegaDecodeFiniteSamples += finite;
                    if (ok) report.AuthoritativeGaitMegaDecodePassed++;
                    else
                    {
                        allResolved = false;
                        report.AuthoritativeGaitMegaErrors++;
                    }

                    log?.Invoke(
                        $"[RDR-ANIM] gait-mega-animation dictHash={FormatHash(pair.Key)} " +
                        $"clip={map.ClipName ?? "-"} anim={entry.Name ?? hash} frames={entry.FrameCount:N0} " +
                        $"tracks={entry.Tracks:N0} matched={entry.MatchedSkeletonTags:N0} " +
                        $"missing={entry.MissingSkeletonTags:N0} decode={finite:N0}/{samples:N0} " +
                        $"success={(ok ? "YES" : "NO")} source={entry.SourcePath}");
                }
            }

            report.AuthoritativeGaitMegaUniqueCanonicalAnimations =
                report.AuthoritativeGaitMegaCanonicalMappings
                    .SelectMany(x => x.AnimationHashes ?? new List<string>())
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Count();

            report.AuthoritativeGaitMegaAuthoritative =
                report.AuthoritativeGaitMegaCanonicalMappings.Count == required.Count &&
                report.AuthoritativeGaitMegaCanonicalAnimationResolved ==
                    report.AuthoritativeGaitMegaCanonicalAnimationReferences &&
                report.AuthoritativeGaitMegaDecodePassed == report.AuthoritativeGaitMegaDecodeAnimations &&
                allResolved &&
                report.AuthoritativeGaitMegaErrors == 0;

            log?.Invoke(
                $"[RDR-ANIM] Authoritative gait mega-container result: fileHash={FormatHash(report.AuthoritativeGaitMegaFileHash)}, " +
                $"dict={report.AuthoritativeGaitMegaDictionaryName ?? "-"}, paths={report.AuthoritativeGaitMegaPaths.Count:N0}, " +
                $"canonicalMappings={report.AuthoritativeGaitMegaCanonicalMappings.Count:N0}/{required.Count:N0}, " +
                $"animationRefs={report.AuthoritativeGaitMegaCanonicalAnimationResolved:N0}/{report.AuthoritativeGaitMegaCanonicalAnimationReferences:N0}, " +
                $"uniqueAnimations={report.AuthoritativeGaitMegaUniqueCanonicalAnimations:N0}, " +
                $"decode={report.AuthoritativeGaitMegaDecodePassed:N0}/{report.AuthoritativeGaitMegaDecodeAnimations:N0}, " +
                $"finite={report.AuthoritativeGaitMegaDecodeFiniteSamples:N0}/{report.AuthoritativeGaitMegaDecodeSamples:N0}, " +
                $"authoritative={(report.AuthoritativeGaitMegaAuthoritative ? "YES" : "NO")}, " +
                $"errors={report.AuthoritativeGaitMegaErrors:N0}");
        }


        private static string NormalizeAnimationLeaf(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            var s = value.Trim().Replace('\\', '/').ToLowerInvariant();
            if (s.StartsWith("pack:/", StringComparison.Ordinal)) s = s.Substring(6);
            if (s.EndsWith(".anim", StringComparison.Ordinal)) s = s.Substring(0, s.Length - 5);
            var slash = s.LastIndexOf('/');
            return slash >= 0 ? s.Substring(slash + 1) : s;
        }


        private static void WriteAuthoritativeGaitRsc7TrackMapPreflight(
            Rdr2AnimationDiscoveryReport report,
            SkeletonIR sourceSkeleton,
            Action<string> log)
        {
            if (report == null ||
                sourceSkeleton == null ||
                !report.AuthoritativeGaitMegaAuthoritative)
                return;

            try
            {
                var outputPath = report.OutputPath;
                if (string.IsNullOrWhiteSpace(outputPath))
                    throw new InvalidOperationException("Animation report output path is empty.");

                const string animationsSuffix = ".animations.json";
                var trackMapPath = outputPath.EndsWith(animationsSuffix, StringComparison.OrdinalIgnoreCase)
                    ? outputPath.Substring(0, outputPath.Length - animationsSuffix.Length) + ".rsc7-trackmap-preflight.json"
                    : outputPath + ".rsc7-trackmap-preflight.json";

                var tagMap = sourceSkeleton.Bones
                    .Where(x => x != null && x.Tag != 0)
                    .GroupBy(x => x.Tag)
                    .ToDictionary(x => x.Key, x => x.First());

                var indexMap = sourceSkeleton.Bones
                    .Where(x => x != null)
                    .GroupBy(x => x.Index)
                    .ToDictionary(x => x.Key, x => x.First());

                var refs = report.AuthoritativeGaitMegaCanonicalMappings
                    .Where(x => x != null)
                    .SelectMany(x => x.AnimationHashes ?? new List<string>())
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var animations = new List<object>();
                var unresolvedGlobal = new HashSet<ushort>();
                var directGlobal = new HashSet<ushort>();
                var indexCandidateGlobal = new HashSet<ushort>();
                var zeroBoneTracks = 0;
                var directTracks = 0;
                var unresolvedTracks = 0;
                var totalTracks = 0;
                var errors = 0;
                var resolvedAnimations = 0;

                foreach (var reference in refs)
                {
                    var normalized = NormalizeAnimationLeaf(reference);
                    var entry = report.AnimationEntries
                        .Where(x => x != null &&
                            report.AuthoritativeGaitMegaPaths.Contains(
                                x.SourcePath,
                                StringComparer.OrdinalIgnoreCase) &&
                            string.Equals(
                                NormalizeAnimationLeaf(x.Name),
                                normalized,
                                StringComparison.OrdinalIgnoreCase))
                        .OrderByDescending(x => x.MatchedSkeletonTags)
                        .ThenBy(x => x.MissingSkeletonTags)
                        .ThenByDescending(x => x.Tracks)
                        .FirstOrDefault();

                    if (entry?.RuntimeAnimation == null ||
                        entry.RuntimeAnimation.BoneIds.Items == null)
                    {
                        errors++;
                        animations.Add(new
                        {
                            Reference = reference,
                            ResolvedAnimation = false,
                            Error = "Runtime animation or BoneIds were unavailable.",
                        });
                        continue;
                    }

                    resolvedAnimations++;
                    var anim = entry.RuntimeAnimation;
                    var rows = new List<object>();
                    var animDirect = new HashSet<ushort>();
                    var animUnresolved = new HashSet<ushort>();
                    var animIndexCandidates = new HashSet<ushort>();
                    var animZeroTracks = 0;
                    var animDirectTracks = 0;
                    var animUnresolvedTracks = 0;

                    for (var trackIndex = 0; trackIndex < anim.BoneIds.Items.Length; trackIndex++)
                    {
                        var id = anim.BoneIds.Items[trackIndex];
                        totalTracks++;

                        BoneIR directBone = null;
                        BoneIR indexCandidate = null;
                        var mapping = "unresolved";

                        if (id.BoneId == 0)
                        {
                            mapping = "zero/special";
                            zeroBoneTracks++;
                            animZeroTracks++;
                        }
                        else if (tagMap.TryGetValue(id.BoneId, out directBone))
                        {
                            mapping = "source-tag";
                            directTracks++;
                            animDirectTracks++;
                            directGlobal.Add(id.BoneId);
                            animDirect.Add(id.BoneId);
                        }
                        else
                        {
                            unresolvedTracks++;
                            animUnresolvedTracks++;
                            unresolvedGlobal.Add(id.BoneId);
                            animUnresolved.Add(id.BoneId);

                            // Diagnostic only. A numeric equality with SourceIndex is NOT promoted
                            // to an animation mapping without independent format evidence.
                            if (indexMap.TryGetValue((int)id.BoneId, out indexCandidate))
                            {
                                indexCandidateGlobal.Add(id.BoneId);
                                animIndexCandidates.Add(id.BoneId);
                            }
                        }

                        rows.Add(new
                        {
                            TrackIndex = trackIndex,
                            BoneId = $"0x{id.BoneId:X4}",
                            id.TypeId,
                            id.TrackId,
                            Mapping = mapping,
                            SourceIndex = directBone?.Index,
                            SourceBoneName = directBone?.Name,
                            SourceBoneTag = directBone != null ? $"0x{directBone.Tag:X4}" : null,
                            IndexCandidate = indexCandidate != null,
                            IndexCandidateSourceIndex = indexCandidate?.Index,
                            IndexCandidateBoneName = indexCandidate?.Name,
                            IndexCandidateBoneTag = indexCandidate != null ? $"0x{indexCandidate.Tag:X4}" : null,
                        });
                    }

                    animations.Add(new
                    {
                        Reference = reference,
                        ResolvedAnimation = true,
                        entry.Name,
                        entry.DictionaryName,
                        entry.SourcePath,
                        entry.Signature,
                        entry.FrameCount,
                        entry.Duration,
                        Tracks = anim.BoneIds.Items.Length,
                        ZeroBoneIdTracks = animZeroTracks,
                        DirectTagTracks = animDirectTracks,
                        UnresolvedTracks = animUnresolvedTracks,
                        UniqueDirectTagBoneIds = animDirect
                            .OrderBy(x => x)
                            .Select(x => $"0x{x:X4}")
                            .ToList(),
                        UniqueUnresolvedBoneIds = animUnresolved
                            .OrderBy(x => x)
                            .Select(x => $"0x{x:X4}")
                            .ToList(),
                        IndexCandidateBoneIds = animIndexCandidates
                            .OrderBy(x => x)
                            .Select(x => $"0x{x:X4}")
                            .ToList(),
                        TrackRows = rows,
                    });
                }

                report.Rsc7TrackMapPath = trackMapPath;
                report.Rsc7TrackMapUniqueAnimations = refs.Count;
                report.Rsc7TrackMapResolvedAnimations = resolvedAnimations;
                report.Rsc7TrackMapTracks = totalTracks;
                report.Rsc7TrackMapZeroBoneTracks = zeroBoneTracks;
                report.Rsc7TrackMapDirectTagTracks = directTracks;
                report.Rsc7TrackMapUnresolvedTracks = unresolvedTracks;
                report.Rsc7TrackMapDirectTagBoneIds = directGlobal.Count;
                report.Rsc7TrackMapUnresolvedBoneIds = unresolvedGlobal.Count;
                report.Rsc7TrackMapIndexCandidateBoneIds = indexCandidateGlobal.Count;
                report.Rsc7TrackMapErrors = errors;
                report.Rsc7TrackMapAuthoritative =
                    errors == 0 &&
                    resolvedAnimations == refs.Count &&
                    refs.Count == report.AuthoritativeGaitMegaUniqueCanonicalAnimations &&
                    unresolvedGlobal.Count == 0;

                var preflight = new
                {
                    Format = "CTB-RSC7-TRACKMAP-PREFLIGHT-v1",
                    report.PedName,
                    SourceSkeletonBones = sourceSkeleton.Bones.Count,
                    SourceSkeletonUniqueNonZeroTags = tagMap.Count,
                    AuthoritativeMega = new
                    {
                        FileHash = FormatHash(report.AuthoritativeGaitMegaFileHash),
                        report.AuthoritativeGaitMegaDictionaryName,
                        Paths = report.AuthoritativeGaitMegaPaths,
                    },
                    UniqueAnimations = refs.Count,
                    ResolvedAnimations = resolvedAnimations,
                    TotalTracks = totalTracks,
                    ZeroBoneIdTracks = zeroBoneTracks,
                    DirectTagTracks = directTracks,
                    UnresolvedTracks = unresolvedTracks,
                    UniqueDirectTagBoneIds = directGlobal.Count,
                    UniqueUnresolvedBoneIds = unresolvedGlobal.Count,
                    IndexCandidateBoneIds = indexCandidateGlobal.Count,
                    UnresolvedBoneIds = unresolvedGlobal
                        .OrderBy(x => x)
                        .Select(x => $"0x{x:X4}")
                        .ToList(),
                    IndexCandidateUnresolvedBoneIds = indexCandidateGlobal
                        .OrderBy(x => x)
                        .Select(x => $"0x{x:X4}")
                        .ToList(),
                    Authoritative = report.Rsc7TrackMapAuthoritative,
                    Errors = errors,
                    Animations = animations,
                };

                File.WriteAllText(
                    trackMapPath,
                    JsonSerializer.Serialize(
                        preflight,
                        new JsonSerializerOptions { WriteIndented = true }));

                report.Rsc7TrackMapWritten = true;

                log?.Invoke(
                    $"[RDR-ANIM] RSC7 track-map preflight: animations={resolvedAnimations:N0}/{refs.Count:N0}, " +
                    $"tracks={totalTracks:N0}, zero={zeroBoneTracks:N0}, directTagTracks={directTracks:N0}, " +
                    $"unresolvedTracks={unresolvedTracks:N0}, directTagIds={directGlobal.Count:N0}, " +
                    $"unresolvedIds={unresolvedGlobal.Count:N0}, indexCandidates={indexCandidateGlobal.Count:N0}, " +
                    $"authoritative={(report.Rsc7TrackMapAuthoritative ? "YES" : "NO")}, errors={errors:N0}");

                if (unresolvedGlobal.Count > 0)
                {
                    log?.Invoke(
                        "[RDR-ANIM] rsc7-trackmap-unresolved-sample: " +
                        string.Join(",", unresolvedGlobal
                            .OrderBy(x => x)
                            .Take(24)
                            .Select(x => $"0x{x:X4}")) +
                        (unresolvedGlobal.Count > 24 ? ",..." : string.Empty));
                }

                log?.Invoke($"[RDR-ANIM] RSC7 TRACK MAP REPORT: {trackMapPath}");
            }
            catch (Exception ex)
            {
                report.Rsc7TrackMapWritten = false;
                report.Rsc7TrackMapAuthoritative = false;
                report.Rsc7TrackMapErrors++;
                report.Rsc7TrackMapError = ex.Message;
                log?.Invoke($"[RDR-ANIM] RSC7 TRACK MAP ERROR: {ex.Message}");
            }
        }


        private sealed class Rsc8BoneIdObservation
        {
            public string Animation { get; set; }
            public uint Signature { get; set; }
            public int TrackIndex { get; set; }
            public ushort BoneId { get; set; }
            public byte TypeId { get; set; }
            public byte TrackId { get; set; }
        }


        private static void WriteRsc8BoneIdSemanticProbe(
            Rdr2AnimationDiscoveryReport report,
            SkeletonIR sourceSkeleton,
            Rsc8Skeleton runtimeSkeleton,
            object runtimePiece,
            Action<string> log)
        {
            if (report == null ||
                sourceSkeleton == null ||
                !report.AuthoritativeGaitMegaAuthoritative ||
                !report.Rsc7TrackMapWritten ||
                report.Rsc7TrackMapUnresolvedBoneIds <= 0)
                return;

            try
            {
                var outputPath = report.OutputPath;
                if (string.IsNullOrWhiteSpace(outputPath))
                    throw new InvalidOperationException("Animation report output path is empty.");

                const string animationsSuffix = ".animations.json";
                var semanticPath = outputPath.EndsWith(animationsSuffix, StringComparison.OrdinalIgnoreCase)
                    ? outputPath.Substring(0, outputPath.Length - animationsSuffix.Length) + ".rsc8-boneid-semantic-probe.json"
                    : outputPath + ".rsc8-boneid-semantic-probe.json";

                var tagMap = sourceSkeleton.Bones
                    .Where(x => x != null && x.Tag != 0)
                    .GroupBy(x => x.Tag)
                    .ToDictionary(x => x.Key, x => x.First());

                var refs = report.AuthoritativeGaitMegaCanonicalMappings
                    .Where(x => x != null)
                    .SelectMany(x => x.AnimationHashes ?? new List<string>())
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var entries = new List<Rdr2AnimationEntry>();
                foreach (var reference in refs)
                {
                    var normalized = NormalizeAnimationLeaf(reference);
                    var entry = report.AnimationEntries
                        .Where(x => x?.RuntimeAnimation != null &&
                            report.AuthoritativeGaitMegaPaths.Contains(
                                x.SourcePath,
                                StringComparer.OrdinalIgnoreCase) &&
                            string.Equals(
                                NormalizeAnimationLeaf(x.Name),
                                normalized,
                                StringComparison.OrdinalIgnoreCase))
                        .OrderByDescending(x => x.MatchedSkeletonTags)
                        .ThenBy(x => x.MissingSkeletonTags)
                        .ThenByDescending(x => x.Tracks)
                        .FirstOrDefault();
                    if (entry != null) entries.Add(entry);
                }

                var observations = new List<Rsc8BoneIdObservation>();
                foreach (var entry in entries)
                {
                    var ids = entry.RuntimeAnimation?.BoneIds.Items;
                    if (ids == null) continue;
                    for (var i = 0; i < ids.Length; i++)
                    {
                        var id = ids[i];
                        if (id.BoneId == 0 || tagMap.ContainsKey(id.BoneId)) continue;
                        observations.Add(new Rsc8BoneIdObservation
                        {
                            Animation = entry.Name,
                            Signature = entry.Signature,
                            TrackIndex = i,
                            BoneId = id.BoneId,
                            TypeId = id.TypeId,
                            TrackId = id.TrackId,
                        });
                    }
                }

                var unresolved = observations
                    .Select(x => x.BoneId)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList();
                var unresolvedSet = unresolved.ToHashSet();

                var usages = observations
                    .GroupBy(x => x.BoneId)
                    .OrderBy(x => x.Key)
                    .Select(g => new
                    {
                        BoneId = $"0x{g.Key:X4}",
                        Occurrences = g.Count(),
                        Animations = g.Select(x => x.Animation)
                            .Where(x => !string.IsNullOrWhiteSpace(x))
                            .Distinct(StringComparer.OrdinalIgnoreCase)
                            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                            .ToList(),
                        Signatures = g.Select(x => x.Signature)
                            .Distinct()
                            .OrderBy(x => x)
                            .Select(x => $"0x{x:X8}")
                            .ToList(),
                        TypeIds = g.GroupBy(x => x.TypeId)
                            .OrderBy(x => x.Key)
                            .ToDictionary(x => x.Key.ToString(CultureInfo.InvariantCulture), x => x.Count()),
                        TrackIds = g.GroupBy(x => x.TrackId)
                            .OrderBy(x => x.Key)
                            .ToDictionary(x => x.Key.ToString(CultureInfo.InvariantCulture), x => x.Count()),
                        TrackIndexSample = g.Select(x => x.TrackIndex).Distinct().OrderBy(x => x).Take(12).ToList(),
                    })
                    .Cast<object>()
                    .ToList();

                var ranges = new List<object>();
                if (unresolved.Count > 0)
                {
                    var start = unresolved[0];
                    var previous = unresolved[0];
                    for (var i = 1; i <= unresolved.Count; i++)
                    {
                        var flush = i == unresolved.Count || unresolved[i] != previous + 1;
                        if (flush)
                        {
                            var end = previous;
                            ranges.Add(new
                            {
                                Start = $"0x{start:X4}",
                                End = $"0x{end:X4}",
                                Count = end - start + 1,
                            });
                            if (i < unresolved.Count) start = unresolved[i];
                        }
                        if (i < unresolved.Count) previous = unresolved[i];
                    }
                }

                ushort ByteSwap(ushort value) =>
                    (ushort)(((value & 0x00FF) << 8) | ((value & 0xFF00) >> 8));

                var byteSwapMatches = unresolved
                    .Where(x => tagMap.ContainsKey(ByteSwap(x)))
                    .Select(x => new
                    {
                        BoneId = $"0x{x:X4}",
                        CandidateTag = $"0x{ByteSwap(x):X4}",
                        Bone = tagMap[ByteSwap(x)].Name,
                        SourceIndex = tagMap[ByteSwap(x)].Index,
                    })
                    .Cast<object>()
                    .ToList();

                var clearHighMatches = unresolved
                    .Where(x => tagMap.ContainsKey((ushort)(x & 0x7FFF)))
                    .Select(x => new
                    {
                        BoneId = $"0x{x:X4}",
                        CandidateTag = $"0x{(ushort)(x & 0x7FFF):X4}",
                        Bone = tagMap[(ushort)(x & 0x7FFF)].Name,
                        SourceIndex = tagMap[(ushort)(x & 0x7FFF)].Index,
                    })
                    .Cast<object>()
                    .ToList();

                var byteSwapClearMatches = unresolved
                    .Select(x => new { BoneId = x, Candidate = (ushort)(ByteSwap(x) & 0x7FFF) })
                    .Where(x => tagMap.ContainsKey(x.Candidate))
                    .Select(x => new
                    {
                        BoneId = $"0x{x.BoneId:X4}",
                        CandidateTag = $"0x{x.Candidate:X4}",
                        Bone = tagMap[x.Candidate].Name,
                        SourceIndex = tagMap[x.Candidate].Index,
                    })
                    .Cast<object>()
                    .ToList();

                var signatureProfiles = entries
                    .GroupBy(x => x.Signature)
                    .OrderBy(x => x.Key)
                    .Select(g =>
                    {
                        var ids = g.SelectMany(x => x.RuntimeAnimation?.BoneIds.Items ?? Array.Empty<Rsc8AnimBoneId>())
                            .Where(x => x.BoneId != 0)
                            .Select(x => x.BoneId)
                            .Distinct()
                            .ToList();
                        var missing = ids.Where(x => !tagMap.ContainsKey(x)).OrderBy(x => x).ToList();
                        return (object)new
                        {
                            Signature = $"0x{g.Key:X8}",
                            Animations = g.Select(x => x.Name).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList(),
                            Tracks = g.Select(x => x.Tracks).Distinct().OrderBy(x => x).ToList(),
                            UniqueBoneIds = ids.Count,
                            DirectTagIds = ids.Count(x => tagMap.ContainsKey(x)),
                            UnresolvedIds = missing.Count,
                            UnresolvedSample = missing.Take(24).Select(x => $"0x{x:X4}").ToList(),
                        };
                    })
                    .ToList();

                List<object> DescribeMembers(object value)
                {
                    var result = new List<object>();
                    if (value == null) return result;
                    var type = value.GetType();
                    var flags = BindingFlags.Instance | BindingFlags.Public;

                    string Summary(object raw)
                    {
                        if (raw == null) return "null";
                        if (raw is string str) return str.Length <= 160 ? str : str.Substring(0, 160);
                        var rt = raw.GetType();
                        if (rt.IsPrimitive || raw is decimal || raw is Enum)
                            return Convert.ToString(raw, CultureInfo.InvariantCulture);
                        if (raw is Array array) return $"{rt.GetElementType()?.FullName ?? "?"}[{array.Length:N0}]";
                        if (raw is ICollection collection) return $"{rt.FullName ?? rt.Name} Count={collection.Count:N0}";
                        return rt.FullName ?? rt.Name;
                    }

                    foreach (var property in type.GetProperties(flags).OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
                    {
                        if (!property.CanRead || property.GetIndexParameters().Length != 0) continue;
                        object raw = null;
                        string error = null;
                        try { raw = property.GetValue(value); } catch (Exception ex) { error = ex.GetType().Name; }
                        result.Add(new
                        {
                            Kind = "property",
                            property.Name,
                            Type = property.PropertyType.FullName ?? property.PropertyType.Name,
                            Value = error ?? Summary(raw),
                        });
                    }
                    foreach (var field in type.GetFields(flags).OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
                    {
                        object raw = null;
                        string error = null;
                        try { raw = field.GetValue(value); } catch (Exception ex) { error = ex.GetType().Name; }
                        result.Add(new
                        {
                            Kind = "field",
                            field.Name,
                            Type = field.FieldType.FullName ?? field.FieldType.Name,
                            Value = error ?? Summary(raw),
                        });
                    }
                    return result.Take(160).ToList();
                }

                var runtimeHits = new List<object>();
                var runtimeVisited = new HashSet<object>(ReferenceObjectComparer.Instance);
                var runtimeNodes = 0;

                bool IsHeavyMember(string name) =>
                    name.Equals("Animations", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("Sequences", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("Tracks", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("Channels", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("BoneIds", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("Bones", StringComparison.OrdinalIgnoreCase);

                bool RelevantRuntimeMember(string name, Type type)
                {
                    name ??= string.Empty;
                    return name.IndexOf("bone", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           name.IndexOf("tag", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           name.IndexOf("skeleton", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           name.IndexOf("rig", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           name.IndexOf("map", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           name.IndexOf("id", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           name.IndexOf("hash", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           name.IndexOf("index", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           name.IndexOf("item", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           name.IndexOf("value", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           type == typeof(ushort) || type == typeof(short) ||
                           type == typeof(uint) || type == typeof(int) ||
                           typeof(IEnumerable).IsAssignableFrom(type);
                }

                void WalkRuntime(object value, string path, int depth)
                {
                    if (value == null || depth > 5 || runtimeNodes >= 60000 || runtimeHits.Count >= 500) return;
                    runtimeNodes++;
                    var type = value.GetType();

                    if (value is ushort us)
                    {
                        if (unresolvedSet.Contains(us)) runtimeHits.Add(new { Path = path, Type = type.FullName, Value = $"0x{us:X4}" });
                        return;
                    }
                    if (value is short ss)
                    {
                        var uss = unchecked((ushort)ss);
                        if (unresolvedSet.Contains(uss)) runtimeHits.Add(new { Path = path, Type = type.FullName, Value = $"0x{uss:X4}" });
                        return;
                    }
                    if (value is uint ui && ui <= ushort.MaxValue)
                    {
                        var usi = (ushort)ui;
                        if (unresolvedSet.Contains(usi)) runtimeHits.Add(new { Path = path, Type = type.FullName, Value = $"0x{usi:X4}" });
                        return;
                    }
                    if (value is int ii && ii >= 0 && ii <= ushort.MaxValue)
                    {
                        var usi = (ushort)ii;
                        if (unresolvedSet.Contains(usi)) runtimeHits.Add(new { Path = path, Type = type.FullName, Value = $"0x{usi:X4}" });
                        return;
                    }
                    if (value is string || type.IsPrimitive || value is decimal || value is Enum || value is byte[]) return;
                    if (!type.IsValueType && !runtimeVisited.Add(value)) return;

                    if (value is IDictionary dictionary)
                    {
                        var i = 0;
                        foreach (DictionaryEntry pair in dictionary)
                        {
                            if (i >= 1024 || runtimeNodes >= 60000 || runtimeHits.Count >= 500) break;
                            WalkRuntime(pair.Key, path + $".key[{i}]", depth + 1);
                            WalkRuntime(pair.Value, path + $".value[{i}]", depth + 1);
                            i++;
                        }
                        return;
                    }
                    if (value is IEnumerable enumerable && value is not string)
                    {
                        var i = 0;
                        foreach (var child in enumerable)
                        {
                            if (i >= 2048 || runtimeNodes >= 60000 || runtimeHits.Count >= 500) break;
                            WalkRuntime(child, path + $"[{i}]", depth + 1);
                            i++;
                        }
                        return;
                    }

                    var flags = BindingFlags.Instance | BindingFlags.Public;
                    foreach (var property in type.GetProperties(flags))
                    {
                        if (!property.CanRead || property.GetIndexParameters().Length != 0) continue;
                        if (IsHeavyMember(property.Name) || !RelevantRuntimeMember(property.Name, property.PropertyType)) continue;
                        try { WalkRuntime(property.GetValue(value), path + "." + property.Name, depth + 1); } catch { }
                    }
                    foreach (var field in type.GetFields(flags))
                    {
                        if (IsHeavyMember(field.Name) || !RelevantRuntimeMember(field.Name, field.FieldType)) continue;
                        try { WalkRuntime(field.GetValue(value), path + "." + field.Name, depth + 1); } catch { }
                    }
                }

                // Inspect one representative authoritative animation/dictionary plus the actual MetaPed runtime
                // skeleton/piece, while intentionally excluding the known BoneIds arrays themselves.
                var representative = entries.FirstOrDefault();
                object representativeBoneId = null;
                var representativeIds = representative?.RuntimeAnimation?.BoneIds.Items;
                if (representativeIds != null && representativeIds.Length > 0)
                    representativeBoneId = representativeIds[0];
                if (representative?.RuntimeAnimation != null)
                    WalkRuntime(representative.RuntimeAnimation, "runtime.anim", 0);
                if (representative?.RuntimeDictionary != null)
                    WalkRuntime(representative.RuntimeDictionary, "runtime.dictionary", 0);
                if (runtimeSkeleton != null)
                    WalkRuntime(runtimeSkeleton, "runtime.skeleton", 0);
                if (runtimePiece != null)
                    WalkRuntime(runtimePiece, "runtime.piece", 0);

                report.Rsc8BoneIdSemanticProbePath = semanticPath;
                report.Rsc8BoneIdSemanticUnresolvedIds = unresolved.Count;
                report.Rsc8BoneIdSemanticRanges = ranges.Count;
                report.Rsc8BoneIdSemanticSignatures = signatureProfiles.Count;
                report.Rsc8BoneIdSemanticRuntimeHits = runtimeHits.Count;
                report.Rsc8BoneIdSemanticByteSwapTagMatches = byteSwapMatches.Count;
                report.Rsc8BoneIdSemanticClearHighBitTagMatches = clearHighMatches.Count;
                report.Rsc8BoneIdSemanticByteSwapClearHighBitTagMatches = byteSwapClearMatches.Count;

                var probe = new
                {
                    Format = "CTB-RSC8-BONEID-SEMANTIC-PROBE-v1",
                    report.PedName,
                    SourceSkeletonBones = sourceSkeleton.Bones.Count,
                    SourceSkeletonUniqueNonZeroTags = tagMap.Count,
                    UnresolvedBoneIds = unresolved.Select(x => $"0x{x:X4}").ToList(),
                    Ranges = ranges,
                    Usage = usages,
                    SignatureProfiles = signatureProfiles,
                    TransformDiagnostics = new
                    {
                        ByteSwap16TagMatches = byteSwapMatches,
                        ClearHighBitTagMatches = clearHighMatches,
                        ByteSwapThenClearHighBitTagMatches = byteSwapClearMatches,
                    },
                    RuntimeTypes = new
                    {
                        BoneId = representativeBoneId?.GetType().FullName,
                        Animation = representative?.RuntimeAnimation?.GetType().FullName,
                        AnimationDictionary = representative?.RuntimeDictionary?.GetType().FullName,
                        RuntimeSkeleton = runtimeSkeleton?.GetType().FullName,
                        RuntimePiece = runtimePiece?.GetType().FullName,
                    },
                    RuntimeMemberInventory = new
                    {
                        BoneId = DescribeMembers(representativeBoneId),
                        Animation = DescribeMembers(representative?.RuntimeAnimation),
                        AnimationDictionary = DescribeMembers(representative?.RuntimeDictionary),
                        RuntimeSkeleton = DescribeMembers(runtimeSkeleton),
                        RuntimePiece = DescribeMembers(runtimePiece),
                    },
                    RuntimeSemanticHits = runtimeHits,
                    RuntimeNodesVisited = runtimeNodes,
                    Note = "Diagnostic only. No transform/index/runtime hit is promoted to a production mapping without independent evidence.",
                };

                File.WriteAllText(
                    semanticPath,
                    JsonSerializer.Serialize(
                        probe,
                        new JsonSerializerOptions { WriteIndented = true }));

                report.Rsc8BoneIdSemanticProbeWritten = true;

                log?.Invoke(
                    $"[RDR-ANIM] RSC8 BoneId semantic probe: unresolvedIds={unresolved.Count:N0}, ranges={ranges.Count:N0}, " +
                    $"signatures={signatureProfiles.Count:N0}, byteSwapTagHits={byteSwapMatches.Count:N0}, " +
                    $"clearHighBitHits={clearHighMatches.Count:N0}, byteSwapClearHighBitHits={byteSwapClearMatches.Count:N0}, " +
                    $"runtimeGraphHits={runtimeHits.Count:N0}, runtimeNodes={runtimeNodes:N0}, errors=0");

                foreach (var range in ranges.Take(16))
                    log?.Invoke($"[RDR-ANIM] rsc8-boneid-range {JsonSerializer.Serialize(range)}");

                foreach (var profile in signatureProfiles.Take(12))
                    log?.Invoke($"[RDR-ANIM] rsc8-boneid-signature {JsonSerializer.Serialize(profile)}");

                log?.Invoke($"[RDR-ANIM] RSC8 BONEID SEMANTIC REPORT: {semanticPath}");
            }
            catch (Exception ex)
            {
                report.Rsc8BoneIdSemanticProbeWritten = false;
                report.Rsc8BoneIdSemanticErrors++;
                report.Rsc8BoneIdSemanticError = ex.Message;
                log?.Invoke($"[RDR-ANIM] RSC8 BONEID SEMANTIC ERROR: {ex.GetType().Name}: {ex.Message}");
            }
        }



        private static void WriteRsc8SeedBonesMapProbe(
            Rdr2AnimationDiscoveryReport report,
            SkeletonIR sourceSkeleton,
            SkeletonIR seedSourceSkeleton,
            Rsc8Skeleton seedRuntimeSkeleton,
            Action<string> log)
        {
            if (report == null ||
                sourceSkeleton == null ||
                !report.AuthoritativeGaitMegaAuthoritative ||
                !report.Rsc7TrackMapWritten ||
                report.Rsc7TrackMapUnresolvedBoneIds <= 0)
                return;

            try
            {
                var outputPath = report.OutputPath;
                if (string.IsNullOrWhiteSpace(outputPath))
                    throw new InvalidOperationException("Animation report output path is empty.");

                const string animationsSuffix = ".animations.json";
                var probePath = outputPath.EndsWith(animationsSuffix, StringComparison.OrdinalIgnoreCase)
                    ? outputPath.Substring(0, outputPath.Length - animationsSuffix.Length) + ".rsc8-seed-bonesmap-probe.json"
                    : outputPath + ".rsc8-seed-bonesmap-probe.json";

                var compositeByTag = sourceSkeleton.Bones
                    .Where(x => x != null && x.Tag != 0)
                    .GroupBy(x => x.Tag)
                    .ToDictionary(x => x.Key, x => x.ToList());

                var compositeByName = sourceSkeleton.Bones
                    .Where(x => x != null && !string.IsNullOrWhiteSpace(x.Name))
                    .GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(x => x.Key, x => x.ToList(), StringComparer.OrdinalIgnoreCase);

                var canonicalRefs = report.AuthoritativeGaitMegaCanonicalMappings
                    .Where(x => x != null)
                    .SelectMany(x => x.AnimationHashes ?? new List<string>())
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var canonicalEntries = new List<Rdr2AnimationEntry>();
                foreach (var reference in canonicalRefs)
                {
                    var normalized = NormalizeAnimationLeaf(reference);
                    var entry = report.AnimationEntries
                        .Where(x => x?.RuntimeAnimation != null &&
                            report.AuthoritativeGaitMegaPaths.Contains(
                                x.SourcePath,
                                StringComparer.OrdinalIgnoreCase) &&
                            string.Equals(
                                NormalizeAnimationLeaf(x.Name),
                                normalized,
                                StringComparison.OrdinalIgnoreCase))
                        .OrderByDescending(x => x.MatchedSkeletonTags)
                        .ThenBy(x => x.MissingSkeletonTags)
                        .ThenByDescending(x => x.Tracks)
                        .FirstOrDefault();

                    if (entry != null)
                        canonicalEntries.Add(entry);
                }

                var canonicalIds = canonicalEntries
                    .SelectMany(x => x.RuntimeAnimation?.BoneIds.Items ?? Array.Empty<Rsc8AnimBoneId>())
                    .Where(x => x.BoneId != 0)
                    .Select(x => x.BoneId)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList();

                var currentTagMap = sourceSkeleton.Bones
                    .Where(x => x != null && x.Tag != 0)
                    .GroupBy(x => x.Tag)
                    .ToDictionary(x => x.Key, x => x.First());

                var priorUnresolved = canonicalIds
                    .Where(x => !currentTagMap.ContainsKey(x))
                    .OrderBy(x => x)
                    .ToList();
                var priorUnresolvedSet = priorUnresolved.ToHashSet();

                var nativeMap = seedRuntimeSkeleton?.BonesMap;
                var nativeEntries = new List<object>();
                var resolutions = new List<object>();
                var nativeKeys = new HashSet<ushort>();
                var keyEqualsTag = 0;
                var priorUnresolvedHits = 0;
                var linkedPriorUnresolvedHits = 0;
                var ambiguousLinks = 0;
                var unlinkedNativeHits = 0;

                BoneIR ResolveCompositeBone(
                    Rsc8SkeletonBone nativeBone,
                    out string method,
                    out int candidateCount)
                {
                    method = null;
                    candidateCount = 0;
                    if (nativeBone == null) return null;

                    if (nativeBone.Tag != 0 &&
                        compositeByTag.TryGetValue(nativeBone.Tag, out var byTag))
                    {
                        candidateCount = byTag.Count;
                        if (byTag.Count == 1)
                        {
                            method = "native-bone-tag";
                            return byTag[0];
                        }

                        var tagAndName = byTag
                            .Where(x => string.Equals(
                                x.Name,
                                nativeBone.Name,
                                StringComparison.OrdinalIgnoreCase))
                            .ToList();
                        if (tagAndName.Count == 1)
                        {
                            candidateCount = 1;
                            method = "native-bone-tag+name";
                            return tagAndName[0];
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(nativeBone.Name) &&
                        compositeByName.TryGetValue(nativeBone.Name, out var byName))
                    {
                        candidateCount = byName.Count;
                        if (byName.Count == 1)
                        {
                            method = "native-bone-name";
                            return byName[0];
                        }
                    }

                    return null;
                }

                if (nativeMap != null)
                {
                    foreach (var pair in nativeMap.OrderBy(x => x.Key))
                    {
                        var key = pair.Key;
                        var bone = pair.Value;
                        nativeKeys.Add(key);

                        if (bone != null && key == bone.Tag)
                            keyEqualsTag++;

                        var compositeBone = ResolveCompositeBone(
                            bone,
                            out var linkMethod,
                            out var linkCandidates);

                        nativeEntries.Add(new
                        {
                            Key = $"0x{key:X4}",
                            IsCanonicalAnimationId = canonicalIds.Contains(key),
                            WasPriorUnresolved = priorUnresolvedSet.Contains(key),
                            NativeBoneIndex = bone?.Index,
                            NativeBoneTag = bone != null ? $"0x{bone.Tag:X4}" : null,
                            NativeBoneName = bone?.Name,
                            NativeParentIndex = bone?.ParentIndex,
                            KeyEqualsNativeTag = bone != null && key == bone.Tag,
                            CompositeLinked = compositeBone != null,
                            CompositeLinkMethod = linkMethod,
                            CompositeLinkCandidates = linkCandidates,
                            CompositeSourceIndex = compositeBone?.Index,
                            CompositeBoneTag = compositeBone != null ? $"0x{compositeBone.Tag:X4}" : null,
                            CompositeBoneName = compositeBone?.Name,
                        });
                    }
                }

                foreach (var id in canonicalIds)
                {
                    if (currentTagMap.TryGetValue(id, out var direct))
                    {
                        resolutions.Add(new
                        {
                            BoneId = $"0x{id:X4}",
                            Resolution = "composite-source-tag",
                            NativeMapHit = nativeKeys.Contains(id),
                            NativeBoneIndex = (int?)null,
                            NativeBoneTag = (string)null,
                            NativeBoneName = (string)null,
                            CompositeSourceIndex = direct.Index,
                            CompositeBoneTag = $"0x{direct.Tag:X4}",
                            CompositeBoneName = direct.Name,
                            CompositeLinkMethod = "direct-tag",
                            CompositeLinkCandidates = 1,
                        });
                        continue;
                    }

                    if (nativeMap != null &&
                        nativeMap.TryGetValue(id, out var nativeBone))
                    {
                        priorUnresolvedHits++;

                        var compositeBone = ResolveCompositeBone(
                            nativeBone,
                            out var linkMethod,
                            out var linkCandidates);

                        if (compositeBone != null)
                            linkedPriorUnresolvedHits++;
                        else if (linkCandidates > 1)
                            ambiguousLinks++;
                        else
                            unlinkedNativeHits++;

                        resolutions.Add(new
                        {
                            BoneId = $"0x{id:X4}",
                            Resolution = compositeBone != null
                                ? "seed-native-bonesmap"
                                : (linkCandidates > 1 ? "seed-native-bonesmap-ambiguous" : "seed-native-bonesmap-unlinked"),
                            NativeMapHit = true,
                            NativeBoneIndex = nativeBone?.Index,
                            NativeBoneTag = nativeBone != null ? $"0x{nativeBone.Tag:X4}" : null,
                            NativeBoneName = nativeBone?.Name,
                            CompositeSourceIndex = compositeBone?.Index,
                            CompositeBoneTag = compositeBone != null ? $"0x{compositeBone.Tag:X4}" : null,
                            CompositeBoneName = compositeBone?.Name,
                            CompositeLinkMethod = linkMethod,
                            CompositeLinkCandidates = linkCandidates,
                        });
                        continue;
                    }

                    resolutions.Add(new
                    {
                        BoneId = $"0x{id:X4}",
                        Resolution = "unresolved",
                        NativeMapHit = false,
                        NativeBoneIndex = (int?)null,
                        NativeBoneTag = (string)null,
                        NativeBoneName = (string)null,
                        CompositeSourceIndex = (int?)null,
                        CompositeBoneTag = (string)null,
                        CompositeBoneName = (string)null,
                        CompositeLinkMethod = (string)null,
                        CompositeLinkCandidates = 0,
                    });
                }

                var remaining = priorUnresolved
                    .Where(x => nativeMap == null || !nativeMap.ContainsKey(x))
                    .OrderBy(x => x)
                    .ToList();

                var seedMapKeysNotCanonical = nativeKeys
                    .Where(x => !canonicalIds.Contains(x))
                    .OrderBy(x => x)
                    .ToList();

                var canonicalNotSeedMap = canonicalIds
                    .Where(x => !nativeKeys.Contains(x))
                    .OrderBy(x => x)
                    .ToList();

                var seedIrTags = seedSourceSkeleton?.Bones?
                    .Where(x => x != null && x.Tag != 0)
                    .Select(x => x.Tag)
                    .Distinct()
                    .ToHashSet() ?? new HashSet<ushort>();

                report.Rsc8SeedBoneMapProbePath = probePath;
                report.Rsc8SeedBoneMapEntries = nativeMap?.Count ?? 0;
                report.Rsc8SeedBoneMapKeyEqualsTag = keyEqualsTag;
                report.Rsc8SeedBoneMapCanonicalIds = canonicalIds.Count;
                report.Rsc8SeedBoneMapPriorUnresolvedIds = priorUnresolved.Count;
                report.Rsc8SeedBoneMapPriorUnresolvedHits = priorUnresolvedHits;
                report.Rsc8SeedBoneMapLinkedPriorUnresolvedHits = linkedPriorUnresolvedHits;
                report.Rsc8SeedBoneMapRemainingUnresolvedIds = remaining.Count;
                report.Rsc8SeedBoneMapAmbiguousLinks = ambiguousLinks;
                report.Rsc8SeedBoneMapUnlinkedHits = unlinkedNativeHits;
                report.Rsc8SeedBoneMapErrors = 0;
                report.Rsc8SeedBoneMapProofComplete =
                    priorUnresolved.Count > 0 &&
                    priorUnresolvedHits == priorUnresolved.Count &&
                    linkedPriorUnresolvedHits == priorUnresolved.Count &&
                    ambiguousLinks == 0 &&
                    unlinkedNativeHits == 0 &&
                    remaining.Count == 0;

                var probe = new
                {
                    Format = "CTB-RSC8-SEED-BONESMAP-PROBE-v1",
                    report.PedName,
                    CompositeSkeletonBones = sourceSkeleton.Bones.Count,
                    SeedIrBones = seedSourceSkeleton?.Bones?.Count ?? 0,
                    SeedRuntimeBones = seedRuntimeSkeleton?.Bones?.Length ?? 0,
                    SeedBonesMapEntries = nativeMap?.Count ?? 0,
                    SeedBonesMapKeyEqualsNativeTag = keyEqualsTag,
                    CanonicalUniqueNonZeroBoneIds = canonicalIds.Count,
                    CompositeDirectTagIds = canonicalIds.Count(x => currentTagMap.ContainsKey(x)),
                    PriorUnresolvedIds = priorUnresolved.Count,
                    SeedBonesMapHitsAmongPriorUnresolved = priorUnresolvedHits,
                    SeedBonesMapLinkedHitsAmongPriorUnresolved = linkedPriorUnresolvedHits,
                    RemainingUnresolvedIds = remaining.Count,
                    AmbiguousCompositeLinks = ambiguousLinks,
                    UnlinkedNativeHits = unlinkedNativeHits,
                    SeedIrUniqueNonZeroTags = seedIrTags.Count,
                    CanonicalVsSeedMapCardinalityDelta = canonicalIds.Count - (nativeMap?.Count ?? 0),
                    ProofComplete = report.Rsc8SeedBoneMapProofComplete,
                    PriorUnresolvedBoneIds = priorUnresolved.Select(x => $"0x{x:X4}").ToList(),
                    RemainingUnresolvedBoneIds = remaining.Select(x => $"0x{x:X4}").ToList(),
                    CanonicalIdsNotInSeedBonesMap = canonicalNotSeedMap.Select(x => $"0x{x:X4}").ToList(),
                    SeedBonesMapKeysNotCanonical = seedMapKeysNotCanonical.Select(x => $"0x{x:X4}").ToList(),
                    NativeMapEntries = nativeEntries,
                    CanonicalResolutions = resolutions,
                    Note = "Exact seed RSC8 BonesMap evidence only. A native map hit is linked to the 311-bone composite by the native bone's exact tag/name; production gating is intentionally unchanged in v0.7.30.",
                };

                File.WriteAllText(
                    probePath,
                    JsonSerializer.Serialize(
                        probe,
                        new JsonSerializerOptions { WriteIndented = true }));

                report.Rsc8SeedBoneMapProbeWritten = true;

                log?.Invoke(
                    $"[RDR-ANIM] RSC8 seed BonesMap probe: seedIrBones={seedSourceSkeleton?.Bones?.Count ?? 0:N0}, " +
                    $"seedRuntimeBones={seedRuntimeSkeleton?.Bones?.Length ?? 0:N0}, mapEntries={nativeMap?.Count ?? 0:N0}, " +
                    $"keyEqTag={keyEqualsTag:N0}, canonicalIds={canonicalIds.Count:N0}, priorUnresolved={priorUnresolved.Count:N0}, " +
                    $"nativeHits={priorUnresolvedHits:N0}, linkedHits={linkedPriorUnresolvedHits:N0}, " +
                    $"remaining={remaining.Count:N0}, ambiguous={ambiguousLinks:N0}, unlinked={unlinkedNativeHits:N0}, " +
                    $"proofComplete={(report.Rsc8SeedBoneMapProofComplete ? "YES" : "NO")}, errors=0");

                if (remaining.Count > 0)
                {
                    log?.Invoke(
                        "[RDR-ANIM] rsc8-seed-bonesmap-remaining: " +
                        string.Join(",", remaining.Take(32).Select(x => $"0x{x:X4}")) +
                        (remaining.Count > 32 ? ",..." : string.Empty));
                }

                if (canonicalNotSeedMap.Count > 0)
                {
                    log?.Invoke(
                        "[RDR-ANIM] rsc8-seed-bonesmap-canonical-not-in-map: " +
                        string.Join(",", canonicalNotSeedMap.Take(32).Select(x => $"0x{x:X4}")) +
                        (canonicalNotSeedMap.Count > 32 ? ",..." : string.Empty));
                }

                log?.Invoke($"[RDR-ANIM] RSC8 SEED BONESMAP REPORT: {probePath}");
            }
            catch (Exception ex)
            {
                report.Rsc8SeedBoneMapProbeWritten = false;
                report.Rsc8SeedBoneMapErrors++;
                report.Rsc8SeedBoneMapError = ex.Message;
                log?.Invoke($"[RDR-ANIM] RSC8 SEED BONESMAP ERROR: {ex.GetType().Name}: {ex.Message}");
            }
        }



        private static void WriteRsc8SkeletonMappingNamespaceProbe(
            Rdr2AnimationDiscoveryReport report,
            SkeletonIR sourceSkeleton,
            Rsc8Skeleton runtimeSkeleton,
            Rsc8Skeleton seedRuntimeSkeleton,
            Action<string> log)
        {
            if (report == null ||
                sourceSkeleton == null ||
                !report.AuthoritativeGaitMegaAuthoritative ||
                !report.Rsc7TrackMapWritten ||
                report.Rsc7TrackMapUnresolvedBoneIds <= 0)
                return;

            try
            {
                var outputPath = report.OutputPath;
                if (string.IsNullOrWhiteSpace(outputPath))
                    throw new InvalidOperationException("Animation report output path is empty.");

                const string animationsSuffix = ".animations.json";
                var probePath = outputPath.EndsWith(animationsSuffix, StringComparison.OrdinalIgnoreCase)
                    ? outputPath.Substring(0, outputPath.Length - animationsSuffix.Length) + ".rsc8-mapping-namespace-probe.json"
                    : outputPath + ".rsc8-mapping-namespace-probe.json";

                var currentTagMap = sourceSkeleton.Bones
                    .Where(x => x != null && x.Tag != 0)
                    .GroupBy(x => x.Tag)
                    .ToDictionary(x => x.Key, x => x.First());

                var canonicalRefs = report.AuthoritativeGaitMegaCanonicalMappings
                    .Where(x => x != null)
                    .SelectMany(x => x.AnimationHashes ?? new List<string>())
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var canonicalEntries = new List<Rdr2AnimationEntry>();
                foreach (var reference in canonicalRefs)
                {
                    var normalized = NormalizeAnimationLeaf(reference);
                    var entry = report.AnimationEntries
                        .Where(x => x?.RuntimeAnimation != null &&
                            report.AuthoritativeGaitMegaPaths.Contains(
                                x.SourcePath,
                                StringComparer.OrdinalIgnoreCase) &&
                            string.Equals(
                                NormalizeAnimationLeaf(x.Name),
                                normalized,
                                StringComparison.OrdinalIgnoreCase))
                        .OrderByDescending(x => x.Tracks)
                        .ThenByDescending(x => x.MatchedSkeletonTags)
                        .FirstOrDefault();
                    if (entry != null) canonicalEntries.Add(entry);
                }

                var canonicalIds = canonicalEntries
                    .SelectMany(x => x.RuntimeAnimation?.BoneIds.Items ?? Array.Empty<Rsc8AnimBoneId>())
                    .Where(x => x.BoneId != 0)
                    .Select(x => x.BoneId)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList();

                var unresolved = canonicalIds
                    .Where(x => !currentTagMap.ContainsKey(x))
                    .OrderBy(x => x)
                    .ToList();
                var unresolvedSet = unresolved.ToHashSet();

                // The largest canonical body-layout signature is expected to carry the complete
                // one-rotation-track-per-seed-bone namespace. Prove that cardinality explicitly.
                var bodyEntry = canonicalEntries
                    .Where(x => x.RuntimeAnimation?.BoneIds.Items != null)
                    .OrderByDescending(x => x.RuntimeAnimation.BoneIds.Items.Length)
                    .ThenByDescending(x => x.Tracks)
                    .FirstOrDefault();

                var rotationIds = bodyEntry?.RuntimeAnimation?.BoneIds.Items?.Where(x => x.TypeId == 1 && x.TrackId == 1)
                    .Select(x => x.BoneId)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList() ?? new List<ushort>();

                var seedKeys = (seedRuntimeSkeleton?.BonesMap?.Keys ?? Enumerable.Empty<ushort>())
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList();

                var rotationSet = rotationIds.ToHashSet();
                var seedSet = seedKeys.ToHashSet();
                var rotationSeedIntersection = rotationSet.Intersect(seedSet).OrderBy(x => x).ToList();
                var rotationOnly = rotationSet.Except(seedSet).OrderBy(x => x).ToList();
                var seedOnly = seedSet.Except(rotationSet).OrderBy(x => x).ToList();

                var roots = new List<(string Name, object Value)>
                {
                    ("seed.mappingBlock", seedRuntimeSkeleton?.MappingBlock),
                    ("seed.boneTags", seedRuntimeSkeleton?.BoneTags),
                    ("composite.mappingBlock", runtimeSkeleton?.MappingBlock),
                    ("composite.boneTags", runtimeSkeleton?.BoneTags),
                };

                var scalarHits = new List<object>();
                var rawByteHits = new List<object>();
                var rootReports = new List<object>();
                var allHitIds = new HashSet<ushort>();
                var visited = new HashSet<object>(ReferenceObjectComparer.Instance);
                var totalNodes = 0;
                var totalScalar16 = 0;
                var reflectionErrors = 0;

                bool IsSimple(Type type) =>
                    type.IsPrimitive || type.IsEnum ||
                    type == typeof(string) || type == typeof(decimal) ||
                    type == typeof(DateTime) || type == typeof(Guid);

                bool TryGet16(object value, out ushort result)
                {
                    result = 0;
                    if (value is ushort us) { result = us; return true; }
                    if (value is short ss) { result = unchecked((ushort)ss); return true; }
                    if (value is byte bb) { result = bb; return true; }
                    if (value is sbyte sb) { result = unchecked((ushort)sb); return true; }
                    if (value is uint ui && ui <= ushort.MaxValue) { result = (ushort)ui; return true; }
                    if (value is int ii && ii >= 0 && ii <= ushort.MaxValue) { result = (ushort)ii; return true; }
                    if (value is ulong ul && ul <= ushort.MaxValue) { result = (ushort)ul; return true; }
                    if (value is long ll && ll >= 0 && ll <= ushort.MaxValue) { result = (ushort)ll; return true; }
                    return false;
                }

                string Summarize(object value)
                {
                    if (value == null) return "null";
                    var type = value.GetType();
                    if (value is string str) return str.Length <= 160 ? str : str.Substring(0, 160);
                    if (TryGet16(value, out var small)) return $"0x{small:X4} ({Convert.ToString(value, CultureInfo.InvariantCulture)})";
                    if (type.IsPrimitive || value is decimal || value is Enum)
                        return Convert.ToString(value, CultureInfo.InvariantCulture);
                    if (value is Array array) return $"{type.GetElementType()?.FullName ?? "?"}[{array.Length:N0}]";
                    if (value is ICollection collection) return $"{type.FullName ?? type.Name} Count={collection.Count:N0}";
                    return type.FullName ?? type.Name;
                }

                List<object> Inventory(object value)
                {
                    var result = new List<object>();
                    if (value == null) return result;
                    var type = value.GetType();
                    var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

                    foreach (var property in type.GetProperties(flags).OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
                    {
                        if (!property.CanRead || property.GetIndexParameters().Length != 0) continue;
                        object raw = null;
                        string error = null;
                        try { raw = property.GetValue(value); } catch (Exception ex) { error = ex.GetType().Name; reflectionErrors++; }
                        result.Add(new
                        {
                            Kind = "property",
                            property.Name,
                            Type = property.PropertyType.FullName ?? property.PropertyType.Name,
                            Value = error ?? Summarize(raw),
                        });
                    }
                    foreach (var field in type.GetFields(flags).OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
                    {
                        object raw = null;
                        string error = null;
                        try { raw = field.GetValue(value); } catch (Exception ex) { error = ex.GetType().Name; reflectionErrors++; }
                        result.Add(new
                        {
                            Kind = "field",
                            field.Name,
                            Type = field.FieldType.FullName ?? field.FieldType.Name,
                            Value = error ?? Summarize(raw),
                        });
                    }
                    return result.Take(256).ToList();
                }

                void ScanBytes(byte[] bytes, string path)
                {
                    if (bytes == null || bytes.Length < 2) return;
                    var max = Math.Min(bytes.Length - 1, 1024 * 1024);
                    for (var i = 0; i < max; i++)
                    {
                        var le = (ushort)(bytes[i] | (bytes[i + 1] << 8));
                        var be = (ushort)((bytes[i] << 8) | bytes[i + 1]);
                        if (unresolvedSet.Contains(le))
                        {
                            allHitIds.Add(le);
                            if (rawByteHits.Count < 2000)
                                rawByteHits.Add(new { Path = path, Offset = i, Encoding = "LE16", Value = $"0x{le:X4}" });
                        }
                        if (be != le && unresolvedSet.Contains(be))
                        {
                            allHitIds.Add(be);
                            if (rawByteHits.Count < 2000)
                                rawByteHits.Add(new { Path = path, Offset = i, Encoding = "BE16", Value = $"0x{be:X4}" });
                        }
                    }
                }

                void Walk(object value, string path, int depth)
                {
                    if (value == null || depth > 10 || totalNodes >= 200000) return;
                    totalNodes++;

                    if (TryGet16(value, out var scalar))
                    {
                        totalScalar16++;
                        if (unresolvedSet.Contains(scalar))
                        {
                            allHitIds.Add(scalar);
                            if (scalarHits.Count < 4000)
                                scalarHits.Add(new
                                {
                                    Path = path,
                                    Type = value.GetType().FullName,
                                    Value = $"0x{scalar:X4}",
                                    RotationNamespace = rotationSet.Contains(scalar),
                                    SeedNativeTag = seedSet.Contains(scalar),
                                });
                        }
                        return;
                    }

                    if (value is byte[] bytes)
                    {
                        ScanBytes(bytes, path);
                        return;
                    }

                    var type = value.GetType();
                    if (IsSimple(type)) return;
                    if (!type.IsValueType && !visited.Add(value)) return;

                    if (value is IDictionary dictionary)
                    {
                        var i = 0;
                        foreach (DictionaryEntry pair in dictionary)
                        {
                            if (i >= 4096 || totalNodes >= 200000) break;
                            Walk(pair.Key, path + $".key[{i}]", depth + 1);
                            Walk(pair.Value, path + $".value[{i}]", depth + 1);
                            i++;
                        }
                        return;
                    }

                    if (value is IEnumerable enumerable && value is not string)
                    {
                        var i = 0;
                        foreach (var child in enumerable)
                        {
                            if (i >= 8192 || totalNodes >= 200000) break;
                            Walk(child, path + $"[{i}]", depth + 1);
                            i++;
                        }
                        return;
                    }

                    var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                    foreach (var property in type.GetProperties(flags))
                    {
                        if (!property.CanRead || property.GetIndexParameters().Length != 0) continue;
                        try { Walk(property.GetValue(value), path + "." + property.Name, depth + 1); }
                        catch { reflectionErrors++; }
                    }
                    foreach (var field in type.GetFields(flags))
                    {
                        try { Walk(field.GetValue(value), path + "." + field.Name, depth + 1); }
                        catch { reflectionErrors++; }
                    }
                }

                foreach (var root in roots)
                {
                    var beforeNodes = totalNodes;
                    var beforeScalarHits = scalarHits.Count;
                    var beforeRawHits = rawByteHits.Count;
                    Walk(root.Value, root.Name, 0);
                    rootReports.Add(new
                    {
                        root.Name,
                        Type = root.Value?.GetType().FullName,
                        NodesVisited = totalNodes - beforeNodes,
                        ScalarUnresolvedHits = scalarHits.Count - beforeScalarHits,
                        RawByteUnresolvedHits = rawByteHits.Count - beforeRawHits,
                        MemberInventory = Inventory(root.Value),
                    });
                }

                var hitIds = allHitIds.OrderBy(x => x).ToList();
                var missingFromMappingStructures = unresolved.Where(x => !allHitIds.Contains(x)).OrderBy(x => x).ToList();

                report.Rsc8MappingNamespaceProbePath = probePath;
                report.Rsc8MappingNamespaceProbeWritten = true;
                report.Rsc8MappingNamespaceRotationIds = rotationIds.Count;
                report.Rsc8MappingNamespaceSeedMapEntries = seedKeys.Count;
                report.Rsc8MappingNamespaceRotationSeedIntersection = rotationSeedIntersection.Count;
                report.Rsc8MappingNamespaceRotationOnlyIds = rotationOnly.Count;
                report.Rsc8MappingNamespaceSeedOnlyIds = seedOnly.Count;
                report.Rsc8MappingNamespaceUnresolvedValueHits = hitIds.Count;
                report.Rsc8MappingNamespaceRemainingIds = missingFromMappingStructures.Count;
                report.Rsc8MappingNamespaceNodesVisited = totalNodes;
                report.Rsc8MappingNamespaceReflectionErrors = reflectionErrors;
                report.Rsc8MappingNamespaceErrors = 0;

                var probe = new
                {
                    Format = "CTB-RSC8-MAPPING-NAMESPACE-PROBE-v1",
                    report.PedName,
                    CompositeSkeletonBones = sourceSkeleton.Bones.Count,
                    SeedRuntimeBones = seedRuntimeSkeleton?.Bones?.Length ?? 0,
                    CanonicalBodyAnimation = bodyEntry?.Name,
                    CanonicalBodySignature = bodyEntry != null ? $"0x{bodyEntry.Signature:X8}" : null,
                    CanonicalBodyTracks = bodyEntry?.Tracks ?? 0,
                    RotationTrackCriterion = "TypeId=1, TrackId=1",
                    RotationNamespace = new
                    {
                        RotationUniqueIds = rotationIds.Count,
                        SeedBonesMapEntries = seedKeys.Count,
                        CardinalityEqual = rotationIds.Count > 0 && rotationIds.Count == seedKeys.Count,
                        Intersection = rotationSeedIntersection.Count,
                        RotationOnly = rotationOnly.Count,
                        SeedOnly = seedOnly.Count,
                        RotationIds = rotationIds.Select(x => $"0x{x:X4}").ToList(),
                        SeedKeys = seedKeys.Select(x => $"0x{x:X4}").ToList(),
                        RotationOnlyIds = rotationOnly.Select(x => $"0x{x:X4}").ToList(),
                        SeedOnlyIds = seedOnly.Select(x => $"0x{x:X4}").ToList(),
                    },
                    PriorUnresolvedIds = unresolved.Select(x => $"0x{x:X4}").ToList(),
                    MappingStructureSearch = new
                    {
                        Roots = rootReports,
                        NodesVisited = totalNodes,
                        Scalar16ValuesVisited = totalScalar16,
                        ReflectionErrors = reflectionErrors,
                        UniqueUnresolvedIdsFound = hitIds.Count,
                        UniqueUnresolvedIdsMissing = missingFromMappingStructures.Count,
                        UnresolvedIdsFound = hitIds.Select(x => $"0x{x:X4}").ToList(),
                        UnresolvedIdsMissing = missingFromMappingStructures.Select(x => $"0x{x:X4}").ToList(),
                        ScalarHits = scalarHits,
                        RawByteHits = rawByteHits,
                    },
                    Note = "Diagnostic only. The 150-entry rotation namespace cardinality and MappingBlock/BoneTags contents are evidence; no positional or value heuristic is promoted to a production bone map in v0.7.31.",
                };

                File.WriteAllText(
                    probePath,
                    JsonSerializer.Serialize(
                        probe,
                        new JsonSerializerOptions { WriteIndented = true }));

                log?.Invoke(
                    $"[RDR-ANIM] RSC8 mapping namespace probe: bodySig={(bodyEntry != null ? $"0x{bodyEntry.Signature:X8}" : "-")}, " +
                    $"rotationIds={rotationIds.Count:N0}, seedMap={seedKeys.Count:N0}, intersect={rotationSeedIntersection.Count:N0}, " +
                    $"rotationOnly={rotationOnly.Count:N0}, seedOnly={seedOnly.Count:N0}, mappingStructHits={hitIds.Count:N0}/{unresolved.Count:N0}, " +
                    $"nodes={totalNodes:N0}, reflectionErrors={reflectionErrors:N0}, errors=0");

                if (rotationIds.Count == seedKeys.Count && rotationOnly.Count == seedOnly.Count && rotationOnly.Count > 0)
                {
                    log?.Invoke(
                        "[RDR-ANIM] ROTATION NAMESPACE BIJECTION CANDIDATE: the TypeId=1/TrackId=1 body namespace has " +
                        $"{rotationIds.Count:N0} unique IDs, exactly matching the {seedKeys.Count:N0}-bone seed map; " +
                        $"{rotationSeedIntersection.Count:N0} identifiers are shared and {rotationOnly.Count:N0} are replaced on each side. " +
                        "This proves cardinality, not the per-bone pairing.");
                }

                if (hitIds.Count > 0)
                {
                    log?.Invoke(
                        "[RDR-ANIM] rsc8-mapping-namespace-hit-ids: " +
                        string.Join(",", hitIds.Take(48).Select(x => $"0x{x:X4}")) +
                        (hitIds.Count > 48 ? ",..." : string.Empty));
                }

                log?.Invoke($"[RDR-ANIM] RSC8 MAPPING NAMESPACE REPORT: {probePath}");
            }
            catch (Exception ex)
            {
                report.Rsc8MappingNamespaceProbeWritten = false;
                report.Rsc8MappingNamespaceErrors++;
                report.Rsc8MappingNamespaceError = ex.Message;
                log?.Invoke($"[RDR-ANIM] RSC8 MAPPING NAMESPACE ERROR: {ex.GetType().Name}: {ex.Message}");
            }
        }



        private static void WriteRsc8MappingStructurePermutationProbe(
            Rdr2AnimationDiscoveryReport report,
            SkeletonIR sourceSkeleton,
            Rsc8Skeleton seedRuntimeSkeleton,
            Action<string> log)
        {
            if (report == null ||
                sourceSkeleton == null ||
                seedRuntimeSkeleton == null ||
                !report.AuthoritativeGaitMegaAuthoritative ||
                !report.Rsc8MappingNamespaceProbeWritten ||
                report.Rsc8MappingNamespaceRotationIds <= 0)
                return;

            try
            {
                var outputPath = report.OutputPath;
                if (string.IsNullOrWhiteSpace(outputPath))
                    throw new InvalidOperationException("Animation report output path is empty.");

                const string animationsSuffix = ".animations.json";
                var probePath = outputPath.EndsWith(animationsSuffix, StringComparison.OrdinalIgnoreCase)
                    ? outputPath.Substring(0, outputPath.Length - animationsSuffix.Length) + ".rsc8-mapping-structure-probe.json"
                    : outputPath + ".rsc8-mapping-structure-probe.json";

                var canonicalRefs = report.AuthoritativeGaitMegaCanonicalMappings
                    .Where(x => x != null)
                    .SelectMany(x => x.AnimationHashes ?? new List<string>())
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var canonicalEntries = canonicalRefs
                    .Select(reference =>
                    {
                        var normalized = NormalizeAnimationLeaf(reference);
                        return report.AnimationEntries
                            .Where(x => x?.RuntimeAnimation != null &&
                                report.AuthoritativeGaitMegaPaths.Contains(x.SourcePath, StringComparer.OrdinalIgnoreCase) &&
                                string.Equals(NormalizeAnimationLeaf(x.Name), normalized, StringComparison.OrdinalIgnoreCase))
                            .OrderByDescending(x => x.RuntimeAnimation?.BoneIds.Items?.Length ?? 0)
                            .FirstOrDefault();
                    })
                    .Where(x => x?.RuntimeAnimation?.BoneIds.Items != null)
                    .Distinct()
                    .ToList();

                var bodyEntry = canonicalEntries
                    .OrderByDescending(x => x.RuntimeAnimation.BoneIds.Items.Length)
                    .ThenByDescending(x => x.Tracks)
                    .FirstOrDefault();

                var bodyIds = bodyEntry?.RuntimeAnimation?.BoneIds.Items ?? Array.Empty<Rsc8AnimBoneId>();
                var rotationRows = bodyIds
                    .Select((x, i) => new { Item = x, TrackIndex = i })
                    .Where(x => x.Item.TypeId == 1 && x.Item.TrackId == 1)
                    .ToList();
                var rotationOrder = rotationRows.Select(x => x.Item.BoneId).ToList();
                var rotationSet = rotationOrder.ToHashSet();

                var seedBones = (seedRuntimeSkeleton.Bones ?? Array.Empty<Bone>())
                    .OfType<Rsc8SkeletonBone>()
                    .OrderBy(x => x.Index)
                    .ToList();
                var seedMap = seedRuntimeSkeleton.BonesMap ?? new Dictionary<ushort, Rsc8SkeletonBone>();
                var seedTagSet = seedMap.Keys.ToHashSet();
                var anchorIds = rotationOrder
                    .Where(x => seedTagSet.Contains(x))
                    .Distinct()
                    .ToHashSet();

                object ReadMember(object value, string name)
                {
                    if (value == null) return null;
                    var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                    var type = value.GetType();
                    try
                    {
                        var property = type.GetProperty(name, flags);
                        if (property != null && property.CanRead && property.GetIndexParameters().Length == 0)
                            return property.GetValue(value);
                    }
                    catch { }
                    try
                    {
                        var field = type.GetField(name, flags);
                        if (field != null)
                            return field.GetValue(value);
                    }
                    catch { }
                    return null;
                }

                bool TryLong(object value, out long result)
                {
                    result = 0;
                    if (value == null) return false;
                    try
                    {
                        switch (value)
                        {
                            case byte v: result = v; return true;
                            case sbyte v: result = v; return true;
                            case short v: result = v; return true;
                            case ushort v: result = v; return true;
                            case int v: result = v; return true;
                            case uint v: result = v; return true;
                            case long v: result = v; return true;
                            case ulong v when v <= long.MaxValue: result = (long)v; return true;
                        }
                        if (value.GetType().IsEnum)
                        {
                            result = Convert.ToInt64(value, CultureInfo.InvariantCulture);
                            return true;
                        }
                    }
                    catch { }
                    return false;
                }

                bool IsSimple(Type type)
                {
                    if (type == null) return true;
                    type = Nullable.GetUnderlyingType(type) ?? type;
                    return type.IsPrimitive || type.IsEnum || type == typeof(string) ||
                           type == typeof(decimal) || type == typeof(DateTime) ||
                           type == typeof(Guid) || type == typeof(IntPtr) || type == typeof(UIntPtr);
                }

                string ValueText(object value)
                {
                    if (value == null) return "null";
                    if (TryLong(value, out var scalar))
                        return scalar >= 0 && scalar <= ushort.MaxValue
                            ? $"0x{scalar:X4} ({scalar})"
                            : scalar.ToString(CultureInfo.InvariantCulture);
                    if (value is string text) return text;
                    if (value is Array array) return $"{value.GetType().FullName} Length={array.Length}";
                    return value.ToString();
                }

                List<object> Inventory(object value)
                {
                    var result = new List<object>();
                    if (value == null) return result;
                    var type = value.GetType();
                    var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                    foreach (var property in type.GetProperties(flags).OrderBy(x => x.Name, StringComparer.Ordinal))
                    {
                        if (!property.CanRead || property.GetIndexParameters().Length != 0) continue;
                        object child = null;
                        try { child = property.GetValue(value); } catch { }
                        result.Add(new { Kind = "property", property.Name, Type = property.PropertyType.FullName, Value = ValueText(child) });
                    }
                    foreach (var field in type.GetFields(flags).OrderBy(x => x.Name, StringComparer.Ordinal))
                    {
                        object child = null;
                        try { child = field.GetValue(value); } catch { }
                        result.Add(new { Kind = "field", field.Name, Type = field.FieldType.FullName, Value = ValueText(child) });
                    }
                    return result;
                }

                var primitiveVectors = new List<(string Path, string ElementType, long[] Values)>();
                var vectorKeys = new HashSet<string>(StringComparer.Ordinal);
                var scalarRows = new List<object>();
                var visited = new HashSet<object>(ReferenceObjectComparer.Instance);
                var nodesVisited = 0;
                var reflectionErrors = 0;

                void CaptureArray(Array array, string path)
                {
                    if (array == null || array.Length == 0 || array.Length > 16384) return;
                    var values = new long[array.Length];
                    for (var i = 0; i < array.Length; i++)
                    {
                        if (!TryLong(array.GetValue(i), out values[i]))
                            return;
                    }
                    var elementType = array.GetType().GetElementType()?.FullName ?? "unknown";
                    var key = path + "|" + elementType + "|" + array.Length;
                    if (vectorKeys.Add(key))
                        primitiveVectors.Add((path, elementType, values));
                }

                void Walk(object value, string path, int depth)
                {
                    if (value == null || depth > 12 || nodesVisited >= 150000) return;
                    nodesVisited++;

                    if (TryLong(value, out var scalar))
                    {
                        if (scalarRows.Count < 12000)
                            scalarRows.Add(new { Path = path, Type = value.GetType().FullName, Value = scalar, Hex16 = scalar >= 0 && scalar <= ushort.MaxValue ? $"0x{scalar:X4}" : null });
                        return;
                    }
                    if (value is string) return;
                    if (value is Array array)
                    {
                        CaptureArray(array, path);
                        if (array.Length <= 1024 && !(array.GetType().GetElementType()?.IsPrimitive ?? false))
                        {
                            for (var i = 0; i < array.Length && nodesVisited < 150000; i++)
                                Walk(array.GetValue(i), path + $"[{i}]", depth + 1);
                        }
                        return;
                    }

                    var type = value.GetType();
                    if (IsSimple(type)) return;
                    if (!type.IsValueType && !visited.Add(value)) return;

                    if (value is IDictionary dictionary)
                    {
                        var i = 0;
                        foreach (DictionaryEntry pair in dictionary)
                        {
                            if (i >= 4096 || nodesVisited >= 150000) break;
                            Walk(pair.Key, path + $".key[{i}]", depth + 1);
                            Walk(pair.Value, path + $".value[{i}]", depth + 1);
                            i++;
                        }
                        return;
                    }

                    if (value is IEnumerable enumerable && value is not string)
                    {
                        var i = 0;
                        foreach (var child in enumerable)
                        {
                            if (i >= 8192 || nodesVisited >= 150000) break;
                            Walk(child, path + $"[{i}]", depth + 1);
                            i++;
                        }
                        return;
                    }

                    var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                    foreach (var property in type.GetProperties(flags))
                    {
                        if (!property.CanRead || property.GetIndexParameters().Length != 0) continue;
                        try { Walk(property.GetValue(value), path + "." + property.Name, depth + 1); }
                        catch { reflectionErrors++; }
                    }
                    foreach (var field in type.GetFields(flags))
                    {
                        try { Walk(field.GetValue(value), path + "." + field.Name, depth + 1); }
                        catch { reflectionErrors++; }
                    }
                }

                var mappingPtr = (object)seedRuntimeSkeleton.MappingBlock;
                var mappingItem = ReadMember(mappingPtr, "Item");
                var boneTagsRoot = (object)seedRuntimeSkeleton.BoneTags;
                var boneTagsItems = ReadMember(boneTagsRoot, "Items") as Array;

                Walk(mappingItem, "seed.mappingBlock.item", 0);
                Walk(boneTagsItems, "seed.boneTags.items", 0);

                var vectorReports = new List<object>();
                var permutationCandidates = new List<object>();
                var bestAnchorMatches = 0;
                string bestCandidate = null;

                void ScorePermutation(string path, string elementType, long[] values, int windowStart, string direction)
                {
                    var count = rotationOrder.Count;
                    if (count <= 0 || values == null || windowStart < 0 || windowStart + count > values.Length) return;
                    var window = values.Skip(windowStart).Take(count).ToArray();
                    if (window.Any(x => x < 0 || x >= count)) return;
                    if (window.Distinct().Count() != count) return;

                    int[] seedIndexForRotation;
                    if (direction == "rotation-slot->seed-index")
                    {
                        seedIndexForRotation = window.Select(x => (int)x).ToArray();
                    }
                    else
                    {
                        seedIndexForRotation = Enumerable.Repeat(-1, count).ToArray();
                        for (var seedIndex = 0; seedIndex < count; seedIndex++)
                        {
                            var rotationSlot = (int)window[seedIndex];
                            if (rotationSlot >= 0 && rotationSlot < count)
                                seedIndexForRotation[rotationSlot] = seedIndex;
                        }
                        if (seedIndexForRotation.Any(x => x < 0)) return;
                    }

                    var anchorMatches = 0;
                    var anchorMismatches = new List<object>();
                    for (var i = 0; i < count; i++)
                    {
                        var rotationId = rotationOrder[i];
                        if (!anchorIds.Contains(rotationId)) continue;
                        var seedIndex = seedIndexForRotation[i];
                        var seedBone = seedIndex >= 0 && seedIndex < seedBones.Count ? seedBones[seedIndex] : null;
                        if (seedBone != null && seedBone.Tag == rotationId)
                            anchorMatches++;
                        else if (anchorMismatches.Count < 24)
                            anchorMismatches.Add(new
                            {
                                RotationSlot = i,
                                RotationId = $"0x{rotationId:X4}",
                                CandidateSeedIndex = seedIndex,
                                CandidateSeedTag = seedBone != null ? $"0x{seedBone.Tag:X4}" : null,
                                CandidateSeedName = seedBone?.Name,
                            });
                    }

                    if (anchorMatches > bestAnchorMatches)
                    {
                        bestAnchorMatches = anchorMatches;
                        bestCandidate = $"{path}[{windowStart}..{windowStart + count - 1}] {direction}";
                    }

                    permutationCandidates.Add(new
                    {
                        Path = path,
                        ElementType = elementType,
                        WindowStart = windowStart,
                        WindowLength = count,
                        Direction = direction,
                        AnchorMatches = anchorMatches,
                        AnchorTotal = anchorIds.Count,
                        PerfectAnchorMatch = anchorMatches == anchorIds.Count,
                        AnchorMismatches = anchorMismatches,
                        SeedIndexForRotationSample = seedIndexForRotation.Take(48).ToList(),
                    });
                }

                foreach (var vector in primitiveVectors.OrderBy(x => x.Path, StringComparer.Ordinal))
                {
                    var values = vector.Values;
                    var min = values.Length > 0 ? values.Min() : 0;
                    var max = values.Length > 0 ? values.Max() : 0;
                    var distinct = values.Distinct().Count();
                    vectorReports.Add(new
                    {
                        vector.Path,
                        vector.ElementType,
                        Count = values.Length,
                        Min = min,
                        Max = max,
                        Distinct = distinct,
                        FullValues = values.Length <= 256 ? values.ToList() : null,
                        Sample = values.Take(64).ToList(),
                    });

                    var count = rotationOrder.Count;
                    if (count <= 0 || values.Length < count || values.Length > 1024) continue;
                    for (var start = 0; start + count <= values.Length; start++)
                    {
                        var window = values.Skip(start).Take(count).ToArray();
                        if (window.Any(x => x < 0 || x >= count) || window.Distinct().Count() != count)
                            continue;
                        ScorePermutation(vector.Path, vector.ElementType, values, start, "rotation-slot->seed-index");
                        ScorePermutation(vector.Path, vector.ElementType, values, start, "seed-index->rotation-slot");
                    }
                }

                var boneTagRows = new List<object>();
                if (boneTagsItems != null)
                {
                    for (var i = 0; i < boneTagsItems.Length; i++)
                    {
                        var item = boneTagsItems.GetValue(i);
                        if (item == null) continue;
                        var scalars = new List<object>();
                        var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                        var type = item.GetType();
                        foreach (var property in type.GetProperties(flags).OrderBy(x => x.Name, StringComparer.Ordinal))
                        {
                            if (!property.CanRead || property.GetIndexParameters().Length != 0) continue;
                            try
                            {
                                var value = property.GetValue(item);
                                if (TryLong(value, out var v))
                                    scalars.Add(new { Kind = "property", property.Name, Type = property.PropertyType.FullName, Value = v, Hex16 = v >= 0 && v <= ushort.MaxValue ? $"0x{v:X4}" : null });
                            }
                            catch { }
                        }
                        foreach (var field in type.GetFields(flags).OrderBy(x => x.Name, StringComparer.Ordinal))
                        {
                            try
                            {
                                var value = field.GetValue(item);
                                if (TryLong(value, out var v))
                                    scalars.Add(new { Kind = "field", field.Name, Type = field.FieldType.FullName, Value = v, Hex16 = v >= 0 && v <= ushort.MaxValue ? $"0x{v:X4}" : null });
                            }
                            catch { }
                        }
                        boneTagRows.Add(new { ItemIndex = i, Type = type.FullName, Scalars = scalars });
                    }
                }

                report.Rsc8MappingStructureProbePath = probePath;
                report.Rsc8MappingStructureProbeWritten = true;
                report.Rsc8MappingStructureRotationRows = rotationRows.Count;
                report.Rsc8MappingStructureSeedBones = seedBones.Count;
                report.Rsc8MappingStructureAnchorTotal = anchorIds.Count;
                report.Rsc8MappingStructureIntegralVectors = primitiveVectors.Count;
                report.Rsc8MappingStructurePermutationCandidates = permutationCandidates.Count;
                report.Rsc8MappingStructureBestAnchorMatches = bestAnchorMatches;
                report.Rsc8MappingStructureNodesVisited = nodesVisited;
                report.Rsc8MappingStructureReflectionErrors = reflectionErrors;
                report.Rsc8MappingStructureErrors = 0;

                var probe = new
                {
                    Format = "CTB-RSC8-MAPPING-STRUCTURE-PROBE-v1",
                    report.PedName,
                    CompositeSkeletonBones = sourceSkeleton.Bones.Count,
                    SeedSkeletonBones = seedBones.Count,
                    BodyAnimation = bodyEntry?.Name,
                    BodySignature = bodyEntry != null ? $"0x{bodyEntry.Signature:X8}" : null,
                    RotationRows = new
                    {
                        Count = rotationRows.Count,
                        UniqueIds = rotationOrder.Distinct().Count(),
                        AnchorIds = anchorIds.Count,
                        TrackIndexStart = rotationRows.Count > 0 ? rotationRows.First().TrackIndex : -1,
                        TrackIndexEnd = rotationRows.Count > 0 ? rotationRows.Last().TrackIndex : -1,
                        BoneIdsMonotonicAscending = rotationOrder.SequenceEqual(rotationOrder.OrderBy(x => x)),
                        Rows = rotationRows.Select((x, slot) => new
                        {
                            RotationSlot = slot,
                            x.TrackIndex,
                            BoneId = $"0x{x.Item.BoneId:X4}",
                            SharedNativeTagAnchor = anchorIds.Contains(x.Item.BoneId),
                        }).ToList(),
                    },
                    SeedBoneOrder = seedBones.Select(x => new
                    {
                        x.Index,
                        Tag = $"0x{x.Tag:X4}",
                        x.Name,
                        x.ParentIndex,
                    }).ToList(),
                    MappingBlock = new
                    {
                        PointerType = mappingPtr?.GetType().FullName,
                        ItemType = mappingItem?.GetType().FullName,
                        PointerInventory = Inventory(mappingPtr),
                        ItemInventory = Inventory(mappingItem),
                    },
                    BoneTags = new
                    {
                        RootType = boneTagsRoot?.GetType().FullName,
                        Count = boneTagsItems?.Length ?? 0,
                        RootInventory = Inventory(boneTagsRoot),
                        ItemType = boneTagsItems != null && boneTagsItems.Length > 0 ? boneTagsItems.GetValue(0)?.GetType().FullName : null,
                        FirstItemInventory = boneTagsItems != null && boneTagsItems.Length > 0 ? Inventory(boneTagsItems.GetValue(0)) : new List<object>(),
                        Items = boneTagRows,
                    },
                    PrimitiveVectors = vectorReports,
                    PermutationCandidates = permutationCandidates,
                    BestCandidate = new
                    {
                        AnchorMatches = bestAnchorMatches,
                        AnchorTotal = anchorIds.Count,
                        Candidate = bestCandidate,
                        Perfect = anchorIds.Count > 0 && bestAnchorMatches == anchorIds.Count,
                    },
                    ScalarRowsSample = scalarRows.Take(2000).ToList(),
                    NodesVisited = nodesVisited,
                    ReflectionErrors = reflectionErrors,
                    Note = "Diagnostic only. Integral vectors/permutations are scored against shared native-tag anchors; even a perfect candidate is not promoted to production mapping in v0.7.32 without independent confirmation.",
                };

                File.WriteAllText(
                    probePath,
                    JsonSerializer.Serialize(probe, new JsonSerializerOptions { WriteIndented = true }));

                log?.Invoke(
                    $"[RDR-ANIM] RSC8 mapping structure probe: rotationRows={rotationRows.Count:N0}, seedBones={seedBones.Count:N0}, " +
                    $"anchors={anchorIds.Count:N0}, vectors={primitiveVectors.Count:N0}, permutations={permutationCandidates.Count:N0}, " +
                    $"bestAnchors={bestAnchorMatches:N0}/{anchorIds.Count:N0}, nodes={nodesVisited:N0}, reflectionErrors={reflectionErrors:N0}, errors=0");

                if (permutationCandidates.Count > 0)
                {
                    log?.Invoke(
                        $"[RDR-ANIM] mapping-permutation-best: anchors={bestAnchorMatches:N0}/{anchorIds.Count:N0}, candidate={bestCandidate ?? "-"}");
                }
                else
                {
                    log?.Invoke("[RDR-ANIM] mapping-permutation-best: no complete 150-entry index permutation found in MappingBlock/BoneTags primitive vectors.");
                }

                log?.Invoke($"[RDR-ANIM] RSC8 MAPPING STRUCTURE REPORT: {probePath}");
            }
            catch (Exception ex)
            {
                report.Rsc8MappingStructureProbeWritten = false;
                report.Rsc8MappingStructureErrors++;
                report.Rsc8MappingStructureError = ex.Message;
                log?.Invoke($"[RDR-ANIM] RSC8 MAPPING STRUCTURE ERROR: {ex.GetType().Name}: {ex.Message}");
            }
        }


        private static void WriteRsc8AnimationRigSkeletonCensus(
            Rpf8FileManager manager,
            Rdr2AnimationDiscoveryReport report,
            Rsc8Skeleton seedRuntimeSkeleton,
            Action<string> log)
        {
            if (manager == null || report == null ||
                !report.AuthoritativeGaitMegaAuthoritative ||
                !report.Rsc8MappingNamespaceProbeWritten ||
                report.Rsc8MappingNamespaceRotationIds <= 0)
                return;

            try
            {
                var outputPath = report.OutputPath;
                if (string.IsNullOrWhiteSpace(outputPath))
                    throw new InvalidOperationException("Animation report output path is empty.");

                const string animationsSuffix = ".animations.json";
                var probePath = outputPath.EndsWith(animationsSuffix, StringComparison.OrdinalIgnoreCase)
                    ? outputPath.Substring(0, outputPath.Length - animationsSuffix.Length) + ".rsc8-animation-rig-skeleton-census.json"
                    : outputPath + ".rsc8-animation-rig-skeleton-census.json";

                var canonicalRefs = report.AuthoritativeGaitMegaCanonicalMappings
                    .Where(x => x != null)
                    .SelectMany(x => x.AnimationHashes ?? new List<string>())
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var canonicalEntries = canonicalRefs
                    .Select(reference =>
                    {
                        var normalized = NormalizeAnimationLeaf(reference);
                        return report.AnimationEntries
                            .Where(x => x?.RuntimeAnimation != null &&
                                report.AuthoritativeGaitMegaPaths.Contains(x.SourcePath, StringComparer.OrdinalIgnoreCase) &&
                                string.Equals(NormalizeAnimationLeaf(x.Name), normalized, StringComparison.OrdinalIgnoreCase))
                            .OrderByDescending(x => x.RuntimeAnimation?.BoneIds.Items?.Length ?? 0)
                            .FirstOrDefault();
                    })
                    .Where(x => x?.RuntimeAnimation?.BoneIds.Items != null)
                    .Distinct()
                    .ToList();

                var bodyEntry = canonicalEntries
                    .OrderByDescending(x => x.RuntimeAnimation.BoneIds.Items.Length)
                    .ThenByDescending(x => x.Tracks)
                    .FirstOrDefault();

                var bodyIds = bodyEntry?.RuntimeAnimation?.BoneIds.Items ?? Array.Empty<Rsc8AnimBoneId>();
                var rotationIds = bodyIds
                    .Where(x => x.TypeId == 1 && x.TrackId == 1)
                    .Select(x => x.BoneId)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList();
                var rotationSet = rotationIds.ToHashSet();

                if (rotationSet.Count == 0)
                    throw new InvalidOperationException("Canonical body rotation namespace is empty.");

                var seedTagSet = (seedRuntimeSkeleton?.BonesMap?.Keys ?? Enumerable.Empty<ushort>()).ToHashSet();
                var directSet = rotationSet.Where(seedTagSet.Contains).ToHashSet();
                var alternateSet = rotationSet.Where(x => !seedTagSet.Contains(x)).ToHashSet();

                // Prefer the distinctive alternate-ID banks for the raw prefilter.
                var prefilter = new ushort[]
                {
                    0x5D79, 0x5D7A, 0x5D99, 0x5DA9,
                    0x5DB9, 0x5DC9, 0x6D79, 0xFFC7,
                }.Where(rotationSet.Contains).ToArray();
                if (prefilter.Length == 0)
                    prefilter = rotationIds.Take(8).ToArray();

                bool ContainsU16(byte[] data, ushort target)
                {
                    if (data == null || data.Length < 2) return false;
                    var lo = (byte)(target & 0xFF);
                    var hi = (byte)(target >> 8);
                    var span = data.AsSpan();
                    return span.IndexOf(new byte[] { lo, hi }) >= 0 ||
                           span.IndexOf(new byte[] { hi, lo }) >= 0;
                }

                int RawPrefilterHits(byte[] data)
                {
                    if (data == null || data.Length < 2) return 0;
                    var hits = 0;
                    foreach (var id in prefilter)
                        if (ContainsU16(data, id)) hits++;
                    return hits;
                }

                bool PriorityName(string path)
                {
                    var n = (path ?? string.Empty).ToLowerInvariant();
                    return n.Contains("deer") || n.Contains("buck") || n.Contains("doe") ||
                           n.Contains("mammal") || n.Contains("animal") || n.Contains("meta_base") ||
                           n.Contains("prong") || n.Contains("elk") || n.Contains("moose");
                }

                var entries = manager.EntryDict.Values
                    .OfType<GameArchiveFileInfo>()
                    .Where(x =>
                    {
                        var name = x.Name ?? Path.GetFileName(x.Path ?? string.Empty);
                        return !string.IsNullOrWhiteSpace(name) &&
                               name.EndsWith(".yft", StringComparison.OrdinalIgnoreCase) &&
                               !string.IsNullOrWhiteSpace(x.Path);
                    })
                    .GroupBy(x => x.Path, StringComparer.OrdinalIgnoreCase)
                    .Select(g => g.First())
                    .OrderByDescending(x => PriorityName(x.Path))
                    .ThenBy(x => x.Path, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                const int entryBudget = 40000;
                const long byteBudget = 8L * 1024L * 1024L * 1024L;
                const int rawHitThreshold = 2;

                report.Rsc8AnimationRigCensusPath = probePath;
                report.Rsc8AnimationRigYftEntriesTotal = entries.Count;

                var candidates = new List<object>();
                var candidateRows = new List<(string Path, string Name, int Bones, int RotationMatches, int AltMatches, int Missing, List<string> MissingIds, List<string> ExtraTags)>();
                var bytesScanned = 0L;
                var scanTruncated = false;

                log?.Invoke(
                    $"[RDR-ANIM] RSC8 animation-rig skeleton census: yftTotal={entries.Count:N0}, rotationIds={rotationSet.Count:N0}, " +
                    $"prefilter={prefilter.Length:N0}, entryBudget={entryBudget:N0}, byteBudget={byteBudget:N0}");

                foreach (var entry in entries.Take(entryBudget))
                {
                    if (bytesScanned >= byteBudget)
                    {
                        scanTruncated = true;
                        break;
                    }

                    byte[] raw = null;
                    var rawHits = 0;
                    try
                    {
                        raw = manager.GetFileData(entry.Path);
                        report.Rsc8AnimationRigYftRawScanned++;
                        if (raw != null) bytesScanned += raw.LongLength;
                        rawHits = RawPrefilterHits(raw);
                    }
                    catch (Exception ex)
                    {
                        report.Rsc8AnimationRigErrors++;
                        if (report.Rsc8AnimationRigErrors <= 20)
                            log?.Invoke($"[RDR-ANIM] rig-census-error stage=raw path={entry.Path} error={ex.GetType().Name}: {ex.Message}");
                        continue;
                    }

                    var priority = PriorityName(entry.Path);
                    if (rawHits < rawHitThreshold && !priority) continue;
                    report.Rsc8AnimationRigRawHitFiles++;

                    try
                    {
                        var pack = manager.LoadPiecePack(entry, null, false);
                        var skeleton = pack?.Piece?.Skeleton as Rsc8Skeleton;
                        if (skeleton?.BonesMap == null || skeleton.BonesMap.Count == 0) continue;

                        report.Rsc8AnimationRigSkeletonsLoaded++;
                        var tags = skeleton.BonesMap.Keys.ToHashSet();
                        var rotationMatches = rotationSet.Count(tags.Contains);
                        var missing = rotationSet.Where(x => !tags.Contains(x)).OrderBy(x => x).ToList();
                        var altMatches = alternateSet.Count(tags.Contains);
                        var extras = tags.Where(x => !rotationSet.Contains(x)).OrderBy(x => x).Take(64).Select(x => $"0x{x:X4}").ToList();

                        candidateRows.Add((
                            entry.Path,
                            entry.Name ?? Path.GetFileName(entry.Path),
                            skeleton.BonesMap.Count,
                            rotationMatches,
                            altMatches,
                            missing.Count,
                            missing.Take(64).Select(x => $"0x{x:X4}").ToList(),
                            extras));
                    }
                    catch (Exception ex)
                    {
                        report.Rsc8AnimationRigErrors++;
                        if (report.Rsc8AnimationRigErrors <= 20)
                            log?.Invoke($"[RDR-ANIM] rig-census-error stage=load path={entry.Path} error={ex.GetType().Name}: {ex.Message}");
                    }
                }

                var ranked = candidateRows
                    .OrderByDescending(x => x.RotationMatches)
                    .ThenByDescending(x => x.AltMatches)
                    .ThenBy(x => Math.Abs(x.Bones - rotationSet.Count))
                    .ThenBy(x => x.Path, StringComparer.OrdinalIgnoreCase)
                    .Take(100)
                    .ToList();

                var perfect = candidateRows.Where(x => x.RotationMatches == rotationSet.Count).ToList();
                var best = ranked.FirstOrDefault();

                report.Rsc8AnimationRigBytesScanned = bytesScanned;
                report.Rsc8AnimationRigScanTruncated = scanTruncated;
                report.Rsc8AnimationRigPerfectCandidates = perfect.Count;
                report.Rsc8AnimationRigBestRotationMatches = best.RotationMatches;
                report.Rsc8AnimationRigBestAlternateMatches = best.AltMatches;
                report.Rsc8AnimationRigBestSkeletonBones = best.Bones;
                report.Rsc8AnimationRigBestPath = best.Path;
                report.Rsc8AnimationRigCensusWritten = true;

                foreach (var row in ranked)
                {
                    candidates.Add(new
                    {
                        row.Path,
                        row.Name,
                        SkeletonBones = row.Bones,
                        RotationMatches = row.RotationMatches,
                        RotationTotal = rotationSet.Count,
                        AlternateIdMatches = row.AltMatches,
                        MissingRotationIds = row.Missing,
                        MissingIds = row.MissingIds,
                        ExtraTagsSample = row.ExtraTags,
                        PerfectRotationNamespace = row.RotationMatches == rotationSet.Count,
                    });
                }

                var probe = new
                {
                    Format = "CTB-RSC8-ANIMATION-RIG-SKELETON-CENSUS-v1",
                    report.PedName,
                    BodyAnimation = bodyEntry?.Name,
                    BodySignature = bodyEntry != null ? $"0x{bodyEntry.Signature:X8}" : null,
                    RotationNamespace = new
                    {
                        Count = rotationSet.Count,
                        Ids = rotationIds.Select(x => $"0x{x:X4}").ToList(),
                    },
                    RawPrefilterIds = prefilter.Select(x => $"0x{x:X4}").ToList(),
                    YftEntriesTotal = entries.Count,
                    YftEntriesScanned = report.Rsc8AnimationRigYftRawScanned,
                    BytesScanned = bytesScanned,
                    RawHitFiles = report.Rsc8AnimationRigRawHitFiles,
                    SkeletonsLoaded = report.Rsc8AnimationRigSkeletonsLoaded,
                    PerfectCandidates = perfect.Count,
                    ScanTruncated = scanTruncated,
                    Best = best.Path == null ? null : new
                    {
                        best.Path,
                        best.Name,
                        SkeletonBones = best.Bones,
                        RotationMatches = best.RotationMatches,
                        RotationTotal = rotationSet.Count,
                        AlternateIdMatches = best.AltMatches,
                        MissingRotationIds = best.Missing,
                    },
                    Candidates = candidates,
                    Errors = report.Rsc8AnimationRigErrors,
                    Note = "Diagnostic only. A perfect 150/150 real RDR2 skeleton namespace would identify a strong animation-rig candidate; v0.7.33 does not promote it into production track mapping without independent confirmation.",
                };

                File.WriteAllText(
                    probePath,
                    JsonSerializer.Serialize(probe, new JsonSerializerOptions { WriteIndented = true }));

                log?.Invoke(
                    $"[RDR-ANIM] RSC8 animation-rig census result: scanned={report.Rsc8AnimationRigYftRawScanned:N0}/{entries.Count:N0}, " +
                    $"bytes={bytesScanned:N0}, rawHits={report.Rsc8AnimationRigRawHitFiles:N0}, skeletons={report.Rsc8AnimationRigSkeletonsLoaded:N0}, " +
                    $"best={report.Rsc8AnimationRigBestRotationMatches:N0}/{rotationSet.Count:N0}, alt={report.Rsc8AnimationRigBestAlternateMatches:N0}, " +
                    $"perfect={perfect.Count:N0}, truncated={(scanTruncated ? "YES" : "NO")}, errors={report.Rsc8AnimationRigErrors:N0}");

                foreach (var row in ranked.Take(10))
                {
                    log?.Invoke(
                        $"[RDR-ANIM] rig-candidate match={row.RotationMatches:N0}/{rotationSet.Count:N0} alt={row.AltMatches:N0} " +
                        $"bones={row.Bones:N0} missing={row.Missing:N0} path={row.Path}");
                }

                log?.Invoke($"[RDR-ANIM] RSC8 ANIMATION RIG CENSUS REPORT: {probePath}");
            }
            catch (Exception ex)
            {
                report.Rsc8AnimationRigCensusWritten = false;
                report.Rsc8AnimationRigErrors++;
                report.Rsc8AnimationRigError = ex.Message;
                log?.Invoke($"[RDR-ANIM] RSC8 ANIMATION RIG CENSUS ERROR: {ex.GetType().Name}: {ex.Message}");
            }
        }


        private static void WriteRsc8AnimationBoneNameCensus(
            Rpf8FileManager manager,
            Rdr2AnimationDiscoveryReport report,
            Rsc8Skeleton seedRuntimeSkeleton,
            Action<string> log)
        {
            if (manager == null || report == null || seedRuntimeSkeleton == null ||
                !report.AuthoritativeGaitMegaAuthoritative ||
                !report.Rsc8MappingNamespaceProbeWritten ||
                report.Rsc8MappingNamespaceRotationIds <= 0)
                return;

            try
            {
                var outputPath = report.OutputPath;
                if (string.IsNullOrWhiteSpace(outputPath))
                    throw new InvalidOperationException("Animation report output path is empty.");

                const string animationsSuffix = ".animations.json";
                var probePath = outputPath.EndsWith(animationsSuffix, StringComparison.OrdinalIgnoreCase)
                    ? outputPath.Substring(0, outputPath.Length - animationsSuffix.Length) + ".rsc8-animation-bone-name-census.json"
                    : outputPath + ".rsc8-animation-bone-name-census.json";

                var canonicalRefs = report.AuthoritativeGaitMegaCanonicalMappings
                    .Where(x => x != null)
                    .SelectMany(x => x.AnimationHashes ?? new List<string>())
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var canonicalEntries = canonicalRefs
                    .Select(reference =>
                    {
                        var normalized = NormalizeAnimationLeaf(reference);
                        return report.AnimationEntries
                            .Where(x => x?.RuntimeAnimation != null &&
                                report.AuthoritativeGaitMegaPaths.Contains(x.SourcePath, StringComparer.OrdinalIgnoreCase) &&
                                string.Equals(NormalizeAnimationLeaf(x.Name), normalized, StringComparison.OrdinalIgnoreCase))
                            .OrderByDescending(x => x.RuntimeAnimation?.BoneIds.Items?.Length ?? 0)
                            .FirstOrDefault();
                    })
                    .Where(x => x?.RuntimeAnimation?.BoneIds.Items != null)
                    .Distinct()
                    .ToList();

                var bodyEntry = canonicalEntries
                    .OrderByDescending(x => x.RuntimeAnimation.BoneIds.Items.Length)
                    .ThenByDescending(x => x.Tracks)
                    .FirstOrDefault();

                var bodyIds = bodyEntry?.RuntimeAnimation?.BoneIds.Items ?? Array.Empty<Rsc8AnimBoneId>();
                var rotationIds = bodyIds
                    .Where(x => x.TypeId == 1 && x.TrackId == 1)
                    .Select(x => x.BoneId)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList();
                var rotationSet = rotationIds.ToHashSet();
                if (rotationSet.Count == 0)
                    throw new InvalidOperationException("Canonical body rotation namespace is empty.");

                var seedBones = (seedRuntimeSkeleton.Bones ?? Array.Empty<Bone>())
                    .OfType<Rsc8SkeletonBone>()
                    .OrderBy(x => x.Index)
                    .ToList();
                var seedMap = seedRuntimeSkeleton.BonesMap ?? new Dictionary<ushort, Rsc8SkeletonBone>();
                var seedTagSet = seedMap.Keys.ToHashSet();
                var anchorSet = rotationSet.Where(seedTagSet.Contains).ToHashSet();
                var alternateSet = rotationSet.Where(x => !seedTagSet.Contains(x)).ToHashSet();
                var seedOnlyBones = seedBones.Where(x => !rotationSet.Contains(x.Tag)).ToList();

                var seedByName = seedOnlyBones
                    .Where(x => !string.IsNullOrWhiteSpace(x.Name))
                    .GroupBy(x => x.Name.Trim(), StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

                var allSeedByName = seedBones
                    .Where(x => !string.IsNullOrWhiteSpace(x.Name))
                    .GroupBy(x => x.Name.Trim(), StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

                var nameCounts = new Dictionary<ushort, Dictionary<string, int>>();
                var parentNameCounts = new Dictionary<ushort, Dictionary<string, int>>();
                var skeletonCounts = new Dictionary<ushort, int>();
                var pathSamples = new Dictionary<ushort, List<string>>();

                void AddCount(Dictionary<ushort, Dictionary<string, int>> table, ushort id, string value)
                {
                    value = string.IsNullOrWhiteSpace(value) ? "<null>" : value.Trim();
                    if (!table.TryGetValue(id, out var map))
                    {
                        map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                        table[id] = map;
                    }
                    map[value] = map.TryGetValue(value, out var count) ? count + 1 : 1;
                }

                void AddPath(ushort id, string path)
                {
                    if (!pathSamples.TryGetValue(id, out var list))
                    {
                        list = new List<string>();
                        pathSamples[id] = list;
                    }
                    if (list.Count < 12 && !list.Contains(path, StringComparer.OrdinalIgnoreCase))
                        list.Add(path);
                }

                var entries = manager.EntryDict.Values
                    .OfType<GameArchiveFileInfo>()
                    .Where(x =>
                    {
                        var name = x.Name ?? Path.GetFileName(x.Path ?? string.Empty);
                        return !string.IsNullOrWhiteSpace(name) &&
                               name.EndsWith(".yft", StringComparison.OrdinalIgnoreCase) &&
                               !string.IsNullOrWhiteSpace(x.Path);
                    })
                    .GroupBy(x => x.Path, StringComparer.OrdinalIgnoreCase)
                    .Select(g => g.First())
                    .OrderBy(x => x.Path, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                report.Rsc8AnimationBoneNameCensusPath = probePath;
                report.Rsc8AnimationBoneNameYftEntriesTotal = entries.Count;

                log?.Invoke(
                    $"[RDR-ANIM] RSC8 animation BoneId name census: yftTotal={entries.Count:N0}, " +
                    $"rotationIds={rotationSet.Count:N0}, anchors={anchorSet.Count:N0}, alternates={alternateSet.Count:N0}");

                foreach (var entry in entries)
                {
                    try
                    {
                        var pack = manager.LoadPiecePack(entry, null, false);
                        var skeleton = pack?.Piece?.Skeleton as Rsc8Skeleton;
                        if (skeleton?.BonesMap == null || skeleton.BonesMap.Count == 0) continue;

                        report.Rsc8AnimationBoneNameSkeletonsLoaded++;
                        var foundThisSkeleton = new HashSet<ushort>();

                        foreach (var pair in skeleton.BonesMap)
                        {
                            var id = pair.Key;
                            if (!rotationSet.Contains(id)) continue;
                            var bone = pair.Value;
                            var name = bone?.Name;
                            var parentName = (bone?.Parent as Rsc8SkeletonBone)?.Name;

                            AddCount(nameCounts, id, name);
                            AddCount(parentNameCounts, id, parentName);
                            AddPath(id, entry.Path);

                            if (foundThisSkeleton.Add(id))
                                skeletonCounts[id] = skeletonCounts.TryGetValue(id, out var count) ? count + 1 : 1;
                        }
                    }
                    catch (Exception ex)
                    {
                        report.Rsc8AnimationBoneNameErrors++;
                        if (report.Rsc8AnimationBoneNameErrors <= 20)
                            log?.Invoke($"[RDR-ANIM] bone-name-census-error path={entry.Path} error={ex.GetType().Name}: {ex.Message}");
                    }
                }

                var anchorExact = 0;
                var anchorObserved = 0;
                foreach (var id in anchorSet)
                {
                    if (!nameCounts.TryGetValue(id, out var names) || names.Count == 0) continue;
                    anchorObserved++;
                    if (seedMap.TryGetValue(id, out var seedBone) &&
                        seedBone != null &&
                        !string.IsNullOrWhiteSpace(seedBone.Name) &&
                        names.Keys.Any(x => string.Equals(x, seedBone.Name, StringComparison.OrdinalIgnoreCase)))
                    {
                        anchorExact++;
                    }
                }

                var evidenceRows = new List<object>();
                var alternateLinks = new Dictionary<ushort, Rsc8SkeletonBone>();
                var ambiguousAlternateIds = new HashSet<ushort>();

                foreach (var id in rotationIds)
                {
                    nameCounts.TryGetValue(id, out var names);
                    parentNameCounts.TryGetValue(id, out var parentNames);
                    names ??= new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    parentNames ??= new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

                    var orderedNames = names
                        .OrderByDescending(x => x.Value)
                        .ThenBy(x => x.Key, StringComparer.OrdinalIgnoreCase)
                        .ToList();

                    var exactSeedCandidates = new Dictionary<int, Rsc8SkeletonBone>();
                    if (alternateSet.Contains(id))
                    {
                        foreach (var name in orderedNames.Select(x => x.Key).Where(x => x != "<null>"))
                        {
                            if (!seedByName.TryGetValue(name, out var candidates)) continue;
                            foreach (var candidate in candidates)
                                exactSeedCandidates[candidate.Index] = candidate;
                        }

                        if (exactSeedCandidates.Count == 1)
                            alternateLinks[id] = exactSeedCandidates.Values.Single();
                        else if (exactSeedCandidates.Count > 1)
                            ambiguousAlternateIds.Add(id);
                    }

                    Rsc8SkeletonBone directSeed = null;
                    if (anchorSet.Contains(id))
                        seedMap.TryGetValue(id, out directSeed);

                    evidenceRows.Add(new
                    {
                        BoneId = $"0x{id:X4}",
                        Kind = anchorSet.Contains(id) ? "anchor" : "alternate",
                        SkeletonOccurrences = skeletonCounts.TryGetValue(id, out var skelCount) ? skelCount : 0,
                        Names = orderedNames.Select(x => new { Name = x.Key, Count = x.Value }).Take(24).ToList(),
                        ParentNames = parentNames
                            .OrderByDescending(x => x.Value)
                            .ThenBy(x => x.Key, StringComparer.OrdinalIgnoreCase)
                            .Select(x => new { Name = x.Key, Count = x.Value })
                            .Take(16).ToList(),
                        DirectSeed = directSeed == null ? null : new
                        {
                            directSeed.Index,
                            Tag = $"0x{directSeed.Tag:X4}",
                            directSeed.Name,
                        },
                        ExactSeedNameCandidates = exactSeedCandidates.Values
                            .OrderBy(x => x.Index)
                            .Select(x => new
                            {
                                x.Index,
                                Tag = $"0x{x.Tag:X4}",
                                x.Name,
                                x.ParentIndex,
                            }).ToList(),
                        UniqueExactNameLink = alternateLinks.TryGetValue(id, out var linked) ? new
                        {
                            linked.Index,
                            Tag = $"0x{linked.Tag:X4}",
                            linked.Name,
                            linked.ParentIndex,
                        } : null,
                        PathSamples = pathSamples.TryGetValue(id, out var paths) ? paths : new List<string>(),
                    });
                }

                var collisionGroups = alternateLinks
                    .GroupBy(x => x.Value.Index)
                    .Where(g => g.Count() > 1)
                    .ToList();
                var collisionTargets = collisionGroups.Count;
                var collidingIds = collisionGroups
                    .SelectMany(g => g.Select(x => x.Key))
                    .ToHashSet();

                var uniqueBijectionLinks = alternateLinks
                    .Where(x => !collidingIds.Contains(x.Key))
                    .ToDictionary(x => x.Key, x => x.Value);

                report.Rsc8AnimationBoneNameAnchorTotal = anchorSet.Count;
                report.Rsc8AnimationBoneNameAnchorObserved = anchorObserved;
                report.Rsc8AnimationBoneNameAnchorExactMatches = anchorExact;
                report.Rsc8AnimationBoneNameAlternateTotal = alternateSet.Count;
                report.Rsc8AnimationBoneNameAlternateObserved = alternateSet.Count(id => nameCounts.ContainsKey(id));
                report.Rsc8AnimationBoneNameExactAlternateLinks = alternateLinks.Count;
                report.Rsc8AnimationBoneNameUniqueAlternateLinks = uniqueBijectionLinks.Count;
                report.Rsc8AnimationBoneNameAmbiguousAlternateIds = ambiguousAlternateIds.Count;
                report.Rsc8AnimationBoneNameCollisionTargets = collisionTargets;
                report.Rsc8AnimationBoneNameRemainingAlternateIds = alternateSet.Count - uniqueBijectionLinks.Count;
                report.Rsc8AnimationBoneNameCensusWritten = true;

                var probe = new
                {
                    Format = "CTB-RSC8-ANIMATION-BONE-NAME-CENSUS-v1",
                    report.PedName,
                    BodyAnimation = bodyEntry?.Name,
                    BodySignature = bodyEntry != null ? $"0x{bodyEntry.Signature:X8}" : null,
                    RotationNamespace = new
                    {
                        Total = rotationSet.Count,
                        Anchors = anchorSet.Count,
                        Alternates = alternateSet.Count,
                    },
                    Scan = new
                    {
                        YftEntriesTotal = entries.Count,
                        SkeletonsLoaded = report.Rsc8AnimationBoneNameSkeletonsLoaded,
                        Errors = report.Rsc8AnimationBoneNameErrors,
                    },
                    Calibration = new
                    {
                        AnchorTotal = anchorSet.Count,
                        AnchorObserved = anchorObserved,
                        AnchorExactNameMatches = anchorExact,
                    },
                    AlternateNameBridge = new
                    {
                        AlternateTotal = alternateSet.Count,
                        AlternateObserved = report.Rsc8AnimationBoneNameAlternateObserved,
                        ExactAlternateLinks = alternateLinks.Count,
                        UniqueBijectionLinks = uniqueBijectionLinks.Count,
                        AmbiguousAlternateIds = ambiguousAlternateIds.Count,
                        CollisionTargets = collisionTargets,
                        RemainingAlternateIds = report.Rsc8AnimationBoneNameRemainingAlternateIds,
                        CompleteBijectionCandidate =
                            uniqueBijectionLinks.Count == alternateSet.Count &&
                            collisionTargets == 0 &&
                            ambiguousAlternateIds.Count == 0,
                    },
                    UniqueLinkMap = uniqueBijectionLinks
                        .OrderBy(x => x.Key)
                        .Select(x => new
                        {
                            AnimationBoneId = $"0x{x.Key:X4}",
                            SeedIndex = x.Value.Index,
                            SeedTag = $"0x{x.Value.Tag:X4}",
                            SeedName = x.Value.Name,
                            SeedParentIndex = x.Value.ParentIndex,
                        }).ToList(),
                    Evidence = evidenceRows,
                    Note = "Diagnostic only. Exact name evidence is calibrated against the 46 known native-tag anchors. Alternate IDs are linked only by exact case-insensitive bone-name equality to a unique seed-only deer bone; no fuzzy or positional mapping is promoted in v0.7.34.",
                };

                File.WriteAllText(
                    probePath,
                    JsonSerializer.Serialize(probe, new JsonSerializerOptions { WriteIndented = true }));

                log?.Invoke(
                    $"[RDR-ANIM] RSC8 animation BoneId name census result: skeletons={report.Rsc8AnimationBoneNameSkeletonsLoaded:N0}/{entries.Count:N0}, " +
                    $"anchors={anchorExact:N0}/{anchorSet.Count:N0} exact ({anchorObserved:N0} observed), " +
                    $"alternatesObserved={report.Rsc8AnimationBoneNameAlternateObserved:N0}/{alternateSet.Count:N0}, " +
                    $"exactLinks={alternateLinks.Count:N0}, uniqueLinks={uniqueBijectionLinks.Count:N0}/{alternateSet.Count:N0}, " +
                    $"ambiguous={ambiguousAlternateIds.Count:N0}, collisions={collisionTargets:N0}, " +
                    $"remaining={report.Rsc8AnimationBoneNameRemainingAlternateIds:N0}, errors={report.Rsc8AnimationBoneNameErrors:N0}");

                foreach (var link in uniqueBijectionLinks.OrderBy(x => x.Key).Take(24))
                {
                    log?.Invoke(
                        $"[RDR-ANIM] bone-name-link anim=0x{link.Key:X4} -> seedIndex={link.Value.Index:N0} " +
                        $"seedTag=0x{link.Value.Tag:X4} name={link.Value.Name}");
                }

                log?.Invoke($"[RDR-ANIM] RSC8 ANIMATION BONE NAME CENSUS REPORT: {probePath}");
            }
            catch (Exception ex)
            {
                report.Rsc8AnimationBoneNameCensusWritten = false;
                report.Rsc8AnimationBoneNameErrors++;
                report.Rsc8AnimationBoneNameError = ex.Message;
                log?.Invoke($"[RDR-ANIM] RSC8 ANIMATION BONE NAME CENSUS ERROR: {ex.GetType().Name}: {ex.Message}");
            }
        }


        private static void WriteRsc8AnimationPositionSignatureProbe(
            Rdr2AnimationDiscoveryReport report,
            SkeletonIR seedSourceSkeleton,
            Action<string> log)
        {
            if (report == null || seedSourceSkeleton == null ||
                !report.AuthoritativeGaitMegaAuthoritative ||
                !report.Rsc8MappingNamespaceProbeWritten)
                return;

            try
            {
                const float anchorTolerance = 0.001f;
                const float staticTolerance = 0.0001f;

                var outputPath = report.OutputPath;
                if (string.IsNullOrWhiteSpace(outputPath))
                    throw new InvalidOperationException("Animation report output path is empty.");

                const string animationsSuffix = ".animations.json";
                var prefix = outputPath.EndsWith(animationsSuffix, StringComparison.OrdinalIgnoreCase)
                    ? outputPath.Substring(0, outputPath.Length - animationsSuffix.Length)
                    : outputPath;
                var probePath = prefix + ".rsc8-animation-position-signature-probe.json";

                var canonicalRefs = report.AuthoritativeGaitMegaCanonicalMappings
                    .Where(x => x != null)
                    .SelectMany(x => x.AnimationHashes ?? new List<string>())
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var canonicalEntries = canonicalRefs
                    .Select(reference =>
                    {
                        var normalized = NormalizeAnimationLeaf(reference);
                        return report.AnimationEntries
                            .Where(x => x?.RuntimeAnimation != null &&
                                report.AuthoritativeGaitMegaPaths.Contains(x.SourcePath, StringComparer.OrdinalIgnoreCase) &&
                                string.Equals(NormalizeAnimationLeaf(x.Name), normalized, StringComparison.OrdinalIgnoreCase))
                            .OrderByDescending(x => x.RuntimeAnimation?.BoneIds.Items?.Length ?? 0)
                            .FirstOrDefault();
                    })
                    .Where(x => x?.RuntimeAnimation?.BoneIds.Items != null)
                    .Distinct()
                    .ToList();

                var bodyEntry = canonicalEntries
                    .OrderByDescending(x => x.RuntimeAnimation.BoneIds.Items.Length)
                    .ThenByDescending(x => x.Tracks)
                    .FirstOrDefault();
                if (bodyEntry?.RuntimeAnimation == null)
                    throw new InvalidOperationException("Canonical body animation was unavailable.");

                var anim = bodyEntry.RuntimeAnimation;
                var ids = anim.BoneIds.Items ?? Array.Empty<Rsc8AnimBoneId>();
                var rotationIds = ids
                    .Where(x => x.TypeId == 1 && x.TrackId == 1)
                    .Select(x => x.BoneId)
                    .Distinct()
                    .ToHashSet();
                var seedByTag = seedSourceSkeleton.Bones
                    .GroupBy(x => x.Tag)
                    .ToDictionary(g => g.Key, g => g.OrderBy(x => x.Index).ToList());
                var seedTags = seedByTag.Keys.ToHashSet();
                var anchors = rotationIds.Where(seedTags.Contains).ToHashSet();
                var alternates = rotationIds.Where(x => !seedTags.Contains(x)).ToHashSet();
                var seedOnlyBones = seedSourceSkeleton.Bones
                    .Where(x => !rotationIds.Contains(x.Tag))
                    .OrderBy(x => x.Index)
                    .ToList();

                Vector4? EvaluateTrack(int trackIndex, int frameIndex)
                {
                    var sequences = anim.Sequences.Items;
                    if (sequences == null || sequences.Length == 0) return null;
                    var sequenceSize = Math.Max(1, (int)anim.SequenceSize);
                    var sequenceIndex = Math.Min(sequences.Length - 1, Math.Max(0, frameIndex) / sequenceSize);
                    var localFrame = Math.Max(0, frameIndex) % sequenceSize;
                    var seq = sequences[sequenceIndex];
                    if (seq?.Tracks == null || trackIndex < 0 || trackIndex >= seq.Tracks.Length) return null;
                    localFrame = Math.Min(localFrame, Math.Max(0, seq.FrameCount - 1));
                    var track = seq.Tracks[trackIndex];
                    if (track == null) return null;
                    var value = track.EvaluateVector(localFrame);
                    return IsFinite(value) ? value : null;
                }

                List<string> ChannelTypes(int trackIndex)
                {
                    var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var seq in anim.Sequences.Items ?? Array.Empty<Rsc8AnimSequence>())
                    {
                        if (seq?.Tracks == null || trackIndex < 0 || trackIndex >= seq.Tracks.Length) continue;
                        var track = seq.Tracks[trackIndex];
                        if (track?.Channels == null) continue;
                        foreach (var channel in track.Channels)
                            if (channel != null) result.Add(channel.Type.ToString());
                    }
                    return result.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
                }

                float Dist3(Vector4 a, Vector4 b)
                {
                    var dx = a.X - b.X;
                    var dy = a.Y - b.Y;
                    var dz = a.Z - b.Z;
                    return MathF.Sqrt(dx * dx + dy * dy + dz * dz);
                }

                float DistToBone(Vector4 value, BoneIR bone)
                {
                    var dx = value.X - bone.Position.X;
                    var dy = value.Y - bone.Position.Y;
                    var dz = value.Z - bone.Position.Z;
                    return MathF.Sqrt(dx * dx + dy * dy + dz * dz);
                }

                var sampleFrames = new[]
                {
                    0,
                    Math.Max(0, anim.FrameCount / 2),
                    Math.Max(0, anim.FrameCount - 1),
                }.Distinct().ToArray();

                var positionTrackIndexes = Enumerable.Range(0, ids.Length)
                    .Where(i => ids[i].TypeId == 0 && ids[i].TrackId == 0)
                    .ToList();

                var rawRows = new List<Dictionary<string, object>>();
                var anchorDistances = new List<float>();
                var candidateTargets = new Dictionary<int, List<ushort>>();
                var alternateCandidates = new Dictionary<ushort, int>();
                var staticAlternateRows = 0;

                foreach (var trackIndex in positionTrackIndexes)
                {
                    var id = ids[trackIndex].BoneId;
                    var samples = sampleFrames
                        .Select(frame => new { Frame = frame, Value = EvaluateTrack(trackIndex, frame) })
                        .ToList();
                    var finiteSamples = samples.Where(x => x.Value.HasValue).ToList();
                    var first = finiteSamples.FirstOrDefault()?.Value;
                    var staticDelta = 0.0f;
                    if (finiteSamples.Count > 1)
                    {
                        for (var i = 0; i < finiteSamples.Count; i++)
                            for (var j = i + 1; j < finiteSamples.Count; j++)
                                staticDelta = Math.Max(staticDelta, Dist3(finiteSamples[i].Value.Value, finiteSamples[j].Value.Value));
                    }
                    var isStatic = finiteSamples.Count == sampleFrames.Length && staticDelta <= staticTolerance;
                    var isAnchor = anchors.Contains(id);
                    var isAlternate = alternates.Contains(id);
                    BoneIR anchorBone = null;
                    float? anchorDistance = null;
                    if (isAnchor && first.HasValue && seedByTag.TryGetValue(id, out var anchorBones) && anchorBones.Count > 0)
                    {
                        anchorBone = anchorBones[0];
                        anchorDistance = DistToBone(first.Value, anchorBone);
                        anchorDistances.Add(anchorDistance.Value);
                    }

                    BoneIR nearest = null;
                    BoneIR second = null;
                    float nearestDistance = float.PositiveInfinity;
                    float secondDistance = float.PositiveInfinity;
                    if (isAlternate && first.HasValue)
                    {
                        foreach (var bone in seedOnlyBones)
                        {
                            var d = DistToBone(first.Value, bone);
                            if (d < nearestDistance)
                            {
                                second = nearest;
                                secondDistance = nearestDistance;
                                nearest = bone;
                                nearestDistance = d;
                            }
                            else if (d < secondDistance)
                            {
                                second = bone;
                                secondDistance = d;
                            }
                        }
                        if (isStatic) staticAlternateRows++;
                    }

                    rawRows.Add(new Dictionary<string, object>
                    {
                        ["TrackIndex"] = trackIndex,
                        ["BoneId"] = $"0x{id:X4}",
                        ["Kind"] = isAnchor ? "anchor" : isAlternate ? "alternate" : "other",
                        ["ChannelTypes"] = ChannelTypes(trackIndex),
                        ["SampleFrames"] = samples.Select(x => x.Frame).ToList(),
                        ["Samples"] = samples.Select(x => x.Value.HasValue ? new { x.Value.Value.X, x.Value.Value.Y, x.Value.Value.Z, x.Value.Value.W } : null).ToList(),
                        ["StaticDeltaXYZ"] = staticDelta,
                        ["StaticWithin1e4"] = isStatic,
                        ["AnchorSeedIndex"] = anchorBone?.Index ?? -1,
                        ["AnchorSeedName"] = anchorBone?.Name,
                        ["AnchorDistanceXYZ"] = anchorDistance,
                        ["NearestSeedOnlyIndex"] = nearest?.Index ?? -1,
                        ["NearestSeedOnlyName"] = nearest?.Name,
                        ["NearestSeedOnlyTag"] = nearest != null ? $"0x{nearest.Tag:X4}" : null,
                        ["NearestDistanceXYZ"] = float.IsFinite(nearestDistance) ? nearestDistance : null,
                        ["SecondSeedOnlyIndex"] = second?.Index ?? -1,
                        ["SecondSeedOnlyName"] = second?.Name,
                        ["SecondDistanceXYZ"] = float.IsFinite(secondDistance) ? secondDistance : null,
                    });
                }

                var anchorRows = rawRows.Where(x => string.Equals(x["Kind"] as string, "anchor", StringComparison.Ordinal)).ToList();
                var anchorMatches = rawRows.Count(x =>
                    string.Equals(x["Kind"] as string, "anchor", StringComparison.Ordinal) &&
                    x["AnchorDistanceXYZ"] is float d && d <= anchorTolerance);
                var anchorMax = anchorDistances.Count > 0 ? anchorDistances.Max() : float.PositiveInfinity;
                var calibrated = anchorRows.Count >= 5 && anchorMatches == anchorRows.Count && anchorMax <= anchorTolerance;
                var calibratedThreshold = calibrated ? Math.Max(anchorTolerance, anchorMax * 5.0f) : anchorTolerance;

                foreach (var row in rawRows.Where(x => string.Equals(x["Kind"] as string, "alternate", StringComparison.Ordinal)))
                {
                    if (!calibrated || !(row["StaticWithin1e4"] is bool st && st)) continue;
                    if (!(row["NearestSeedOnlyIndex"] is int nearestIndex) || nearestIndex < 0) continue;
                    if (!(row["NearestDistanceXYZ"] is float nearestDistance) || nearestDistance > calibratedThreshold) continue;
                    if (!(row["SecondDistanceXYZ"] is float secondDistance) || secondDistance - nearestDistance <= calibratedThreshold) continue;
                    var idText = row["BoneId"] as string;
                    if (string.IsNullOrWhiteSpace(idText) || !ushort.TryParse(idText.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var id)) continue;
                    alternateCandidates[id] = nearestIndex;
                    if (!candidateTargets.TryGetValue(nearestIndex, out var list))
                    {
                        list = new List<ushort>();
                        candidateTargets[nearestIndex] = list;
                    }
                    list.Add(id);
                }

                var collisionTargets = candidateTargets.Count(x => x.Value.Count > 1);
                var uniqueLinks = alternateCandidates.Count(x => candidateTargets.TryGetValue(x.Value, out var list) && list.Count == 1);
                var linkedSeedIndexes = alternateCandidates
                    .Where(x => candidateTargets.TryGetValue(x.Value, out var list) && list.Count == 1)
                    .Select(x => x.Value)
                    .ToHashSet();
                var residualAlternates = alternates
                    .Where(id => !alternateCandidates.TryGetValue(id, out var idx) || !candidateTargets.TryGetValue(idx, out var list) || list.Count != 1)
                    .OrderBy(x => x)
                    .ToList();
                var residualSeed = seedOnlyBones.Where(x => !linkedSeedIndexes.Contains(x.Index)).ToList();

                var probe = new
                {
                    Format = "CTB-RSC8-ANIMATION-POSITION-SIGNATURE-PROBE-v1",
                    report.PedName,
                    BodyAnimation = bodyEntry.Name,
                    BodySignature = $"0x{bodyEntry.Signature:X8}",
                    BodyFrames = anim.FrameCount,
                    RotationNamespace = new
                    {
                        Total = rotationIds.Count,
                        Anchors = anchors.Count,
                        Alternates = alternates.Count,
                        SeedOnlyBones = seedOnlyBones.Count,
                    },
                    PositionTracks = new
                    {
                        Rows = positionTrackIndexes.Count,
                        AnchorRows = anchorRows.Count,
                        AlternateRows = rawRows.Count(x => string.Equals(x["Kind"] as string, "alternate", StringComparison.Ordinal)),
                        StaticAlternateRows = staticAlternateRows,
                    },
                    Calibration = new
                    {
                        AnchorTolerance = anchorTolerance,
                        StaticTolerance = staticTolerance,
                        AnchorMatches = anchorMatches,
                        AnchorRows = anchorRows.Count,
                        AnchorMaxDistance = float.IsFinite(anchorMax) ? anchorMax : (float?)null,
                        Calibrated = calibrated,
                        CandidateDistanceThreshold = calibratedThreshold,
                    },
                    CandidateBridge = new
                    {
                        CandidateLinks = alternateCandidates.Count,
                        UniqueLinks = uniqueLinks,
                        CollisionTargets = collisionTargets,
                        RemainingAlternateIds = residualAlternates.Count,
                        RemainingSeedBones = residualSeed.Count,
                        ResidualAlternateIds = residualAlternates.Select(x => $"0x{x:X4}").ToList(),
                        ResidualSeedBones = residualSeed.Select(x => new { x.Index, Tag = $"0x{x.Tag:X4}", x.Name, x.ParentIndex }).ToList(),
                    },
                    Rows = rawRows,
                    Rule = "Diagnostic only. Promote no mapping unless anchor calibration passes and candidate links are independently validated.",
                };

                File.WriteAllText(probePath, JsonSerializer.Serialize(probe, new JsonSerializerOptions { WriteIndented = true }));

                report.Rsc8AnimationPositionSignatureProbePath = probePath;
                report.Rsc8AnimationPositionSignatureProbeWritten = true;
                report.Rsc8AnimationPositionRows = positionTrackIndexes.Count;
                report.Rsc8AnimationPositionAnchorRows = anchorRows.Count;
                report.Rsc8AnimationPositionAnchorMatches = anchorMatches;
                report.Rsc8AnimationPositionAnchorMaxDistance = float.IsFinite(anchorMax) ? anchorMax : 0.0f;
                report.Rsc8AnimationPositionAlternateRows = rawRows.Count(x => string.Equals(x["Kind"] as string, "alternate", StringComparison.Ordinal));
                report.Rsc8AnimationPositionStaticAlternateRows = staticAlternateRows;
                report.Rsc8AnimationPositionCandidateLinks = alternateCandidates.Count;
                report.Rsc8AnimationPositionUniqueAlternateLinks = uniqueLinks;
                report.Rsc8AnimationPositionCollisionTargets = collisionTargets;
                report.Rsc8AnimationPositionRemainingAlternateIds = residualAlternates.Count;
                report.Rsc8AnimationPositionRemainingSeedBones = residualSeed.Count;
                report.Rsc8AnimationPositionCalibrated = calibrated;

                log?.Invoke(
                    $"[RDR-ANIM] RSC8 animation position signature probe: rows={positionTrackIndexes.Count:N0}, " +
                    $"anchors={anchorMatches:N0}/{anchorRows.Count:N0}, anchorMax={report.Rsc8AnimationPositionAnchorMaxDistance:G6}, " +
                    $"alternates={report.Rsc8AnimationPositionAlternateRows:N0}, staticAlt={staticAlternateRows:N0}, " +
                    $"candidateLinks={alternateCandidates.Count:N0}, uniqueLinks={uniqueLinks:N0}, collisions={collisionTargets:N0}, " +
                    $"remainingAlt={residualAlternates.Count:N0}, remainingSeed={residualSeed.Count:N0}, calibrated={(calibrated ? "YES" : "NO")}");
                log?.Invoke($"[RDR-ANIM] RSC8 ANIMATION POSITION SIGNATURE REPORT: {probePath}");
            }
            catch (Exception ex)
            {
                report.Rsc8AnimationPositionSignatureProbeWritten = false;
                report.Rsc8AnimationPositionErrors++;
                report.Rsc8AnimationPositionError = $"{ex.GetType().Name}: {ex.Message}";
                log?.Invoke($"[RDR-ANIM] RSC8 ANIMATION POSITION SIGNATURE PROBE ERROR: {report.Rsc8AnimationPositionError}");
            }
        }


        private static void WriteRsc8AnimationGlobalPositionAssignmentProbe(
            Rdr2AnimationDiscoveryReport report,
            SkeletonIR seedSourceSkeleton,
            Action<string> log)
        {
            if (report == null || seedSourceSkeleton == null ||
                !report.AuthoritativeGaitMegaAuthoritative ||
                !report.Rsc8MappingNamespaceProbeWritten ||
                !report.Rsc8AnimationPositionSignatureProbeWritten)
                return;

            try
            {
                const float anchorTolerance = 0.0025f;
                const float staticTolerance = 0.0001f;
                const double nearestEpsilon = 1e-6;
                const double ambiguityEpsilon = 0.0001;

                var outputPath = report.OutputPath;
                if (string.IsNullOrWhiteSpace(outputPath))
                    throw new InvalidOperationException("Animation report output path is empty.");

                const string animationsSuffix = ".animations.json";
                var prefix = outputPath.EndsWith(animationsSuffix, StringComparison.OrdinalIgnoreCase)
                    ? outputPath.Substring(0, outputPath.Length - animationsSuffix.Length)
                    : outputPath;
                var probePath = prefix + ".rsc8-animation-global-position-assignment-probe.json";

                var canonicalRefs = report.AuthoritativeGaitMegaCanonicalMappings
                    .Where(x => x != null)
                    .SelectMany(x => x.AnimationHashes ?? new List<string>())
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var canonicalEntries = canonicalRefs
                    .Select(reference =>
                    {
                        var normalized = NormalizeAnimationLeaf(reference);
                        return report.AnimationEntries
                            .Where(x => x?.RuntimeAnimation != null &&
                                report.AuthoritativeGaitMegaPaths.Contains(x.SourcePath, StringComparer.OrdinalIgnoreCase) &&
                                string.Equals(NormalizeAnimationLeaf(x.Name), normalized, StringComparison.OrdinalIgnoreCase))
                            .OrderByDescending(x => x.RuntimeAnimation?.BoneIds.Items?.Length ?? 0)
                            .FirstOrDefault();
                    })
                    .Where(x => x?.RuntimeAnimation?.BoneIds.Items != null)
                    .Distinct()
                    .ToList();

                var bodyEntry = canonicalEntries
                    .OrderByDescending(x => x.RuntimeAnimation.BoneIds.Items.Length)
                    .ThenByDescending(x => x.Tracks)
                    .FirstOrDefault();
                if (bodyEntry?.RuntimeAnimation == null)
                    throw new InvalidOperationException("Canonical body animation was unavailable.");

                var anim = bodyEntry.RuntimeAnimation;
                var ids = anim.BoneIds.Items ?? Array.Empty<Rsc8AnimBoneId>();
                var rotationIds = ids
                    .Where(x => x.TypeId == 1 && x.TrackId == 1)
                    .Select(x => x.BoneId)
                    .Distinct()
                    .ToHashSet();
                var seedByTag = seedSourceSkeleton.Bones
                    .GroupBy(x => x.Tag)
                    .ToDictionary(g => g.Key, g => g.OrderBy(x => x.Index).ToList());
                var seedTags = seedByTag.Keys.ToHashSet();
                var anchors = rotationIds.Where(seedTags.Contains).ToHashSet();
                var alternates = rotationIds.Where(x => !seedTags.Contains(x)).ToHashSet();
                var seedOnlyBones = seedSourceSkeleton.Bones
                    .Where(x => !rotationIds.Contains(x.Tag))
                    .OrderBy(x => x.Index)
                    .ToList();

                Vector4? EvaluateTrack(int trackIndex, int frameIndex)
                {
                    var sequences = anim.Sequences.Items;
                    if (sequences == null || sequences.Length == 0) return null;
                    var sequenceSize = Math.Max(1, (int)anim.SequenceSize);
                    var sequenceIndex = Math.Min(sequences.Length - 1, Math.Max(0, frameIndex) / sequenceSize);
                    var localFrame = Math.Max(0, frameIndex) % sequenceSize;
                    var seq = sequences[sequenceIndex];
                    if (seq?.Tracks == null || trackIndex < 0 || trackIndex >= seq.Tracks.Length) return null;
                    localFrame = Math.Min(localFrame, Math.Max(0, seq.FrameCount - 1));
                    var track = seq.Tracks[trackIndex];
                    if (track == null) return null;
                    var value = track.EvaluateVector(localFrame);
                    return IsFinite(value) ? value : null;
                }

                double DistToBone(Vector4 value, BoneIR bone)
                {
                    var dx = (double)value.X - bone.Position.X;
                    var dy = (double)value.Y - bone.Position.Y;
                    var dz = (double)value.Z - bone.Position.Z;
                    return Math.Sqrt(dx * dx + dy * dy + dz * dz);
                }

                double Dist3(Vector4 a, Vector4 b)
                {
                    var dx = (double)a.X - b.X;
                    var dy = (double)a.Y - b.Y;
                    var dz = (double)a.Z - b.Z;
                    return Math.Sqrt(dx * dx + dy * dy + dz * dz);
                }

                bool IsFiniteDouble(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

                int[] SolveRectangularAssignment(double[,] cost)
                {
                    var n = cost.GetLength(0);
                    var m = cost.GetLength(1);
                    if (n == 0) return Array.Empty<int>();
                    if (n > m) throw new InvalidOperationException($"Assignment requires rows <= columns, got {n} > {m}.");

                    var u = new double[n + 1];
                    var v = new double[m + 1];
                    var p = new int[m + 1];
                    var way = new int[m + 1];

                    for (var i = 1; i <= n; i++)
                    {
                        p[0] = i;
                        var j0 = 0;
                        var minv = Enumerable.Repeat(double.PositiveInfinity, m + 1).ToArray();
                        var used = new bool[m + 1];
                        do
                        {
                            used[j0] = true;
                            var i0 = p[j0];
                            var delta = double.PositiveInfinity;
                            var j1 = 0;
                            for (var j = 1; j <= m; j++)
                            {
                                if (used[j]) continue;
                                var cur = cost[i0 - 1, j - 1] - u[i0] - v[j];
                                if (cur < minv[j])
                                {
                                    minv[j] = cur;
                                    way[j] = j0;
                                }
                                if (minv[j] < delta)
                                {
                                    delta = minv[j];
                                    j1 = j;
                                }
                            }
                            if (!IsFiniteDouble(delta))
                                throw new InvalidOperationException("Assignment solver encountered a non-finite delta.");
                            for (var j = 0; j <= m; j++)
                            {
                                if (used[j])
                                {
                                    u[p[j]] += delta;
                                    v[j] -= delta;
                                }
                                else
                                {
                                    minv[j] -= delta;
                                }
                            }
                            j0 = j1;
                        }
                        while (p[j0] != 0);

                        do
                        {
                            var j1 = way[j0];
                            p[j0] = p[j1];
                            j0 = j1;
                        }
                        while (j0 != 0);
                    }

                    var assignment = Enumerable.Repeat(-1, n).ToArray();
                    for (var j = 1; j <= m; j++)
                        if (p[j] > 0 && p[j] <= n) assignment[p[j] - 1] = j - 1;
                    return assignment;
                }

                double Median(List<double> values)
                {
                    if (values == null || values.Count == 0) return 0.0;
                    var sorted = values.OrderBy(x => x).ToList();
                    var mid = sorted.Count / 2;
                    return sorted.Count % 2 == 0 ? (sorted[mid - 1] + sorted[mid]) * 0.5 : sorted[mid];
                }

                var sampleFrames = new[]
                {
                    0,
                    Math.Max(0, anim.FrameCount / 2),
                    Math.Max(0, anim.FrameCount - 1),
                }.Distinct().ToArray();

                var positionTrackIndexes = Enumerable.Range(0, ids.Length)
                    .Where(i => ids[i].TypeId == 0 && ids[i].TrackId == 0)
                    .ToList();

                var anchorCalibration = new List<object>();
                var anchorDistances = new List<double>();
                var anchorRows = 0;
                var anchorMatches = 0;
                var rootAnchorRowsExcluded = 0;

                var alternateRows = new List<(ushort BoneId, int TrackIndex, Vector4 Position, double StaticDelta)>();
                foreach (var trackIndex in positionTrackIndexes)
                {
                    var id = ids[trackIndex].BoneId;
                    var samples = sampleFrames.Select(f => EvaluateTrack(trackIndex, f)).ToList();
                    if (samples.Any(x => !x.HasValue)) continue;
                    var first = samples[0].Value;
                    var staticDelta = 0.0;
                    for (var i = 0; i < samples.Count; i++)
                        for (var j = i + 1; j < samples.Count; j++)
                            staticDelta = Math.Max(staticDelta, Dist3(samples[i].Value, samples[j].Value));

                    if (anchors.Contains(id) && seedByTag.TryGetValue(id, out var anchorBones) && anchorBones.Count > 0)
                    {
                        var bone = anchorBones[0];
                        var distance = DistToBone(first, bone);
                        if (id == 0)
                        {
                            rootAnchorRowsExcluded++;
                            anchorCalibration.Add(new
                            {
                                BoneId = $"0x{id:X4}",
                                bone.Index,
                                bone.Name,
                                DistanceXYZ = distance,
                                StaticDeltaXYZ = staticDelta,
                                Included = false,
                                Reason = "root-motion position track",
                            });
                        }
                        else
                        {
                            anchorRows++;
                            anchorDistances.Add(distance);
                            if (distance <= anchorTolerance) anchorMatches++;
                            anchorCalibration.Add(new
                            {
                                BoneId = $"0x{id:X4}",
                                bone.Index,
                                bone.Name,
                                DistanceXYZ = distance,
                                StaticDeltaXYZ = staticDelta,
                                Included = true,
                                Matches = distance <= anchorTolerance,
                            });
                        }
                    }

                    if (alternates.Contains(id) && staticDelta <= staticTolerance)
                        alternateRows.Add((id, trackIndex, first, staticDelta));
                }

                alternateRows = alternateRows
                    .GroupBy(x => x.BoneId)
                    .Select(g => g.OrderBy(x => x.TrackIndex).First())
                    .OrderBy(x => x.BoneId)
                    .ToList();

                var anchorMax = anchorDistances.Count > 0 ? anchorDistances.Max() : double.PositiveInfinity;
                var anchorMedian = anchorDistances.Count > 0 ? Median(anchorDistances) : double.PositiveInfinity;
                var calibrated = anchorRows >= 5 && anchorMatches == anchorRows && anchorMax <= anchorTolerance;

                var n = alternateRows.Count;
                var m = seedOnlyBones.Count;
                if (n > m)
                    throw new InvalidOperationException($"Static alternate rows ({n}) exceed seed-only bones ({m}).");

                var cost = new double[n, m];
                for (var i = 0; i < n; i++)
                    for (var j = 0; j < m; j++)
                        cost[i, j] = DistToBone(alternateRows[i].Position, seedOnlyBones[j]);

                var assignment = SolveRectangularAssignment(cost);
                var assignedDistances = new List<double>();
                var resultRows = new List<object>();
                var assignedSeedIndexes = new HashSet<int>();
                var assignedNearest = 0;
                var ambiguousRows = 0;
                var within0025 = 0;
                var within005 = 0;
                var within010 = 0;

                for (var i = 0; i < n; i++)
                {
                    var assignedColumn = assignment[i];
                    if (assignedColumn < 0 || assignedColumn >= m) continue;
                    var assignedBone = seedOnlyBones[assignedColumn];
                    assignedSeedIndexes.Add(assignedBone.Index);
                    var assignedDistance = cost[i, assignedColumn];
                    assignedDistances.Add(assignedDistance);

                    var ordered = Enumerable.Range(0, m)
                        .Select(j => new { Column = j, Distance = cost[i, j] })
                        .OrderBy(x => x.Distance)
                        .ThenBy(x => seedOnlyBones[x.Column].Index)
                        .ToList();
                    var best = ordered[0];
                    var second = ordered.Count > 1 ? ordered[1] : null;
                    var bestBone = seedOnlyBones[best.Column];
                    var secondBone = second != null ? seedOnlyBones[second.Column] : null;
                    var margin = second != null ? second.Distance - best.Distance : double.PositiveInfinity;
                    var nearEquivalentCount = ordered.Count(x => x.Distance <= best.Distance + ambiguityEpsilon);
                    var isAssignedNearest = assignedDistance <= best.Distance + nearestEpsilon;
                    if (isAssignedNearest) assignedNearest++;
                    if (nearEquivalentCount > 1) ambiguousRows++;
                    if (assignedDistance <= 0.0025) within0025++;
                    if (assignedDistance <= 0.0050) within005++;
                    if (assignedDistance <= 0.0100) within010++;

                    resultRows.Add(new
                    {
                        BoneId = $"0x{alternateRows[i].BoneId:X4}",
                        alternateRows[i].TrackIndex,
                        Position = new { alternateRows[i].Position.X, alternateRows[i].Position.Y, alternateRows[i].Position.Z },
                        alternateRows[i].StaticDelta,
                        AssignedSeedIndex = assignedBone.Index,
                        AssignedSeedTag = $"0x{assignedBone.Tag:X4}",
                        AssignedSeedName = assignedBone.Name,
                        AssignedSeedParentIndex = assignedBone.ParentIndex,
                        AssignedDistanceXYZ = assignedDistance,
                        AssignedIsNearest = isAssignedNearest,
                        BestSeedIndex = bestBone.Index,
                        BestSeedTag = $"0x{bestBone.Tag:X4}",
                        BestSeedName = bestBone.Name,
                        BestDistanceXYZ = best.Distance,
                        SecondSeedIndex = secondBone?.Index ?? -1,
                        SecondSeedTag = secondBone != null ? $"0x{secondBone.Tag:X4}" : null,
                        SecondSeedName = secondBone?.Name,
                        SecondDistanceXYZ = second?.Distance,
                        BestSecondMargin = IsFiniteDouble(margin) ? margin : (double?)null,
                        NearEquivalentSeedCandidatesWithin1e4 = nearEquivalentCount,
                    });
                }

                var unmatchedSeed = seedOnlyBones.Where(x => !assignedSeedIndexes.Contains(x.Index)).ToList();
                var positionAlternateIds = alternateRows.Select(x => x.BoneId).ToHashSet();
                var missingAlternateIds = alternates.Where(x => !positionAlternateIds.Contains(x)).OrderBy(x => x).ToList();
                var assignmentTotal = assignedDistances.Sum();
                var assignmentMean = assignedDistances.Count > 0 ? assignedDistances.Average() : 0.0;
                var assignmentMedian = Median(assignedDistances);
                var assignmentMax = assignedDistances.Count > 0 ? assignedDistances.Max() : 0.0;

                var probe = new
                {
                    Format = "CTB-RSC8-ANIMATION-GLOBAL-POSITION-ASSIGNMENT-PROBE-v1",
                    report.PedName,
                    BodyAnimation = bodyEntry.Name,
                    BodySignature = $"0x{bodyEntry.Signature:X8}",
                    BodyFrames = anim.FrameCount,
                    Namespace = new
                    {
                        RotationIds = rotationIds.Count,
                        Anchors = anchors.Count,
                        Alternates = alternates.Count,
                        StaticAlternatePositionRows = alternateRows.Count,
                        SeedOnlyBones = seedOnlyBones.Count,
                        MissingAlternatePositionIds = missingAlternateIds.Select(x => $"0x{x:X4}").ToList(),
                    },
                    Calibration = new
                    {
                        NonRootAnchorTolerance = anchorTolerance,
                        StaticTolerance = staticTolerance,
                        RootAnchorRowsExcluded = rootAnchorRowsExcluded,
                        NonRootAnchorRows = anchorRows,
                        NonRootAnchorMatches = anchorMatches,
                        NonRootAnchorMaxDistance = IsFiniteDouble(anchorMax) ? anchorMax : (double?)null,
                        NonRootAnchorMedianDistance = IsFiniteDouble(anchorMedian) ? anchorMedian : (double?)null,
                        Calibrated = calibrated,
                        Rows = anchorCalibration,
                    },
                    GlobalAssignment = new
                    {
                        Algorithm = "rectangular Hungarian minimum-total-Euclidean-distance",
                        Rows = n,
                        Columns = m,
                        AssignedRows = assignedDistances.Count,
                        AssignedNearestRows = assignedNearest,
                        AmbiguousRowsWithin1e4OfBest = ambiguousRows,
                        Within0_0025 = within0025,
                        Within0_0050 = within005,
                        Within0_0100 = within010,
                        TotalDistance = assignmentTotal,
                        MeanDistance = assignmentMean,
                        MedianDistance = assignmentMedian,
                        MaxDistance = assignmentMax,
                        UnmatchedSeedBones = unmatchedSeed.Select(x => new { x.Index, Tag = $"0x{x.Tag:X4}", x.Name, x.ParentIndex }).ToList(),
                    },
                    Rows = resultRows,
                    Rule = "Diagnostic only. A one-to-one minimum-cost assignment is not an authoritative BoneId resolver. Use it only to measure whether the static position sets are globally compatible and where ambiguity remains.",
                };

                File.WriteAllText(probePath, JsonSerializer.Serialize(probe, new JsonSerializerOptions { WriteIndented = true }));

                report.Rsc8AnimationGlobalPositionProbePath = probePath;
                report.Rsc8AnimationGlobalPositionProbeWritten = true;
                report.Rsc8AnimationGlobalPositionAnchorRows = anchorRows;
                report.Rsc8AnimationGlobalPositionAnchorMatches = anchorMatches;
                report.Rsc8AnimationGlobalPositionAnchorMaxDistance = IsFiniteDouble(anchorMax) ? (float)anchorMax : 0.0f;
                report.Rsc8AnimationGlobalPositionCalibrated = calibrated;
                report.Rsc8AnimationGlobalPositionAlternateRows = alternateRows.Count;
                report.Rsc8AnimationGlobalPositionSeedBones = seedOnlyBones.Count;
                report.Rsc8AnimationGlobalPositionAssignedRows = assignedDistances.Count;
                report.Rsc8AnimationGlobalPositionAssignedNearest = assignedNearest;
                report.Rsc8AnimationGlobalPositionAmbiguousRows = ambiguousRows;
                report.Rsc8AnimationGlobalPositionWithin0025 = within0025;
                report.Rsc8AnimationGlobalPositionWithin0050 = within005;
                report.Rsc8AnimationGlobalPositionWithin0100 = within010;
                report.Rsc8AnimationGlobalPositionMissingAlternateIds = missingAlternateIds.Count;
                report.Rsc8AnimationGlobalPositionUnmatchedSeedBones = unmatchedSeed.Count;
                report.Rsc8AnimationGlobalPositionMeanDistance = (float)assignmentMean;
                report.Rsc8AnimationGlobalPositionMedianDistance = (float)assignmentMedian;
                report.Rsc8AnimationGlobalPositionMaxDistance = (float)assignmentMax;

                log?.Invoke(
                    $"[RDR-ANIM] RSC8 global position assignment probe: nonRootAnchors={anchorMatches:N0}/{anchorRows:N0}, " +
                    $"anchorMax={report.Rsc8AnimationGlobalPositionAnchorMaxDistance:G6}, calibrated={(calibrated ? "YES" : "NO")}, " +
                    $"rows={alternateRows.Count:N0}x{seedOnlyBones.Count:N0}, assigned={assignedDistances.Count:N0}, " +
                    $"assignedNearest={assignedNearest:N0}, ambiguous={ambiguousRows:N0}, within2.5mm={within0025:N0}, " +
                    $"within5mm={within005:N0}, within10mm={within010:N0}, mean={assignmentMean:G6}, median={assignmentMedian:G6}, max={assignmentMax:G6}, " +
                    $"missingAlt={missingAlternateIds.Count:N0}, unmatchedSeed={unmatchedSeed.Count:N0}");
                log?.Invoke($"[RDR-ANIM] RSC8 GLOBAL POSITION ASSIGNMENT REPORT: {probePath}");
            }
            catch (Exception ex)
            {
                report.Rsc8AnimationGlobalPositionProbeWritten = false;
                report.Rsc8AnimationGlobalPositionErrors++;
                report.Rsc8AnimationGlobalPositionError = $"{ex.GetType().Name}: {ex.Message}";
                log?.Invoke($"[RDR-ANIM] RSC8 GLOBAL POSITION ASSIGNMENT PROBE ERROR: {report.Rsc8AnimationGlobalPositionError}");
            }
        }



        private static void WriteRsc8StaticRotationBindPoseProbe(
            Rdr2AnimationDiscoveryReport report,
            SkeletonIR seedSourceSkeleton,
            Action<string> log)
        {
            if (report == null || seedSourceSkeleton == null ||
                !report.AuthoritativeGaitMegaAuthoritative ||
                !report.Rsc8MappingNamespaceProbeWritten ||
                !report.Rsc8AnimationTemporalRotationFingerprintWritten)
                return;

            try
            {
                const double quaternionNormEpsilon = 1e-10;
                const double unitLikeTolerance = 0.05;
                const double cachedQuaternionNormSqTolerance = 0.001;
                const double staticAngularEpsilon = 1e-6;
                const double nearEquivalentAngleRad = 0.001;
                const double looseEquivalentAngleRad = 0.01;

                var outputPath = report.OutputPath;
                if (string.IsNullOrWhiteSpace(outputPath))
                    throw new InvalidOperationException("Animation report output path is empty.");

                const string animationsSuffix = ".animations.json";
                var prefix = outputPath.EndsWith(animationsSuffix, StringComparison.OrdinalIgnoreCase)
                    ? outputPath.Substring(0, outputPath.Length - animationsSuffix.Length)
                    : outputPath;
                var probePath = prefix + ".rsc8-animation-static-rotation-bind-probe.json";

                var canonicalRefs = report.AuthoritativeGaitMegaCanonicalMappings
                    .Where(x => x != null)
                    .SelectMany(x => x.AnimationHashes ?? new List<string>())
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var canonicalEntries = canonicalRefs
                    .Select(reference =>
                    {
                        var normalized = NormalizeAnimationLeaf(reference);
                        return report.AnimationEntries
                            .Where(x => x?.RuntimeAnimation != null &&
                                report.AuthoritativeGaitMegaPaths.Contains(x.SourcePath, StringComparer.OrdinalIgnoreCase) &&
                                string.Equals(NormalizeAnimationLeaf(x.Name), normalized, StringComparison.OrdinalIgnoreCase))
                            .OrderByDescending(x => x.RuntimeAnimation?.BoneIds.Items?.Length ?? 0)
                            .ThenByDescending(x => x.Tracks)
                            .FirstOrDefault();
                    })
                    .Where(x => x?.RuntimeAnimation?.BoneIds.Items != null)
                    .Distinct()
                    .ToList();

                var bodyEntry = canonicalEntries
                    .OrderByDescending(x => x.RuntimeAnimation.BoneIds.Items.Length)
                    .ThenByDescending(x => x.Tracks)
                    .FirstOrDefault();
                if (bodyEntry?.RuntimeAnimation == null)
                    throw new InvalidOperationException("Canonical body animation was unavailable.");

                var anim = bodyEntry.RuntimeAnimation;
                var ids = anim.BoneIds.Items ?? Array.Empty<Rsc8AnimBoneId>();
                var rotationTrackIndexes = Enumerable.Range(0, ids.Length)
                    .Where(i => ids[i].TypeId == 1 && ids[i].TrackId == 1)
                    .ToList();
                var rotationIds = rotationTrackIndexes
                    .Select(i => ids[i].BoneId)
                    .Distinct()
                    .ToHashSet();
                var seedByTag = seedSourceSkeleton.Bones
                    .GroupBy(x => x.Tag)
                    .ToDictionary(g => g.Key, g => g.OrderBy(x => x.Index).ToList());
                var seedTags = seedByTag.Keys.ToHashSet();
                var alternates = rotationIds.Where(x => !seedTags.Contains(x)).ToHashSet();
                var seedOnlyBones = seedSourceSkeleton.Bones
                    .Where(x => !rotationIds.Contains(x.Tag))
                    .OrderBy(x => x.Index)
                    .ToList();

                bool IsFiniteDouble(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

                double Clamp(double value, double min, double max)
                {
                    if (value < min) return min;
                    if (value > max) return max;
                    return value;
                }

                double[] NormalizeQuaternion(double x, double y, double z, double w)
                {
                    if (!IsFiniteDouble(x) || !IsFiniteDouble(y) || !IsFiniteDouble(z) || !IsFiniteDouble(w))
                        return null;
                    var norm = Math.Sqrt(x * x + y * y + z * z + w * w);
                    if (!IsFiniteDouble(norm) || norm <= quaternionNormEpsilon)
                        return null;
                    return new[] { x / norm, y / norm, z / norm, w / norm };
                }

                double Dot4(double[] a, double[] b)
                    => a[0] * b[0] + a[1] * b[1] + a[2] * b[2] + a[3] * b[3];

                double QuaternionAngle(double[] a, double[] b)
                {
                    if (a == null || b == null) return double.PositiveInfinity;
                    var d = Clamp(Math.Abs(Dot4(a, b)), 0.0, 1.0);
                    return 2.0 * Math.Acos(d);
                }

                double[] Conjugate(double[] q)
                    => q == null ? null : new[] { -q[0], -q[1], -q[2], q[3] };

                double[] BoneQuaternion(BoneIR bone, bool inverse)
                {
                    if (bone == null) return null;
                    var q = NormalizeQuaternion(
                        bone.Rotation.X,
                        bone.Rotation.Y,
                        bone.Rotation.Z,
                        bone.Rotation.W);
                    return inverse ? Conjugate(q) : q;
                }

                double Median(IEnumerable<double> values)
                {
                    var sorted = (values ?? Enumerable.Empty<double>())
                        .Where(IsFiniteDouble)
                        .OrderBy(x => x)
                        .ToList();
                    if (sorted.Count == 0) return double.PositiveInfinity;
                    var mid = sorted.Count / 2;
                    return sorted.Count % 2 == 0
                        ? (sorted[mid - 1] + sorted[mid]) * 0.5
                        : sorted[mid];
                }

                Vector4? EvaluateVectorTrack(int trackIndex, int frameIndex)
                {
                    var sequences = anim.Sequences.Items;
                    if (sequences == null || sequences.Length == 0) return null;
                    var sequenceSize = Math.Max(1, (int)anim.SequenceSize);
                    var sequenceIndex = Math.Min(sequences.Length - 1, Math.Max(0, frameIndex) / sequenceSize);
                    var localFrame = Math.Max(0, frameIndex) % sequenceSize;
                    var seq = sequences[sequenceIndex];
                    if (seq?.Tracks == null || trackIndex < 0 || trackIndex >= seq.Tracks.Length) return null;
                    localFrame = Math.Min(localFrame, Math.Max(0, seq.FrameCount - 1));
                    var track = seq.Tracks[trackIndex];
                    if (track == null) return null;
                    var value = track.EvaluateVector(localFrame);
                    return IsFinite(value) ? value : null;
                }

                var cachedQuaternionQuantizationClamps = 0;
                var cachedQuaternionMaxXyzNormSq = 0.0;
                var decoderPaths = new HashSet<string>(StringComparer.Ordinal);

                double[] EvaluateQuaternionTrack(int trackIndex, int frameIndex, out string decoderPath)
                {
                    decoderPath = null;
                    var sequences = anim.Sequences.Items;
                    if (sequences == null || sequences.Length == 0) return null;
                    var sequenceSize = Math.Max(1, (int)anim.SequenceSize);
                    var sequenceIndex = Math.Min(sequences.Length - 1, Math.Max(0, frameIndex) / sequenceSize);
                    var localFrame = Math.Max(0, frameIndex) % sequenceSize;
                    var seq = sequences[sequenceIndex];
                    if (seq?.Tracks == null || trackIndex < 0 || trackIndex >= seq.Tracks.Length) return null;
                    localFrame = Math.Min(localFrame, Math.Max(0, seq.FrameCount - 1));
                    var track = seq.Tracks[trackIndex];
                    if (track == null) return null;

                    var raw = track.EvaluateVector(localFrame);
                    if (!IsFinite(raw)) return null;

                    var channelTypeNames = track.Channels == null
                        ? new List<string>()
                        : track.Channels
                            .Where(x => x != null)
                            .Select(x => x.Type.ToString())
                            .Distinct(StringComparer.OrdinalIgnoreCase)
                            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                            .ToList();
                    var hasCachedQuaternion = channelTypeNames.Any(x =>
                        x.StartsWith("CachedQuaternion", StringComparison.OrdinalIgnoreCase));
                    var hasStaticQuaternion = channelTypeNames.Any(x =>
                        string.Equals(x, "StaticQuaternion", StringComparison.OrdinalIgnoreCase));

                    double x = raw.X;
                    double y = raw.Y;
                    double z = raw.Z;
                    double w = raw.W;

                    if (hasCachedQuaternion)
                    {
                        if (Math.Abs(w) > 1e-6)
                            throw new InvalidDataException(
                                $"Cached quaternion track {trackIndex} returned unexpected W={w:R}; expected omitted W payload.");

                        var xyzSq = x * x + y * y + z * z;
                        if (!IsFiniteDouble(xyzSq))
                            throw new InvalidDataException(
                                $"Cached quaternion track {trackIndex} has non-finite XYZ norm^2={xyzSq:R}.");

                        cachedQuaternionMaxXyzNormSq = Math.Max(cachedQuaternionMaxXyzNormSq, xyzSq);

                        if (xyzSq > 1.0 + cachedQuaternionNormSqTolerance)
                            throw new InvalidDataException(
                                $"Cached quaternion track {trackIndex} has invalid XYZ norm^2={xyzSq:R}; tolerance={cachedQuaternionNormSqTolerance:R}.");

                        if (xyzSq > 1.0)
                        {
                            var invLength = 1.0 / Math.Sqrt(xyzSq);
                            x *= invLength;
                            y *= invLength;
                            z *= invLength;
                            xyzSq = 1.0;
                            cachedQuaternionQuantizationClamps++;
                        }

                        w = Math.Sqrt(Math.Max(0.0, 1.0 - xyzSq));
                        decoderPath = "Rsc8AnimTrack.EvaluateVector + CachedQuaternion1 implied +W hemisphere";
                    }
                    else if (hasStaticQuaternion)
                    {
                        decoderPath = "Rsc8AnimTrack.EvaluateVector + StaticQuaternion";
                    }
                    else
                    {
                        var payloadNorm = Math.Sqrt(x * x + y * y + z * z + w * w);
                        if (!IsFiniteDouble(payloadNorm) || Math.Abs(payloadNorm - 1.0) > unitLikeTolerance)
                            throw new InvalidDataException(
                                $"Rotation track {trackIndex} has unsupported channel types [{string.Join(",", channelTypeNames)}] and non-unit payload norm {payloadNorm:R}.");
                        decoderPath = "Rsc8AnimTrack.EvaluateVector + already-unit rotation payload";
                    }

                    var decoded = NormalizeQuaternion(x, y, z, w);
                    if (decoded != null && !string.IsNullOrWhiteSpace(decoderPath))
                        decoderPaths.Add(decoderPath);
                    return decoded;
                }

                int[] SolveRectangularAssignment(double[,] cost)
                {
                    var n = cost.GetLength(0);
                    var m = cost.GetLength(1);
                    if (n == 0) return Array.Empty<int>();
                    if (n > m) throw new InvalidOperationException($"Assignment requires rows <= columns, got {n} > {m}.");

                    var u = new double[n + 1];
                    var v = new double[m + 1];
                    var p = new int[m + 1];
                    var way = new int[m + 1];

                    for (var i = 1; i <= n; i++)
                    {
                        p[0] = i;
                        var j0 = 0;
                        var minv = Enumerable.Repeat(double.PositiveInfinity, m + 1).ToArray();
                        var used = new bool[m + 1];

                        do
                        {
                            used[j0] = true;
                            var i0 = p[j0];
                            var delta = double.PositiveInfinity;
                            var j1 = 0;

                            for (var j = 1; j <= m; j++)
                            {
                                if (used[j]) continue;
                                var cur = cost[i0 - 1, j - 1] - u[i0] - v[j];
                                if (cur < minv[j])
                                {
                                    minv[j] = cur;
                                    way[j] = j0;
                                }
                                if (minv[j] < delta)
                                {
                                    delta = minv[j];
                                    j1 = j;
                                }
                            }

                            if (!IsFiniteDouble(delta))
                                throw new InvalidOperationException("Assignment solver encountered a non-finite delta.");

                            for (var j = 0; j <= m; j++)
                            {
                                if (used[j])
                                {
                                    u[p[j]] += delta;
                                    v[j] -= delta;
                                }
                                else
                                {
                                    minv[j] -= delta;
                                }
                            }

                            j0 = j1;
                        }
                        while (p[j0] != 0);

                        do
                        {
                            var j1 = way[j0];
                            p[j0] = p[j1];
                            j0 = j1;
                        }
                        while (j0 != 0);
                    }

                    var assignment = Enumerable.Repeat(-1, n).ToArray();
                    for (var j = 1; j <= m; j++)
                        if (p[j] > 0 && p[j] <= n)
                            assignment[p[j] - 1] = j - 1;
                    return assignment;
                }

                var sampleFrames = new[]
                {
                    0,
                    Math.Max(0, anim.FrameCount / 2),
                    Math.Max(0, anim.FrameCount - 1),
                }.Distinct().ToArray();

                var staticRows = new List<(
                    ushort BoneId,
                    int TrackIndex,
                    double[] Quaternion,
                    double StaticDeltaRad,
                    bool IsDirectAnchor,
                    BoneIR DirectBone,
                    string DecoderPath,
                    int PositionTrackIndex,
                    Vector4? Position,
                    double? PositionStaticDelta)>();

                foreach (var trackIndex in rotationTrackIndexes)
                {
                    var id = ids[trackIndex];
                    var samples = new List<double[]>();
                    var trackPaths = new HashSet<string>(StringComparer.Ordinal);

                    foreach (var frame in sampleFrames)
                    {
                        var q = EvaluateQuaternionTrack(trackIndex, frame, out var path);
                        if (!string.IsNullOrWhiteSpace(path)) trackPaths.Add(path);
                        if (q == null)
                        {
                            samples.Clear();
                            break;
                        }
                        samples.Add(q);
                    }

                    if (samples.Count == 0) continue;

                    var maxDelta = 0.0;
                    for (var i = 0; i < samples.Count; i++)
                        for (var j = i + 1; j < samples.Count; j++)
                            maxDelta = Math.Max(maxDelta, QuaternionAngle(samples[i], samples[j]));

                    var isStatic = maxDelta <= staticAngularEpsilon;
                    if (!isStatic) continue;

                    var isDirectAnchor = seedByTag.TryGetValue(id.BoneId, out var directBones) && directBones.Count > 0;
                    var directBone = isDirectAnchor ? directBones[0] : null;

                    var positionTrackIndex = -1;
                    for (var j = 0; j < ids.Length; j++)
                    {
                        var candidate = ids[j];
                        if (candidate.BoneId == id.BoneId && candidate.TypeId == 0 && candidate.TrackId == 0)
                        {
                            positionTrackIndex = j;
                            break;
                        }
                    }

                    Vector4? position = null;
                    double? positionStaticDelta = null;
                    if (positionTrackIndex >= 0)
                    {
                        var values = sampleFrames.Select(f => EvaluateVectorTrack(positionTrackIndex, f)).ToList();
                        if (values.All(x => x.HasValue))
                        {
                            position = values[0].Value;
                            var pDelta = 0.0;
                            for (var a = 0; a < values.Count; a++)
                            {
                                for (var b = a + 1; b < values.Count; b++)
                                {
                                    var pa = values[a].Value;
                                    var pb = values[b].Value;
                                    var dx = (double)pa.X - pb.X;
                                    var dy = (double)pa.Y - pb.Y;
                                    var dz = (double)pa.Z - pb.Z;
                                    pDelta = Math.Max(pDelta, Math.Sqrt(dx * dx + dy * dy + dz * dz));
                                }
                            }
                            positionStaticDelta = pDelta;
                        }
                    }

                    staticRows.Add((
                        id.BoneId,
                        trackIndex,
                        samples[0],
                        maxDelta,
                        isDirectAnchor,
                        directBone,
                        string.Join(" | ", trackPaths.OrderBy(x => x, StringComparer.Ordinal)),
                        positionTrackIndex,
                        position,
                        positionStaticDelta));
                }

                var staticAnchorRows = staticRows
                    .Where(x => x.IsDirectAnchor && x.DirectBone != null)
                    .ToList();
                if (staticAnchorRows.Count == 0)
                    throw new InvalidOperationException("No static direct-tag rotation anchors were available for bind-pose calibration.");

                var directAnchorAngles = staticAnchorRows
                    .Select(x => QuaternionAngle(x.Quaternion, BoneQuaternion(x.DirectBone, false)))
                    .ToList();
                var inverseAnchorAngles = staticAnchorRows
                    .Select(x => QuaternionAngle(x.Quaternion, BoneQuaternion(x.DirectBone, true)))
                    .ToList();

                var directMedian = Median(directAnchorAngles);
                var inverseMedian = Median(inverseAnchorAngles);
                var directMax = directAnchorAngles.Where(IsFiniteDouble).DefaultIfEmpty(double.PositiveInfinity).Max();
                var inverseMax = inverseAnchorAngles.Where(IsFiniteDouble).DefaultIfEmpty(double.PositiveInfinity).Max();

                var useInverseConvention =
                    inverseMedian < directMedian - 1e-12 ||
                    (Math.Abs(inverseMedian - directMedian) <= 1e-12 && inverseMax < directMax);
                var conventionName = useInverseConvention ? "inverse(conjugate) seed local rest quaternion" : "seed local rest quaternion";

                var anchorCalibration = new List<object>();
                var anchorCorrectTop1 = 0;
                var anchorCorrectTop3 = 0;
                var chosenAnchorAngles = new List<double>();

                foreach (var row in staticAnchorRows)
                {
                    var directAngle = QuaternionAngle(row.Quaternion, BoneQuaternion(row.DirectBone, false));
                    var inverseAngle = QuaternionAngle(row.Quaternion, BoneQuaternion(row.DirectBone, true));
                    var chosenAngle = useInverseConvention ? inverseAngle : directAngle;
                    chosenAnchorAngles.Add(chosenAngle);

                    var ranked = seedSourceSkeleton.Bones
                        .Select(b => new
                        {
                            Bone = b,
                            Angle = QuaternionAngle(row.Quaternion, BoneQuaternion(b, useInverseConvention)),
                        })
                        .OrderBy(x => x.Angle)
                        .ThenBy(x => x.Bone.Index)
                        .ToList();

                    var correctRank = ranked.FindIndex(x => x.Bone.Index == row.DirectBone.Index) + 1;
                    if (correctRank == 1) anchorCorrectTop1++;
                    if (correctRank > 0 && correctRank <= 3) anchorCorrectTop3++;

                    anchorCalibration.Add(new
                    {
                        BoneId = $"0x{row.BoneId:X4}",
                        row.TrackIndex,
                        SeedIndex = row.DirectBone.Index,
                        SeedTag = $"0x{row.DirectBone.Tag:X4}",
                        SeedName = row.DirectBone.Name,
                        DecoderPath = row.DecoderPath,
                        StaticDeltaRad = row.StaticDeltaRad,
                        DirectAngleDeg = directAngle * 180.0 / Math.PI,
                        InverseAngleDeg = inverseAngle * 180.0 / Math.PI,
                        ChosenAngleDeg = chosenAngle * 180.0 / Math.PI,
                        CorrectRank = correctRank,
                        BestSeedIndex = ranked[0].Bone.Index,
                        BestSeedTag = $"0x{ranked[0].Bone.Tag:X4}",
                        BestSeedName = ranked[0].Bone.Name,
                        BestAngleDeg = ranked[0].Angle * 180.0 / Math.PI,
                        Top3 = ranked.Take(3).Select(x => new
                        {
                            Index = x.Bone.Index,
                            Tag = $"0x{x.Bone.Tag:X4}",
                            Name = x.Bone.Name,
                            AngleDeg = x.Angle * 180.0 / Math.PI,
                        }).ToList(),
                    });
                }

                var staticAlternateRows = staticRows
                    .Where(x => !x.IsDirectAnchor && alternates.Contains(x.BoneId))
                    .OrderBy(x => x.BoneId)
                    .ToList();
                var staticAlternateIds = staticAlternateRows.Select(x => x.BoneId).ToHashSet();
                var missingStaticAlternateIds = alternates
                    .Where(x => !staticAlternateIds.Contains(x))
                    .OrderBy(x => x)
                    .ToList();

                var n = staticAlternateRows.Count;
                var m = seedOnlyBones.Count;
                var cost = new double[n, m];

                for (var i = 0; i < n; i++)
                {
                    for (var j = 0; j < m; j++)
                    {
                        cost[i, j] = QuaternionAngle(
                            staticAlternateRows[i].Quaternion,
                            BoneQuaternion(seedOnlyBones[j], useInverseConvention));
                    }
                }

                var assignment = SolveRectangularAssignment(cost);
                var assignedNearest = 0;
                var ambiguousRows = 0;
                var assignedAngles = new List<double>();
                var assignedSeedIndexes = new HashSet<int>();
                var resultRows = new List<object>();

                for (var i = 0; i < n; i++)
                {
                    var assignedColumn = assignment[i];
                    if (assignedColumn < 0 || assignedColumn >= m) continue;

                    var assignedBone = seedOnlyBones[assignedColumn];
                    var assignedAngle = cost[i, assignedColumn];
                    assignedAngles.Add(assignedAngle);
                    assignedSeedIndexes.Add(assignedBone.Index);

                    var ranked = Enumerable.Range(0, m)
                        .Select(j => new
                        {
                            Column = j,
                            Bone = seedOnlyBones[j],
                            Angle = cost[i, j],
                        })
                        .OrderBy(x => x.Angle)
                        .ThenBy(x => x.Bone.Index)
                        .ToList();

                    var best = ranked[0];
                    var second = ranked.Count > 1 ? ranked[1] : null;
                    var margin = second != null ? second.Angle - best.Angle : double.PositiveInfinity;
                    var nearEquivalent = ranked.Count(x => x.Angle <= best.Angle + nearEquivalentAngleRad);
                    var looseEquivalent = ranked.Count(x => x.Angle <= best.Angle + looseEquivalentAngleRad);
                    var isNearest = assignedBone.Index == best.Bone.Index;
                    if (isNearest) assignedNearest++;
                    if (nearEquivalent > 1) ambiguousRows++;

                    var positionValue = staticAlternateRows[i].Position;
                    resultRows.Add(new
                    {
                        BoneId = $"0x{staticAlternateRows[i].BoneId:X4}",
                        TrackIndex = staticAlternateRows[i].TrackIndex,
                        DecoderPath = staticAlternateRows[i].DecoderPath,
                        StaticDeltaRad = staticAlternateRows[i].StaticDeltaRad,
                        Quaternion = staticAlternateRows[i].Quaternion,
                        PositionTrackIndex = staticAlternateRows[i].PositionTrackIndex,
                        Position = positionValue.HasValue
                            ? new[] { (double)positionValue.Value.X, (double)positionValue.Value.Y, (double)positionValue.Value.Z }
                            : null,
                        PositionStaticDelta = staticAlternateRows[i].PositionStaticDelta,
                        AssignedSeedIndex = assignedBone.Index,
                        AssignedSeedTag = $"0x{assignedBone.Tag:X4}",
                        AssignedSeedName = assignedBone.Name,
                        AssignedSeedParentIndex = assignedBone.ParentIndex,
                        AssignedAngleDeg = assignedAngle * 180.0 / Math.PI,
                        AssignedIsRotationNearest = isNearest,
                        BestSeedIndex = best.Bone.Index,
                        BestSeedTag = $"0x{best.Bone.Tag:X4}",
                        BestSeedName = best.Bone.Name,
                        BestAngleDeg = best.Angle * 180.0 / Math.PI,
                        SecondSeedIndex = second?.Bone.Index ?? -1,
                        SecondSeedTag = second != null ? $"0x{second.Bone.Tag:X4}" : null,
                        SecondSeedName = second?.Bone.Name,
                        SecondAngleDeg = second?.Angle * 180.0 / Math.PI,
                        BestSecondMarginDeg = IsFiniteDouble(margin) ? margin * 180.0 / Math.PI : (double?)null,
                        NearEquivalentCandidatesWithin0_001Rad = nearEquivalent,
                        NearEquivalentCandidatesWithin0_01Rad = looseEquivalent,
                        Top5 = ranked.Take(5).Select(x => new
                        {
                            Index = x.Bone.Index,
                            Tag = $"0x{x.Bone.Tag:X4}",
                            Name = x.Bone.Name,
                            ParentIndex = x.Bone.ParentIndex,
                            AngleDeg = x.Angle * 180.0 / Math.PI,
                        }).ToList(),
                    });
                }

                var unmatchedSeed = seedOnlyBones
                    .Where(x => !assignedSeedIndexes.Contains(x.Index))
                    .Select(x => new
                    {
                        x.Index,
                        Tag = $"0x{x.Tag:X4}",
                        x.Name,
                        x.ParentIndex,
                    })
                    .ToList();

                var chosenMedian = Median(chosenAnchorAngles);
                var chosenMax = chosenAnchorAngles.Where(IsFiniteDouble).DefaultIfEmpty(0.0).Max();
                var assignmentMean = assignedAngles.Count > 0 ? assignedAngles.Average() : 0.0;
                var assignmentMedian = Median(assignedAngles);
                var assignmentMax = assignedAngles.Count > 0 ? assignedAngles.Max() : 0.0;

                var probe = new
                {
                    Format = "CTB-RSC8-STATIC-ROTATION-BIND-PROBE-v1",
                    report.PedName,
                    BodyAnimation = bodyEntry.Name,
                    BodySignature = $"0x{bodyEntry.Signature:X8}",
                    BodyFrames = anim.FrameCount,
                    QuaternionConvention = conventionName,
                    Decoder = new
                    {
                        QuaternionDecoderPaths = decoderPaths.OrderBy(x => x, StringComparer.Ordinal).ToList(),
                        CachedQuaternionQuantizationClamps = cachedQuaternionQuantizationClamps,
                        CachedQuaternionMaxXyzNormSq = cachedQuaternionMaxXyzNormSq,
                    },
                    Namespace = new
                    {
                        RotationIds = rotationIds.Count,
                        StaticRotationRows = staticRows.Count,
                        StaticDirectAnchors = staticAnchorRows.Count,
                        Alternates = alternates.Count,
                        StaticAlternateRows = staticAlternateRows.Count,
                        SeedOnlyBones = seedOnlyBones.Count,
                        MissingStaticAlternateIds = missingStaticAlternateIds.Select(x => $"0x{x:X4}").ToList(),
                    },
                    Calibration = new
                    {
                        DirectConventionMedianDeg = directMedian * 180.0 / Math.PI,
                        DirectConventionMaxDeg = directMax * 180.0 / Math.PI,
                        InverseConventionMedianDeg = inverseMedian * 180.0 / Math.PI,
                        InverseConventionMaxDeg = inverseMax * 180.0 / Math.PI,
                        ChosenConvention = conventionName,
                        StaticAnchorRows = staticAnchorRows.Count,
                        CorrectTop1 = anchorCorrectTop1,
                        CorrectTop3 = anchorCorrectTop3,
                        ChosenMedianAngleDeg = chosenMedian * 180.0 / Math.PI,
                        ChosenMaxAngleDeg = chosenMax * 180.0 / Math.PI,
                        Rows = anchorCalibration,
                    },
                    RotationOnlyAssignment = new
                    {
                        Algorithm = "rectangular Hungarian minimum-total-sign-invariant-quaternion-angle",
                        Rows = n,
                        Columns = m,
                        AssignedRows = assignedAngles.Count,
                        AssignedNearestRows = assignedNearest,
                        AmbiguousRowsWithin0_001RadOfBest = ambiguousRows,
                        MeanAngleDeg = assignmentMean * 180.0 / Math.PI,
                        MedianAngleDeg = assignmentMedian * 180.0 / Math.PI,
                        MaxAngleDeg = assignmentMax * 180.0 / Math.PI,
                        UnmatchedSeedBones = unmatchedSeed,
                    },
                    Rows = resultRows,
                    Rule = "Diagnostic only. Static rotation tracks are compared against seed local rest quaternions only after direct-anchor convention calibration. No alternate mapping is authoritative until anchor ranking and independent position/hierarchy evidence agree.",
                };

                File.WriteAllText(
                    probePath,
                    JsonSerializer.Serialize(
                        probe,
                        new JsonSerializerOptions { WriteIndented = true }));

                report.Rsc8StaticRotationBindProbePath = probePath;
                report.Rsc8StaticRotationBindProbeWritten = true;
                report.Rsc8StaticRotationBindStaticAnchorRows = staticAnchorRows.Count;
                report.Rsc8StaticRotationBindAnchorTop1 = anchorCorrectTop1;
                report.Rsc8StaticRotationBindAnchorTop3 = anchorCorrectTop3;
                report.Rsc8StaticRotationBindAnchorMedianAngleDeg = IsFiniteDouble(chosenMedian) ? (float)(chosenMedian * 180.0 / Math.PI) : 0.0f;
                report.Rsc8StaticRotationBindAnchorMaxAngleDeg = IsFiniteDouble(chosenMax) ? (float)(chosenMax * 180.0 / Math.PI) : 0.0f;
                report.Rsc8StaticRotationBindConvention = conventionName;
                report.Rsc8StaticRotationBindAlternateRows = staticAlternateRows.Count;
                report.Rsc8StaticRotationBindAssignedRows = assignedAngles.Count;
                report.Rsc8StaticRotationBindAssignedNearest = assignedNearest;
                report.Rsc8StaticRotationBindAmbiguousRows = ambiguousRows;
                report.Rsc8StaticRotationBindMissingAlternateIds = missingStaticAlternateIds.Count;

                log?.Invoke(
                    $"[RDR-ANIM] RSC8 static rotation bind probe: staticAnchors={staticAnchorRows.Count:N0}, " +
                    $"anchorTop1={anchorCorrectTop1:N0}/{staticAnchorRows.Count:N0}, " +
                    $"anchorTop3={anchorCorrectTop3:N0}/{staticAnchorRows.Count:N0}, " +
                    $"anchorMedianDeg={report.Rsc8StaticRotationBindAnchorMedianAngleDeg:G6}, " +
                    $"anchorMaxDeg={report.Rsc8StaticRotationBindAnchorMaxAngleDeg:G6}, " +
                    $"convention={conventionName}, staticAlt={staticAlternateRows.Count:N0}/{alternates.Count:N0}, " +
                    $"rotationAssigned={assignedAngles.Count:N0}, assignedNearest={assignedNearest:N0}, " +
                    $"ambiguous={ambiguousRows:N0}, missingAlt={missingStaticAlternateIds.Count:N0}");
                log?.Invoke($"[RDR-ANIM] RSC8 STATIC ROTATION BIND REPORT: {probePath}");
            }
            catch (Exception ex)
            {
                report.Rsc8StaticRotationBindProbeWritten = false;
                report.Rsc8StaticRotationBindErrors++;
                report.Rsc8StaticRotationBindError = $"{ex.GetType().Name}: {ex.Message}";
                log?.Invoke($"[RDR-ANIM] RSC8 STATIC ROTATION BIND PROBE ERROR: {report.Rsc8StaticRotationBindError}");
            }
        }


        private static void WriteRsc8CombinedStaticTransformProbe(
            Rdr2AnimationDiscoveryReport report,
            SkeletonIR seedSourceSkeleton,
            Action<string> log)
        {
            if (report == null || seedSourceSkeleton == null ||
                !report.AuthoritativeGaitMegaAuthoritative ||
                !report.Rsc8AnimationGlobalPositionProbeWritten ||
                !report.Rsc8StaticRotationBindProbeWritten)
                return;

            try
            {
                const double quaternionNormEpsilon = 1e-10;
                const double unitLikeTolerance = 0.05;
                const double cachedQuaternionNormSqTolerance = 0.001;
                const double staticAngularEpsilon = 1e-6;
                const double staticPositionEpsilon = 0.0001;
                const double scoreTieEpsilon = 1e-10;
                const double combinedAmbiguityWindow = 0.01;
                const double calibratedToleranceMultiplier = 1.25;

                var outputPath = report.OutputPath;
                if (string.IsNullOrWhiteSpace(outputPath))
                    throw new InvalidOperationException("Animation report output path is empty.");

                const string animationsSuffix = ".animations.json";
                var prefix = outputPath.EndsWith(animationsSuffix, StringComparison.OrdinalIgnoreCase)
                    ? outputPath.Substring(0, outputPath.Length - animationsSuffix.Length)
                    : outputPath;
                var probePath = prefix + ".rsc8-animation-combined-static-transform-probe.json";

                var canonicalRefs = report.AuthoritativeGaitMegaCanonicalMappings
                    .Where(x => x != null)
                    .SelectMany(x => x.AnimationHashes ?? new List<string>())
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var canonicalEntries = canonicalRefs
                    .Select(reference =>
                    {
                        var normalized = NormalizeAnimationLeaf(reference);
                        return report.AnimationEntries
                            .Where(x => x?.RuntimeAnimation != null &&
                                report.AuthoritativeGaitMegaPaths.Contains(x.SourcePath, StringComparer.OrdinalIgnoreCase) &&
                                string.Equals(NormalizeAnimationLeaf(x.Name), normalized, StringComparison.OrdinalIgnoreCase))
                            .OrderByDescending(x => x.RuntimeAnimation?.BoneIds.Items?.Length ?? 0)
                            .ThenByDescending(x => x.Tracks)
                            .FirstOrDefault();
                    })
                    .Where(x => x?.RuntimeAnimation?.BoneIds.Items != null)
                    .Distinct()
                    .ToList();

                var bodyEntry = canonicalEntries
                    .OrderByDescending(x => x.RuntimeAnimation.BoneIds.Items.Length)
                    .ThenByDescending(x => x.Tracks)
                    .FirstOrDefault();
                if (bodyEntry?.RuntimeAnimation == null)
                    throw new InvalidOperationException("Canonical body animation was unavailable.");

                var anim = bodyEntry.RuntimeAnimation;
                var ids = anim.BoneIds.Items ?? Array.Empty<Rsc8AnimBoneId>();
                var rotationTrackIndexes = Enumerable.Range(0, ids.Length)
                    .Where(i => ids[i].TypeId == 1 && ids[i].TrackId == 1)
                    .ToList();
                var rotationIds = rotationTrackIndexes
                    .Select(i => ids[i].BoneId)
                    .Distinct()
                    .ToHashSet();
                var seedByTag = seedSourceSkeleton.Bones
                    .GroupBy(x => x.Tag)
                    .ToDictionary(g => g.Key, g => g.OrderBy(x => x.Index).ToList());
                var seedTags = seedByTag.Keys.ToHashSet();
                var alternates = rotationIds.Where(x => !seedTags.Contains(x)).ToHashSet();
                var seedOnlyBones = seedSourceSkeleton.Bones
                    .Where(x => !rotationIds.Contains(x.Tag))
                    .OrderBy(x => x.Index)
                    .ToList();

                bool IsFiniteDouble(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

                double Clamp(double value, double min, double max)
                {
                    if (value < min) return min;
                    if (value > max) return max;
                    return value;
                }

                double[] NormalizeQuaternion(double x, double y, double z, double w)
                {
                    if (!IsFiniteDouble(x) || !IsFiniteDouble(y) || !IsFiniteDouble(z) || !IsFiniteDouble(w))
                        return null;
                    var norm = Math.Sqrt(x * x + y * y + z * z + w * w);
                    if (!IsFiniteDouble(norm) || norm <= quaternionNormEpsilon)
                        return null;
                    return new[] { x / norm, y / norm, z / norm, w / norm };
                }

                double Dot4(double[] a, double[] b)
                    => a[0] * b[0] + a[1] * b[1] + a[2] * b[2] + a[3] * b[3];

                double QuaternionAngle(double[] a, double[] b)
                {
                    if (a == null || b == null) return double.PositiveInfinity;
                    var d = Clamp(Math.Abs(Dot4(a, b)), 0.0, 1.0);
                    return 2.0 * Math.Acos(d);
                }

                double[] BoneQuaternion(BoneIR bone)
                {
                    if (bone == null) return null;
                    return NormalizeQuaternion(
                        bone.Rotation.X,
                        bone.Rotation.Y,
                        bone.Rotation.Z,
                        bone.Rotation.W);
                }

                double PositionDistance(Vector4 value, BoneIR bone)
                {
                    if (bone == null) return double.PositiveInfinity;
                    var dx = (double)value.X - bone.Position.X;
                    var dy = (double)value.Y - bone.Position.Y;
                    var dz = (double)value.Z - bone.Position.Z;
                    return Math.Sqrt(dx * dx + dy * dy + dz * dz);
                }

                double VectorPositionDistance(Vector4 a, Vector4 b)
                {
                    var dx = (double)a.X - b.X;
                    var dy = (double)a.Y - b.Y;
                    var dz = (double)a.Z - b.Z;
                    return Math.Sqrt(dx * dx + dy * dy + dz * dz);
                }

                double Median(IEnumerable<double> values)
                {
                    var sorted = (values ?? Enumerable.Empty<double>())
                        .Where(IsFiniteDouble)
                        .OrderBy(x => x)
                        .ToList();
                    if (sorted.Count == 0) return double.PositiveInfinity;
                    var mid = sorted.Count / 2;
                    return sorted.Count % 2 == 0
                        ? (sorted[mid - 1] + sorted[mid]) * 0.5
                        : sorted[mid];
                }

                Vector4? EvaluateVectorTrack(int trackIndex, int frameIndex)
                {
                    var sequences = anim.Sequences.Items;
                    if (sequences == null || sequences.Length == 0) return null;
                    var sequenceSize = Math.Max(1, (int)anim.SequenceSize);
                    var sequenceIndex = Math.Min(sequences.Length - 1, Math.Max(0, frameIndex) / sequenceSize);
                    var localFrame = Math.Max(0, frameIndex) % sequenceSize;
                    var seq = sequences[sequenceIndex];
                    if (seq?.Tracks == null || trackIndex < 0 || trackIndex >= seq.Tracks.Length) return null;
                    localFrame = Math.Min(localFrame, Math.Max(0, seq.FrameCount - 1));
                    var track = seq.Tracks[trackIndex];
                    if (track == null) return null;
                    var value = track.EvaluateVector(localFrame);
                    return IsFinite(value) ? value : null;
                }

                double[] EvaluateQuaternionTrack(int trackIndex, int frameIndex, out string decoderPath)
                {
                    decoderPath = null;
                    var sequences = anim.Sequences.Items;
                    if (sequences == null || sequences.Length == 0) return null;
                    var sequenceSize = Math.Max(1, (int)anim.SequenceSize);
                    var sequenceIndex = Math.Min(sequences.Length - 1, Math.Max(0, frameIndex) / sequenceSize);
                    var localFrame = Math.Max(0, frameIndex) % sequenceSize;
                    var seq = sequences[sequenceIndex];
                    if (seq?.Tracks == null || trackIndex < 0 || trackIndex >= seq.Tracks.Length) return null;
                    localFrame = Math.Min(localFrame, Math.Max(0, seq.FrameCount - 1));
                    var track = seq.Tracks[trackIndex];
                    if (track == null) return null;

                    var raw = track.EvaluateVector(localFrame);
                    if (!IsFinite(raw)) return null;

                    var channelTypeNames = track.Channels == null
                        ? new List<string>()
                        : track.Channels
                            .Where(x => x != null)
                            .Select(x => x.Type.ToString())
                            .Distinct(StringComparer.OrdinalIgnoreCase)
                            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                            .ToList();
                    var hasCachedQuaternion = channelTypeNames.Any(x =>
                        x.StartsWith("CachedQuaternion", StringComparison.OrdinalIgnoreCase));
                    var hasStaticQuaternion = channelTypeNames.Any(x =>
                        string.Equals(x, "StaticQuaternion", StringComparison.OrdinalIgnoreCase));

                    double x = raw.X;
                    double y = raw.Y;
                    double z = raw.Z;
                    double w = raw.W;

                    if (hasCachedQuaternion)
                    {
                        if (Math.Abs(w) > 1e-6)
                            throw new InvalidDataException(
                                $"Cached quaternion track {trackIndex} returned unexpected W={w:R}; expected omitted W payload.");

                        var xyzSq = x * x + y * y + z * z;
                        if (!IsFiniteDouble(xyzSq))
                            throw new InvalidDataException(
                                $"Cached quaternion track {trackIndex} has non-finite XYZ norm^2={xyzSq:R}.");
                        if (xyzSq > 1.0 + cachedQuaternionNormSqTolerance)
                            throw new InvalidDataException(
                                $"Cached quaternion track {trackIndex} has invalid XYZ norm^2={xyzSq:R}; tolerance={cachedQuaternionNormSqTolerance:R}.");
                        if (xyzSq > 1.0)
                        {
                            var invLength = 1.0 / Math.Sqrt(xyzSq);
                            x *= invLength;
                            y *= invLength;
                            z *= invLength;
                            xyzSq = 1.0;
                        }
                        w = Math.Sqrt(Math.Max(0.0, 1.0 - xyzSq));
                        decoderPath = "Rsc8AnimTrack.EvaluateVector + CachedQuaternion1 implied +W hemisphere";
                    }
                    else if (hasStaticQuaternion)
                    {
                        decoderPath = "Rsc8AnimTrack.EvaluateVector + StaticQuaternion";
                    }
                    else
                    {
                        var payloadNorm = Math.Sqrt(x * x + y * y + z * z + w * w);
                        if (!IsFiniteDouble(payloadNorm) || Math.Abs(payloadNorm - 1.0) > unitLikeTolerance)
                            throw new InvalidDataException(
                                $"Rotation track {trackIndex} has unsupported channel types [{string.Join(",", channelTypeNames)}] and non-unit payload norm {payloadNorm:R}.");
                        decoderPath = "Rsc8AnimTrack.EvaluateVector + already-unit rotation payload";
                    }

                    return NormalizeQuaternion(x, y, z, w);
                }

                int[] SolveRectangularAssignment(double[,] cost)
                {
                    var n = cost.GetLength(0);
                    var m = cost.GetLength(1);
                    if (n == 0) return Array.Empty<int>();
                    if (n > m) throw new InvalidOperationException($"Assignment requires rows <= columns, got {n} > {m}.");

                    var u = new double[n + 1];
                    var v = new double[m + 1];
                    var p = new int[m + 1];
                    var way = new int[m + 1];
                    for (var i = 1; i <= n; i++)
                    {
                        p[0] = i;
                        var j0 = 0;
                        var minv = Enumerable.Repeat(double.PositiveInfinity, m + 1).ToArray();
                        var used = new bool[m + 1];
                        do
                        {
                            used[j0] = true;
                            var i0 = p[j0];
                            var delta = double.PositiveInfinity;
                            var j1 = 0;
                            for (var j = 1; j <= m; j++)
                            {
                                if (used[j]) continue;
                                var cur = cost[i0 - 1, j - 1] - u[i0] - v[j];
                                if (cur < minv[j])
                                {
                                    minv[j] = cur;
                                    way[j] = j0;
                                }
                                if (minv[j] < delta)
                                {
                                    delta = minv[j];
                                    j1 = j;
                                }
                            }
                            if (!IsFiniteDouble(delta))
                                throw new InvalidOperationException("Assignment solver encountered a non-finite delta.");
                            for (var j = 0; j <= m; j++)
                            {
                                if (used[j])
                                {
                                    u[p[j]] += delta;
                                    v[j] -= delta;
                                }
                                else
                                {
                                    minv[j] -= delta;
                                }
                            }
                            j0 = j1;
                        }
                        while (p[j0] != 0);
                        do
                        {
                            var j1 = way[j0];
                            p[j0] = p[j1];
                            j0 = j1;
                        }
                        while (j0 != 0);
                    }
                    var assignment = Enumerable.Repeat(-1, n).ToArray();
                    for (var j = 1; j <= m; j++)
                        if (p[j] > 0 && p[j] <= n)
                            assignment[p[j] - 1] = j - 1;
                    return assignment;
                }

                int CompetitionRank(IReadOnlyList<double> values, int candidateIndex, double epsilon)
                {
                    var target = values[candidateIndex];
                    var better = 0;
                    for (var i = 0; i < values.Count; i++)
                        if (values[i] < target - epsilon)
                            better++;
                    return better + 1;
                }

                double[] NormalizedCompetitionRanks(IReadOnlyList<double> values, double epsilon)
                {
                    var denom = Math.Max(1, values.Count - 1);
                    var result = new double[values.Count];
                    for (var i = 0; i < values.Count; i++)
                        result[i] = (CompetitionRank(values, i, epsilon) - 1) / (double)denom;
                    return result;
                }

                var sampleFrames = new[]
                {
                    0,
                    Math.Max(0, anim.FrameCount / 2),
                    Math.Max(0, anim.FrameCount - 1),
                }.Distinct().ToArray();

                var rows = new List<(
                    ushort BoneId,
                    int TrackIndex,
                    double[] Quaternion,
                    double RotationStaticDelta,
                    bool IsDirectAnchor,
                    BoneIR DirectBone,
                    int PositionTrackIndex,
                    Vector4? Position,
                    double? PositionStaticDelta,
                    string DecoderPath)>();

                foreach (var trackIndex in rotationTrackIndexes)
                {
                    var id = ids[trackIndex];
                    var qSamples = new List<double[]>();
                    var decoderPaths = new HashSet<string>(StringComparer.Ordinal);
                    foreach (var frame in sampleFrames)
                    {
                        var q = EvaluateQuaternionTrack(trackIndex, frame, out var path);
                        if (!string.IsNullOrWhiteSpace(path)) decoderPaths.Add(path);
                        if (q == null)
                        {
                            qSamples.Clear();
                            break;
                        }
                        qSamples.Add(q);
                    }
                    if (qSamples.Count == 0) continue;

                    var maxRotationDelta = 0.0;
                    for (var a = 0; a < qSamples.Count; a++)
                        for (var b = a + 1; b < qSamples.Count; b++)
                            maxRotationDelta = Math.Max(maxRotationDelta, QuaternionAngle(qSamples[a], qSamples[b]));
                    if (maxRotationDelta > staticAngularEpsilon) continue;

                    var positionTrackIndex = -1;
                    for (var j = 0; j < ids.Length; j++)
                    {
                        var candidate = ids[j];
                        if (candidate.BoneId == id.BoneId && candidate.TypeId == 0 && candidate.TrackId == 0)
                        {
                            positionTrackIndex = j;
                            break;
                        }
                    }

                    Vector4? position = null;
                    double? positionStaticDelta = null;
                    if (positionTrackIndex >= 0)
                    {
                        var pSamples = sampleFrames.Select(f => EvaluateVectorTrack(positionTrackIndex, f)).ToList();
                        if (pSamples.All(x => x.HasValue))
                        {
                            var pDelta = 0.0;
                            for (var a = 0; a < pSamples.Count; a++)
                                for (var b = a + 1; b < pSamples.Count; b++)
                                    pDelta = Math.Max(pDelta, VectorPositionDistance(pSamples[a].Value, pSamples[b].Value));
                            if (pDelta <= staticPositionEpsilon)
                                position = pSamples[0].Value;
                            positionStaticDelta = pDelta;
                        }
                    }

                    var isDirectAnchor = seedByTag.TryGetValue(id.BoneId, out var directBones) && directBones.Count > 0;
                    rows.Add((
                        id.BoneId,
                        trackIndex,
                        qSamples[0],
                        maxRotationDelta,
                        isDirectAnchor,
                        isDirectAnchor ? directBones[0] : null,
                        positionTrackIndex,
                        position,
                        positionStaticDelta,
                        string.Join(" | ", decoderPaths.OrderBy(x => x, StringComparer.Ordinal))));
                }

                var calibrationRows = rows
                    .Where(x => x.IsDirectAnchor && x.DirectBone != null && x.Position.HasValue)
                    .OrderBy(x => x.BoneId)
                    .ToList();
                if (calibrationRows.Count == 0)
                    throw new InvalidOperationException("No static direct-tag rows had both position and rotation evidence for combined calibration.");

                var weightTrials = new List<object>();
                var selectedWeight = 0.5;
                var selectedTop1 = -1;
                var selectedTop3 = -1;
                var selectedMedianRank = double.PositiveInfinity;
                var selectedMeanRank = double.PositiveInfinity;
                var selectedDistanceFromHalf = double.PositiveInfinity;

                for (var wi = 0; wi <= 20; wi++)
                {
                    var positionWeight = wi / 20.0;
                    var ranks = new List<int>();
                    foreach (var row in calibrationRows)
                    {
                        var posValues = seedSourceSkeleton.Bones
                            .Select(b => PositionDistance(row.Position.Value, b))
                            .ToList();
                        var rotValues = seedSourceSkeleton.Bones
                            .Select(b => QuaternionAngle(row.Quaternion, BoneQuaternion(b)))
                            .ToList();
                        var posRankNorm = NormalizedCompetitionRanks(posValues, 1e-10);
                        var rotRankNorm = NormalizedCompetitionRanks(rotValues, 1e-10);
                        var scores = Enumerable.Range(0, seedSourceSkeleton.Bones.Count)
                            .Select(i => positionWeight * posRankNorm[i] + (1.0 - positionWeight) * rotRankNorm[i])
                            .ToList();
                        var correctColumn = seedSourceSkeleton.Bones.FindIndex(b => b.Index == row.DirectBone.Index);
                        ranks.Add(CompetitionRank(scores, correctColumn, scoreTieEpsilon));
                    }

                    var top1 = ranks.Count(x => x == 1);
                    var top3 = ranks.Count(x => x <= 3);
                    var medianRank = Median(ranks.Select(x => (double)x));
                    var meanRank = ranks.Average();
                    var distanceFromHalf = Math.Abs(positionWeight - 0.5);
                    weightTrials.Add(new
                    {
                        PositionWeight = positionWeight,
                        RotationWeight = 1.0 - positionWeight,
                        Top1 = top1,
                        Top3 = top3,
                        MedianCorrectRank = medianRank,
                        MeanCorrectRank = meanRank,
                    });

                    var better =
                        top1 > selectedTop1 ||
                        (top1 == selectedTop1 && top3 > selectedTop3) ||
                        (top1 == selectedTop1 && top3 == selectedTop3 && medianRank < selectedMedianRank - 1e-12) ||
                        (top1 == selectedTop1 && top3 == selectedTop3 && Math.Abs(medianRank - selectedMedianRank) <= 1e-12 && meanRank < selectedMeanRank - 1e-12) ||
                        (top1 == selectedTop1 && top3 == selectedTop3 && Math.Abs(medianRank - selectedMedianRank) <= 1e-12 && Math.Abs(meanRank - selectedMeanRank) <= 1e-12 && distanceFromHalf < selectedDistanceFromHalf - 1e-12);
                    if (better)
                    {
                        selectedWeight = positionWeight;
                        selectedTop1 = top1;
                        selectedTop3 = top3;
                        selectedMedianRank = medianRank;
                        selectedMeanRank = meanRank;
                        selectedDistanceFromHalf = distanceFromHalf;
                    }
                }

                var calibrationResultRows = new List<object>();
                var calibrationPositionDistances = new List<double>();
                var calibrationRotationAngles = new List<double>();
                foreach (var row in calibrationRows)
                {
                    var posValues = seedSourceSkeleton.Bones
                        .Select(b => PositionDistance(row.Position.Value, b))
                        .ToList();
                    var rotValues = seedSourceSkeleton.Bones
                        .Select(b => QuaternionAngle(row.Quaternion, BoneQuaternion(b)))
                        .ToList();
                    var posRankNorm = NormalizedCompetitionRanks(posValues, 1e-10);
                    var rotRankNorm = NormalizedCompetitionRanks(rotValues, 1e-10);
                    var scores = Enumerable.Range(0, seedSourceSkeleton.Bones.Count)
                        .Select(i => selectedWeight * posRankNorm[i] + (1.0 - selectedWeight) * rotRankNorm[i])
                        .ToList();
                    var correctColumn = seedSourceSkeleton.Bones.FindIndex(b => b.Index == row.DirectBone.Index);
                    var correctRank = CompetitionRank(scores, correctColumn, scoreTieEpsilon);
                    var correctPosRank = CompetitionRank(posValues, correctColumn, 1e-10);
                    var correctRotRank = CompetitionRank(rotValues, correctColumn, 1e-10);
                    var ordered = Enumerable.Range(0, seedSourceSkeleton.Bones.Count)
                        .OrderBy(i => scores[i])
                        .ThenBy(i => seedSourceSkeleton.Bones[i].Index)
                        .ToList();
                    var correctPosDistance = posValues[correctColumn];
                    var correctRotAngle = rotValues[correctColumn];
                    calibrationPositionDistances.Add(correctPosDistance);
                    calibrationRotationAngles.Add(correctRotAngle);
                    calibrationResultRows.Add(new
                    {
                        BoneId = $"0x{row.BoneId:X4}",
                        row.TrackIndex,
                        SeedIndex = row.DirectBone.Index,
                        SeedTag = $"0x{row.DirectBone.Tag:X4}",
                        SeedName = row.DirectBone.Name,
                        CorrectCombinedRank = correctRank,
                        CorrectPositionRank = correctPosRank,
                        CorrectRotationRank = correctRotRank,
                        CorrectPositionDistance = correctPosDistance,
                        CorrectRotationAngleDeg = correctRotAngle * 180.0 / Math.PI,
                        CorrectCombinedScore = scores[correctColumn],
                        Top5 = ordered.Take(5).Select(i => new
                        {
                            Index = seedSourceSkeleton.Bones[i].Index,
                            Tag = $"0x{seedSourceSkeleton.Bones[i].Tag:X4}",
                            Name = seedSourceSkeleton.Bones[i].Name,
                            PositionDistance = posValues[i],
                            RotationAngleDeg = rotValues[i] * 180.0 / Math.PI,
                            CombinedScore = scores[i],
                        }).ToList(),
                    });
                }

                var calibratedPositionMax = calibrationPositionDistances.Where(IsFiniteDouble).DefaultIfEmpty(double.PositiveInfinity).Max();
                var calibratedRotationMax = calibrationRotationAngles.Where(IsFiniteDouble).DefaultIfEmpty(double.PositiveInfinity).Max();
                var diagnosticPositionTolerance = calibratedPositionMax * calibratedToleranceMultiplier;
                var diagnosticRotationTolerance = calibratedRotationMax * calibratedToleranceMultiplier;

                var alternateRows = rows
                    .Where(x => !x.IsDirectAnchor && alternates.Contains(x.BoneId))
                    .OrderBy(x => x.BoneId)
                    .ToList();
                var missingAlternates = alternates.Where(id => !alternateRows.Any(x => x.BoneId == id)).OrderBy(x => x).ToList();
                var n = alternateRows.Count;
                var m = seedOnlyBones.Count;
                if (n != alternates.Count || m != alternates.Count)
                    throw new InvalidOperationException($"Expected square alternate bridge {alternates.Count}x{alternates.Count}, got {n}x{m}.");

                var combinedCost = new double[n, m];
                var posDistancesByRow = new List<double[]>();
                var rotAnglesByRow = new List<double[]>();
                var posRanksByRow = new List<int[]>();
                var rotRanksByRow = new List<int[]>();
                var missingPositionRows = 0;

                for (var i = 0; i < n; i++)
                {
                    var posValues = new double[m];
                    var rotValues = new double[m];
                    for (var j = 0; j < m; j++)
                    {
                        posValues[j] = alternateRows[i].Position.HasValue
                            ? PositionDistance(alternateRows[i].Position.Value, seedOnlyBones[j])
                            : double.PositiveInfinity;
                        rotValues[j] = QuaternionAngle(alternateRows[i].Quaternion, BoneQuaternion(seedOnlyBones[j]));
                    }
                    var rotNormRanks = NormalizedCompetitionRanks(rotValues, 1e-10);
                    double[] posNormRanks = null;
                    if (alternateRows[i].Position.HasValue)
                        posNormRanks = NormalizedCompetitionRanks(posValues, 1e-10);
                    else
                        missingPositionRows++;

                    var posRanks = new int[m];
                    var rotRanks = new int[m];
                    for (var j = 0; j < m; j++)
                    {
                        posRanks[j] = alternateRows[i].Position.HasValue ? CompetitionRank(posValues, j, 1e-10) : -1;
                        rotRanks[j] = CompetitionRank(rotValues, j, 1e-10);
                        combinedCost[i, j] = alternateRows[i].Position.HasValue
                            ? selectedWeight * posNormRanks[j] + (1.0 - selectedWeight) * rotNormRanks[j]
                            : rotNormRanks[j];
                    }
                    posDistancesByRow.Add(posValues);
                    rotAnglesByRow.Add(rotValues);
                    posRanksByRow.Add(posRanks);
                    rotRanksByRow.Add(rotRanks);
                }

                var assignment = SolveRectangularAssignment(combinedCost);
                var assignedRows = 0;
                var assignedBest = 0;
                var ambiguousRows = 0;
                var highConfidenceRows = 0;
                var withinCalibratedBothRows = 0;
                var assignedSeedIndexes = new HashSet<int>();
                var resultRows = new List<object>();

                for (var i = 0; i < n; i++)
                {
                    var assignedColumn = assignment[i];
                    if (assignedColumn < 0 || assignedColumn >= m) continue;
                    assignedRows++;
                    var assignedBone = seedOnlyBones[assignedColumn];
                    assignedSeedIndexes.Add(assignedBone.Index);

                    var ordered = Enumerable.Range(0, m)
                        .OrderBy(j => combinedCost[i, j])
                        .ThenBy(j => seedOnlyBones[j].Index)
                        .ToList();
                    var bestColumn = ordered[0];
                    var secondColumn = ordered.Count > 1 ? ordered[1] : -1;
                    var bestScore = combinedCost[i, bestColumn];
                    var secondScore = secondColumn >= 0 ? combinedCost[i, secondColumn] : double.PositiveInfinity;
                    var margin = secondScore - bestScore;
                    var nearEquivalent = ordered.Count(j => combinedCost[i, j] <= bestScore + combinedAmbiguityWindow);
                    var isBest = assignedColumn == bestColumn;
                    if (isBest) assignedBest++;
                    if (nearEquivalent > 1) ambiguousRows++;

                    var assignedPositionDistance = alternateRows[i].Position.HasValue
                        ? posDistancesByRow[i][assignedColumn]
                        : (double?)null;
                    var assignedRotationAngle = rotAnglesByRow[i][assignedColumn];
                    var assignedPositionRank = posRanksByRow[i][assignedColumn];
                    var assignedRotationRank = rotRanksByRow[i][assignedColumn];
                    var withinCalibratedBoth =
                        assignedPositionDistance.HasValue &&
                        assignedPositionDistance.Value <= diagnosticPositionTolerance &&
                        assignedRotationAngle <= diagnosticRotationTolerance;
                    if (withinCalibratedBoth) withinCalibratedBothRows++;

                    var highConfidence =
                        isBest &&
                        nearEquivalent == 1 &&
                        assignedPositionDistance.HasValue &&
                        assignedPositionRank > 0 && assignedPositionRank <= 3 &&
                        assignedRotationRank <= 3 &&
                        withinCalibratedBoth;
                    if (highConfidence) highConfidenceRows++;

                    resultRows.Add(new
                    {
                        BoneId = $"0x{alternateRows[i].BoneId:X4}",
                        alternateRows[i].TrackIndex,
                        alternateRows[i].DecoderPath,
                        HasStaticPosition = alternateRows[i].Position.HasValue,
                        Position = alternateRows[i].Position.HasValue
                            ? new[] { (double)alternateRows[i].Position.Value.X, (double)alternateRows[i].Position.Value.Y, (double)alternateRows[i].Position.Value.Z }
                            : null,
                        Quaternion = alternateRows[i].Quaternion,
                        AssignedSeedIndex = assignedBone.Index,
                        AssignedSeedTag = $"0x{assignedBone.Tag:X4}",
                        AssignedSeedName = assignedBone.Name,
                        AssignedSeedParentIndex = assignedBone.ParentIndex,
                        AssignedCombinedScore = combinedCost[i, assignedColumn],
                        AssignedIsIndependentBest = isBest,
                        AssignedPositionDistance = assignedPositionDistance,
                        AssignedRotationAngleDeg = assignedRotationAngle * 180.0 / Math.PI,
                        AssignedPositionRank = assignedPositionRank,
                        AssignedRotationRank = assignedRotationRank,
                        WithinCalibratedPositionAndRotation = withinCalibratedBoth,
                        HighConfidenceDiagnostic = highConfidence,
                        BestSeedIndex = seedOnlyBones[bestColumn].Index,
                        BestSeedTag = $"0x{seedOnlyBones[bestColumn].Tag:X4}",
                        BestSeedName = seedOnlyBones[bestColumn].Name,
                        BestCombinedScore = bestScore,
                        SecondSeedIndex = secondColumn >= 0 ? seedOnlyBones[secondColumn].Index : -1,
                        SecondSeedTag = secondColumn >= 0 ? $"0x{seedOnlyBones[secondColumn].Tag:X4}" : null,
                        SecondSeedName = secondColumn >= 0 ? seedOnlyBones[secondColumn].Name : null,
                        SecondCombinedScore = IsFiniteDouble(secondScore) ? secondScore : (double?)null,
                        BestSecondMargin = IsFiniteDouble(margin) ? margin : (double?)null,
                        NearEquivalentCandidatesWithin0_01 = nearEquivalent,
                        Top5 = ordered.Take(5).Select(j => new
                        {
                            Index = seedOnlyBones[j].Index,
                            Tag = $"0x{seedOnlyBones[j].Tag:X4}",
                            Name = seedOnlyBones[j].Name,
                            ParentIndex = seedOnlyBones[j].ParentIndex,
                            PositionDistance = alternateRows[i].Position.HasValue ? posDistancesByRow[i][j] : (double?)null,
                            PositionRank = posRanksByRow[i][j],
                            RotationAngleDeg = rotAnglesByRow[i][j] * 180.0 / Math.PI,
                            RotationRank = rotRanksByRow[i][j],
                            CombinedScore = combinedCost[i, j],
                        }).ToList(),
                    });
                }

                var unmatchedSeedBones = seedOnlyBones
                    .Where(x => !assignedSeedIndexes.Contains(x.Index))
                    .Select(x => new
                    {
                        x.Index,
                        Tag = $"0x{x.Tag:X4}",
                        x.Name,
                        x.ParentIndex,
                    })
                    .ToList();

                var probe = new
                {
                    Format = "CTB-RSC8-COMBINED-STATIC-TRANSFORM-PROBE-v1",
                    report.PedName,
                    BodyAnimation = bodyEntry.Name,
                    BodySignature = $"0x{bodyEntry.Signature:X8}",
                    BodyFrames = anim.FrameCount,
                    Namespace = new
                    {
                        RotationIds = rotationIds.Count,
                        Alternates = alternates.Count,
                        SeedOnlyBones = seedOnlyBones.Count,
                        StaticRows = rows.Count,
                        StaticAlternateRows = alternateRows.Count,
                        MissingAlternateIds = missingAlternates.Select(x => $"0x{x:X4}").ToList(),
                        MissingPositionRows = missingPositionRows,
                    },
                    Calibration = new
                    {
                        CombinedDirectAnchorRows = calibrationRows.Count,
                        PositionWeight = selectedWeight,
                        RotationWeight = 1.0 - selectedWeight,
                        CorrectTop1 = selectedTop1,
                        CorrectTop3 = selectedTop3,
                        MedianCorrectRank = selectedMedianRank,
                        MeanCorrectRank = selectedMeanRank,
                        PositionCorrectMaxDistance = calibratedPositionMax,
                        RotationCorrectMaxAngleDeg = calibratedRotationMax * 180.0 / Math.PI,
                        DiagnosticToleranceMultiplier = calibratedToleranceMultiplier,
                        DiagnosticPositionTolerance = diagnosticPositionTolerance,
                        DiagnosticRotationToleranceDeg = diagnosticRotationTolerance * 180.0 / Math.PI,
                        WeightTrials = weightTrials,
                        Rows = calibrationResultRows,
                    },
                    CombinedAssignment = new
                    {
                        Algorithm = "Hungarian minimum-total calibrated rank fusion (static position + static rotation)",
                        Rows = n,
                        Columns = m,
                        AssignedRows = assignedRows,
                        AssignedIndependentBestRows = assignedBest,
                        AmbiguousRowsWithin0_01OfBest = ambiguousRows,
                        WithinCalibratedPositionAndRotation = withinCalibratedBothRows,
                        HighConfidenceDiagnosticRows = highConfidenceRows,
                        UnmatchedSeedBones = unmatchedSeedBones,
                    },
                    Rows = resultRows,
                    Rules = new[]
                    {
                        "Evidence-only. No alternate BoneId mapping is promoted by this probe.",
                        "The position/rotation fusion weight is selected only by known direct-tag rows that have both static position and static rotation evidence.",
                        "Per-modality candidate costs are competition-rank normalized before fusion so meters and radians are not mixed directly.",
                        "The one alternate row without a static position channel is scored by rotation rank only and cannot qualify as combined high-confidence evidence.",
                        "Hierarchy is not used as a hard cost because an authoritative parent relation for alternate animation BoneIds has not yet been proven.",
                        "HighConfidenceDiagnostic is intentionally strict and remains non-authoritative until independent topology/runtime evidence agrees.",
                        "ReadyForRsc7Bake remains governed by the existing authoritative track-map gate and stays blocked in this checkpoint.",
                    },
                };

                File.WriteAllText(
                    probePath,
                    JsonSerializer.Serialize(probe, new JsonSerializerOptions { WriteIndented = true }));

                report.Rsc8CombinedStaticTransformProbePath = probePath;
                report.Rsc8CombinedStaticTransformProbeWritten = true;
                report.Rsc8CombinedStaticTransformCalibrationRows = calibrationRows.Count;
                report.Rsc8CombinedStaticTransformAnchorTop1 = selectedTop1;
                report.Rsc8CombinedStaticTransformAnchorTop3 = selectedTop3;
                report.Rsc8CombinedStaticTransformPositionWeight = (float)selectedWeight;
                report.Rsc8CombinedStaticTransformAlternateRows = alternateRows.Count;
                report.Rsc8CombinedStaticTransformAssignedRows = assignedRows;
                report.Rsc8CombinedStaticTransformAssignedBest = assignedBest;
                report.Rsc8CombinedStaticTransformAmbiguousRows = ambiguousRows;
                report.Rsc8CombinedStaticTransformWithinCalibratedBoth = withinCalibratedBothRows;
                report.Rsc8CombinedStaticTransformHighConfidenceRows = highConfidenceRows;
                report.Rsc8CombinedStaticTransformMissingPositionRows = missingPositionRows;

                log?.Invoke(
                    $"[RDR-ANIM] RSC8 combined static transform probe: anchors={selectedTop1:N0}/{calibrationRows.Count:N0} top1, " +
                    $"top3={selectedTop3:N0}/{calibrationRows.Count:N0}, posWeight={selectedWeight:G4}, rotWeight={(1.0 - selectedWeight):G4}, " +
                    $"alt={alternateRows.Count:N0}/{alternates.Count:N0}, assigned={assignedRows:N0}, assignedBest={assignedBest:N0}, " +
                    $"ambiguous={ambiguousRows:N0}, withinCalibratedBoth={withinCalibratedBothRows:N0}, " +
                    $"highConfidence={highConfidenceRows:N0}, missingPosition={missingPositionRows:N0}");
                log?.Invoke($"[RDR-ANIM] RSC8 COMBINED STATIC TRANSFORM REPORT: {probePath}");
            }
            catch (Exception ex)
            {
                report.Rsc8CombinedStaticTransformProbeWritten = false;
                report.Rsc8CombinedStaticTransformErrors++;
                report.Rsc8CombinedStaticTransformError = $"{ex.GetType().Name}: {ex.Message}";
                log?.Invoke($"[RDR-ANIM] RSC8 COMBINED STATIC TRANSFORM PROBE ERROR: {report.Rsc8CombinedStaticTransformError}");
            }
        }


        private static void WriteRsc8AnimationTemporalRotationFingerprintProbe(
            Rdr2AnimationDiscoveryReport report,
            SkeletonIR seedSourceSkeleton,
            Action<string> log)
        {
            if (report == null || seedSourceSkeleton == null ||
                !report.AuthoritativeGaitMegaAuthoritative ||
                !report.Rsc8MappingNamespaceProbeWritten ||
                !report.Rsc8AnimationGlobalPositionProbeWritten)
                return;

            try
            {
                const int fingerprintBins = 128;
                const int spectrumHarmonics = 12;
                const double quaternionNormEpsilon = 1e-10;
                const double unitLikeTolerance = 0.05;
                const double motionEpsilon = 1e-7;

                var outputPath = report.OutputPath;
                if (string.IsNullOrWhiteSpace(outputPath))
                    throw new InvalidOperationException("Animation report output path is empty.");

                const string animationsSuffix = ".animations.json";
                var prefix = outputPath.EndsWith(animationsSuffix, StringComparison.OrdinalIgnoreCase)
                    ? outputPath.Substring(0, outputPath.Length - animationsSuffix.Length)
                    : outputPath;
                var probePath = prefix + ".rsc8-animation-temporal-rotation-fingerprints.json";

                var canonicalRefs = report.AuthoritativeGaitMegaCanonicalMappings
                    .Where(x => x != null)
                    .SelectMany(x => x.AnimationHashes ?? new List<string>())
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var canonicalEntries = canonicalRefs
                    .Select(reference =>
                    {
                        var normalized = NormalizeAnimationLeaf(reference);
                        return report.AnimationEntries
                            .Where(x => x?.RuntimeAnimation != null &&
                                report.AuthoritativeGaitMegaPaths.Contains(x.SourcePath, StringComparer.OrdinalIgnoreCase) &&
                                string.Equals(NormalizeAnimationLeaf(x.Name), normalized, StringComparison.OrdinalIgnoreCase))
                            .OrderByDescending(x => x.RuntimeAnimation?.BoneIds.Items?.Length ?? 0)
                            .ThenByDescending(x => x.Tracks)
                            .FirstOrDefault();
                    })
                    .Where(x => x?.RuntimeAnimation?.BoneIds.Items != null)
                    .Distinct()
                    .ToList();

                if (canonicalEntries.Count == 0)
                    throw new InvalidOperationException("No authoritative canonical animations were available for temporal fingerprinting.");

                var seedByTag = seedSourceSkeleton.Bones
                    .GroupBy(x => x.Tag)
                    .ToDictionary(g => g.Key, g => g.OrderBy(x => x.Index).ToList());

                bool IsFiniteDouble(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

                double Clamp(double value, double min, double max)
                {
                    if (value < min) return min;
                    if (value > max) return max;
                    return value;
                }

                double[] NormalizeQuaternion(double x, double y, double z, double w)
                {
                    if (!IsFiniteDouble(x) || !IsFiniteDouble(y) || !IsFiniteDouble(z) || !IsFiniteDouble(w))
                        return null;
                    var norm = Math.Sqrt(x * x + y * y + z * z + w * w);
                    if (!IsFiniteDouble(norm) || norm <= quaternionNormEpsilon)
                        return null;
                    return new[] { x / norm, y / norm, z / norm, w / norm };
                }

                double[] ReadQuaternionObject(object value, out double rawNorm)
                {
                    rawNorm = double.NaN;
                    if (value == null) return null;

                    double x, y, z, w;
                    if (value is Quaternion q)
                    {
                        x = q.X; y = q.Y; z = q.Z; w = q.W;
                    }
                    else
                    {
                        var type = value.GetType();
                        double ReadComponent(string name)
                        {
                            var property = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                            if (property != null)
                                return Convert.ToDouble(property.GetValue(value), CultureInfo.InvariantCulture);
                            var field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                            if (field != null)
                                return Convert.ToDouble(field.GetValue(value), CultureInfo.InvariantCulture);
                            throw new InvalidOperationException($"Quaternion evaluator returned {type.FullName} without component {name}.");
                        }
                        x = ReadComponent("X");
                        y = ReadComponent("Y");
                        z = ReadComponent("Z");
                        w = ReadComponent("W");
                    }

                    rawNorm = Math.Sqrt(x * x + y * y + z * z + w * w);
                    return NormalizeQuaternion(x, y, z, w);
                }

                double Dot4(double[] a, double[] b)
                    => a[0] * b[0] + a[1] * b[1] + a[2] * b[2] + a[3] * b[3];

                double[] Negate4(double[] q)
                    => new[] { -q[0], -q[1], -q[2], -q[3] };

                double QuaternionStepAngle(double[] a, double[] b)
                {
                    // q and -q encode the same orientation. abs(dot) makes this metric sign-invariant.
                    var d = Clamp(Math.Abs(Dot4(a, b)), 0.0, 1.0);
                    return 2.0 * Math.Acos(d);
                }

                double[] RotatePositiveY(double[] q)
                {
                    // Second column of the standard quaternion rotation matrix. This is kept as
                    // an additional swing-only diagnostic because the RedM fallback recorder also
                    // derives orientation from a +Y reference direction. Anchor calibration decides
                    // whether it is useful; it is not assumed to be an authoritative basis match.
                    var x = q[0];
                    var y = q[1];
                    var z = q[2];
                    var w = q[3];
                    var vx = 2.0 * (x * y - z * w);
                    var vy = 1.0 - 2.0 * (x * x + z * z);
                    var vz = 2.0 * (y * z + x * w);
                    var len = Math.Sqrt(vx * vx + vy * vy + vz * vz);
                    if (len <= quaternionNormEpsilon || !IsFiniteDouble(len))
                        return new[] { 0.0, 1.0, 0.0 };
                    return new[] { vx / len, vy / len, vz / len };
                }

                double Dot3(double[] a, double[] b)
                    => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];

                double SwingStepAngle(double[] a, double[] b)
                    => Math.Acos(Clamp(Dot3(a, b), -1.0, 1.0));

                double Rms(IReadOnlyList<double> values)
                {
                    if (values == null || values.Count == 0) return 0.0;
                    var sum = 0.0;
                    for (var i = 0; i < values.Count; i++) sum += values[i] * values[i];
                    return Math.Sqrt(sum / values.Count);
                }

                List<double> ResampleSeries(IReadOnlyList<double> values, int bins)
                {
                    var output = new List<double>();
                    if (values == null || values.Count == 0 || bins <= 0) return output;
                    if (values.Count == 1)
                    {
                        for (var i = 0; i < bins; i++) output.Add(values[0]);
                        return output;
                    }
                    if (bins == 1)
                    {
                        output.Add(values[0]);
                        return output;
                    }

                    for (var i = 0; i < bins; i++)
                    {
                        var p = i * (values.Count - 1.0) / (bins - 1.0);
                        var lo = (int)Math.Floor(p);
                        var hi = Math.Min(values.Count - 1, lo + 1);
                        var t = p - lo;
                        output.Add(values[lo] * (1.0 - t) + values[hi] * t);
                    }
                    return output;
                }

                List<double> Spectrum(IReadOnlyList<double> values, int harmonics)
                {
                    var output = new List<double>();
                    if (harmonics <= 0) return output;
                    if (values == null || values.Count < 2)
                    {
                        for (var k = 0; k < harmonics; k++) output.Add(0.0);
                        return output;
                    }

                    var mean = values.Average();
                    var centeredRms = Math.Sqrt(values.Select(x => (x - mean) * (x - mean)).Average());
                    for (var k = 1; k <= harmonics; k++)
                    {
                        var re = 0.0;
                        var im = 0.0;
                        for (var n = 0; n < values.Count; n++)
                        {
                            var v = values[n] - mean;
                            var phase = 2.0 * Math.PI * k * n / values.Count;
                            re += v * Math.Cos(phase);
                            im -= v * Math.Sin(phase);
                        }
                        var magnitude = Math.Sqrt(re * re + im * im) / values.Count;
                        output.Add(centeredRms > motionEpsilon ? magnitude / centeredRms : 0.0);
                    }
                    return output;
                }

                List<int> SampleFrames(int frameCount)
                {
                    var output = new List<int>();
                    if (frameCount <= 0) return output;
                    var count = Math.Min(fingerprintBins, frameCount);
                    if (count == 1)
                    {
                        output.Add(0);
                        return output;
                    }
                    for (var i = 0; i < count; i++)
                    {
                        var frame = (int)Math.Round(i * (frameCount - 1.0) / (count - 1.0));
                        if (output.Count == 0 || output[output.Count - 1] != frame) output.Add(frame);
                    }
                    return output;
                }

                double Dist3(Vector4 a, Vector4 b)
                {
                    var dx = (double)a.X - b.X;
                    var dy = (double)a.Y - b.Y;
                    var dz = (double)a.Z - b.Z;
                    return Math.Sqrt(dx * dx + dy * dy + dz * dz);
                }

                var uniqueRotationIds = new HashSet<ushort>();
                var directAnchorIds = new HashSet<ushort>();
                var alternateIds = new HashSet<ushort>();
                var animationRows = new List<object>();
                var totalRotationTracks = 0;
                var validQuaternionSamples = 0;
                var invalidQuaternionSamples = 0;
                var unitLikeQuaternionSamples = 0;
                var tracksWithMotion = 0;
                var signFlipsCorrected = 0;
                var cachedQuaternionQuantizationClamps = 0;
                var cachedQuaternionMaxXyzNormSq = 0.0;
                var quaternionDecoderPaths = new HashSet<string>(StringComparer.Ordinal);

                foreach (var entry in canonicalEntries)
                {
                    var anim = entry.RuntimeAnimation;
                    if (anim == null) continue;
                    var ids = anim.BoneIds.Items ?? Array.Empty<Rsc8AnimBoneId>();
                    var frameCount = Math.Max(0, anim.FrameCount);
                    var normalizedEntryName = NormalizeAnimationLeaf(entry.Name);
                    var gaitLabels = report.AuthoritativeGaitMegaCanonicalMappings
                        .Where(x => x != null && (x.AnimationHashes ?? new List<string>())
                            .Any(reference => string.Equals(
                                NormalizeAnimationLeaf(reference),
                                normalizedEntryName,
                                StringComparison.OrdinalIgnoreCase)))
                        .SelectMany(x => x.GaitLabels ?? new List<string>())
                        .Where(x => !string.IsNullOrWhiteSpace(x))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                        .ToList();
                    var gaitDictionaries = report.AuthoritativeGaitMegaCanonicalMappings
                        .Where(x => x != null && (x.AnimationHashes ?? new List<string>())
                            .Any(reference => string.Equals(
                                NormalizeAnimationLeaf(reference),
                                normalizedEntryName,
                                StringComparison.OrdinalIgnoreCase)))
                        .Select(x => x.DictionaryName)
                        .Where(x => !string.IsNullOrWhiteSpace(x))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                        .ToList();

                    Vector4? EvaluateVectorTrack(int trackIndex, int frameIndex)
                    {
                        var sequences = anim.Sequences.Items;
                        if (sequences == null || sequences.Length == 0) return null;
                        var sequenceSize = Math.Max(1, (int)anim.SequenceSize);
                        var sequenceIndex = Math.Min(sequences.Length - 1, Math.Max(0, frameIndex) / sequenceSize);
                        var localFrame = Math.Max(0, frameIndex) % sequenceSize;
                        var seq = sequences[sequenceIndex];
                        if (seq?.Tracks == null || trackIndex < 0 || trackIndex >= seq.Tracks.Length) return null;
                        localFrame = Math.Min(localFrame, Math.Max(0, seq.FrameCount - 1));
                        var track = seq.Tracks[trackIndex];
                        if (track == null) return null;
                        var value = track.EvaluateVector(localFrame);
                        return IsFinite(value) ? value : null;
                    }

                    double[] EvaluateQuaternionTrack(int trackIndex, int frameIndex, out double decodedNorm, out string decoderPath)
                    {
                        decodedNorm = double.NaN;
                        decoderPath = null;
                        var sequences = anim.Sequences.Items;
                        if (sequences == null || sequences.Length == 0) return null;
                        var sequenceSize = Math.Max(1, (int)anim.SequenceSize);
                        var sequenceIndex = Math.Min(sequences.Length - 1, Math.Max(0, frameIndex) / sequenceSize);
                        var localFrame = Math.Max(0, frameIndex) % sequenceSize;
                        var seq = sequences[sequenceIndex];
                        if (seq?.Tracks == null || trackIndex < 0 || trackIndex >= seq.Tracks.Length) return null;
                        localFrame = Math.Min(localFrame, Math.Max(0, seq.FrameCount - 1));
                        var track = seq.Tracks[trackIndex];
                        if (track == null) return null;

                        var raw = track.EvaluateVector(localFrame);
                        if (!IsFinite(raw)) return null;

                        var channelTypeNames = track.Channels == null
                            ? new List<string>()
                            : track.Channels
                                .Where(x => x != null)
                                .Select(x => x.Type.ToString())
                                .Distinct(StringComparer.OrdinalIgnoreCase)
                                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                                .ToList();
                        var hasCachedQuaternion = channelTypeNames.Any(x =>
                            x.StartsWith("CachedQuaternion", StringComparison.OrdinalIgnoreCase));
                        var hasStaticQuaternion = channelTypeNames.Any(x =>
                            string.Equals(x, "StaticQuaternion", StringComparison.OrdinalIgnoreCase));

                        double x = raw.X;
                        double y = raw.Y;
                        double z = raw.Z;
                        double w = raw.W;

                        if (hasCachedQuaternion)
                        {
                            // Real v0.7.38 evidence showed that the non-unit orientation rows
                            // are exactly the CachedQuaternion1 rows and EvaluateVector emits XYZ
                            // with W omitted as zero. Reconstruct that omitted scalar in the
                            // canonical positive-W hemisphere. This is still only an evidence
                            // hypothesis until the 46 known anchors pass temporal calibration.
                            if (Math.Abs(w) > 1e-6)
                                throw new InvalidDataException(
                                    $"Cached quaternion track {trackIndex} returned unexpected W={w:R}; expected omitted W payload.");
                            var xyzSq = x * x + y * y + z * z;
                            if (!IsFiniteDouble(xyzSq))
                                throw new InvalidDataException(
                                    $"Cached quaternion track {trackIndex} has non-finite XYZ norm^2={xyzSq:R}.");

                            cachedQuaternionMaxXyzNormSq = Math.Max(cachedQuaternionMaxXyzNormSq, xyzSq);

                            // RSC8 CachedQuaternion1 is quantized. The real v0.7.40 run hit one
                            // sample at XYZ norm^2=1.000202268..., only ~0.0202% above the unit
                            // sphere. Treat a tiny overshoot as quantization drift: project XYZ
                            // back onto the unit boundary (which implies W=0), then continue.
                            // Anything larger still fails closed because it would indicate that
                            // our omitted-W interpretation is wrong for that payload.
                            const double cachedQuaternionNormSqTolerance = 0.001;
                            if (xyzSq > 1.0 + cachedQuaternionNormSqTolerance)
                                throw new InvalidDataException(
                                    $"Cached quaternion track {trackIndex} has invalid XYZ norm^2={xyzSq:R}; tolerance={cachedQuaternionNormSqTolerance:R}.");
                            if (xyzSq > 1.0)
                            {
                                var invLength = 1.0 / Math.Sqrt(xyzSq);
                                x *= invLength;
                                y *= invLength;
                                z *= invLength;
                                xyzSq = 1.0;
                                cachedQuaternionQuantizationClamps++;
                            }

                            w = Math.Sqrt(Math.Max(0.0, 1.0 - xyzSq));
                            decoderPath = "Rsc8AnimTrack.EvaluateVector + CachedQuaternion1 implied +W hemisphere";
                        }
                        else if (hasStaticQuaternion)
                        {
                            decoderPath = "Rsc8AnimTrack.EvaluateVector + StaticQuaternion";
                        }
                        else
                        {
                            var payloadNorm = Math.Sqrt(x * x + y * y + z * z + w * w);
                            if (!IsFiniteDouble(payloadNorm) || Math.Abs(payloadNorm - 1.0) > unitLikeTolerance)
                                throw new InvalidDataException(
                                    $"Rotation track {trackIndex} has unsupported channel types [{string.Join(",", channelTypeNames)}] and non-unit payload norm {payloadNorm:R}.");
                            decoderPath = "Rsc8AnimTrack.EvaluateVector + already-unit rotation payload";
                        }

                        decodedNorm = Math.Sqrt(x * x + y * y + z * z + w * w);
                        var decoded = NormalizeQuaternion(x, y, z, w);
                        if (decoded != null && !string.IsNullOrWhiteSpace(decoderPath))
                            quaternionDecoderPaths.Add(decoderPath);
                        return decoded;
                    }

                    var trackRows = new List<object>();
                    var animationRotationTracks = 0;
                    var animationValidSamples = 0;
                    var animationInvalidSamples = 0;

                    for (var trackIndex = 0; trackIndex < ids.Length; trackIndex++)
                    {
                        var id = ids[trackIndex];
                        if (id.TypeId != 1 || id.TrackId != 1) continue;

                        animationRotationTracks++;
                        totalRotationTracks++;
                        uniqueRotationIds.Add(id.BoneId);

                        var isDirectAnchor = seedByTag.TryGetValue(id.BoneId, out var directBones) && directBones.Count > 0;
                        if (isDirectAnchor) directAnchorIds.Add(id.BoneId);
                        else alternateIds.Add(id.BoneId);
                        var directBone = isDirectAnchor ? directBones[0] : null;

                        var qByFrame = new double[frameCount][];
                        var swingByFrame = new double[frameCount][];
                        var angularSteps = new List<double>();
                        var swingSteps = new List<double>();
                        var rawNorms = new List<double>();
                        var trackDecoderPaths = new HashSet<string>(StringComparer.Ordinal);
                        var trackValid = 0;
                        var trackInvalid = 0;
                        var trackUnitLike = 0;
                        var trackSignFlips = 0;
                        double[] previousQ = null;
                        double[] previousSwing = null;

                        for (var frame = 0; frame < frameCount; frame++)
                        {
                            var q = EvaluateQuaternionTrack(trackIndex, frame, out var rawNorm, out var decoderPath);
                            if (!string.IsNullOrWhiteSpace(decoderPath)) trackDecoderPaths.Add(decoderPath);
                            if (IsFiniteDouble(rawNorm))
                            {
                                rawNorms.Add(rawNorm);
                                if (Math.Abs(rawNorm - 1.0) <= unitLikeTolerance) trackUnitLike++;
                            }

                            if (q == null)
                            {
                                trackInvalid++;
                                previousQ = null;
                                previousSwing = null;
                                continue;
                            }

                            if (previousQ == null)
                            {
                                if (q[3] < 0.0)
                                {
                                    q = Negate4(q);
                                    trackSignFlips++;
                                }
                            }
                            else if (Dot4(previousQ, q) < 0.0)
                            {
                                q = Negate4(q);
                                trackSignFlips++;
                            }

                            var swing = RotatePositiveY(q);
                            qByFrame[frame] = q;
                            swingByFrame[frame] = swing;

                            if (previousQ != null) angularSteps.Add(QuaternionStepAngle(previousQ, q));
                            if (previousSwing != null) swingSteps.Add(SwingStepAngle(previousSwing, swing));

                            previousQ = q;
                            previousSwing = swing;
                            trackValid++;
                        }

                        validQuaternionSamples += trackValid;
                        invalidQuaternionSamples += trackInvalid;
                        unitLikeQuaternionSamples += trackUnitLike;
                        signFlipsCorrected += trackSignFlips;
                        animationValidSamples += trackValid;
                        animationInvalidSamples += trackInvalid;

                        var angularRms = Rms(angularSteps);
                        var swingRms = Rms(swingSteps);
                        var moving = angularRms > motionEpsilon || swingRms > motionEpsilon;
                        if (moving) tracksWithMotion++;

                        var sampled = new List<double[]>();
                        foreach (var frame in SampleFrames(frameCount))
                        {
                            var q = qByFrame[frame];
                            var swing = swingByFrame[frame];
                            if (q == null || swing == null) continue;
                            var phase = frameCount > 1 ? frame / (double)(frameCount - 1) : 0.0;
                            sampled.Add(new[]
                            {
                                (double)frame, phase,
                                q[0], q[1], q[2], q[3],
                                swing[0], swing[1], swing[2]
                            });
                        }

                        var positionTrackIndex = -1;
                        for (var j = 0; j < ids.Length; j++)
                        {
                            var candidate = ids[j];
                            if (candidate.BoneId == id.BoneId && candidate.TypeId == 0 && candidate.TrackId == 0)
                            {
                                positionTrackIndex = j;
                                break;
                            }
                        }

                        double[] positionFirst = null;
                        double? positionStaticDelta = null;
                        if (positionTrackIndex >= 0 && frameCount > 0)
                        {
                            var frames = new[] { 0, Math.Max(0, frameCount / 2), Math.Max(0, frameCount - 1) }.Distinct().ToArray();
                            var values = frames.Select(f => EvaluateVectorTrack(positionTrackIndex, f)).ToList();
                            if (values.All(x => x.HasValue))
                            {
                                var p0 = values[0].Value;
                                positionFirst = new[] { (double)p0.X, (double)p0.Y, (double)p0.Z };
                                var maxDelta = 0.0;
                                for (var a = 0; a < values.Count; a++)
                                    for (var b = a + 1; b < values.Count; b++)
                                        maxDelta = Math.Max(maxDelta, Dist3(values[a].Value, values[b].Value));
                                positionStaticDelta = maxDelta;
                            }
                        }

                        var rawNormMean = rawNorms.Count > 0 ? rawNorms.Average() : 0.0;
                        var rawNormMin = rawNorms.Count > 0 ? rawNorms.Min() : 0.0;
                        var rawNormMax = rawNorms.Count > 0 ? rawNorms.Max() : 0.0;
                        var angularMean = angularSteps.Count > 0 ? angularSteps.Average() : 0.0;
                        var angularMax = angularSteps.Count > 0 ? angularSteps.Max() : 0.0;
                        var angularTotal = angularSteps.Sum();
                        var swingMean = swingSteps.Count > 0 ? swingSteps.Average() : 0.0;
                        var swingMax = swingSteps.Count > 0 ? swingSteps.Max() : 0.0;
                        var swingTotal = swingSteps.Sum();

                        trackRows.Add(new
                        {
                            BoneId = $"0x{id.BoneId:X4}",
                            TrackIndex = trackIndex,
                            id.TypeId,
                            id.TrackId,
                            IsDirectAnchor = isDirectAnchor,
                            DirectSeedIndex = directBone?.Index ?? -1,
                            DirectSeedTag = directBone != null ? $"0x{directBone.Tag:X4}" : null,
                            DirectSeedName = directBone?.Name,
                            FrameCount = frameCount,
                            ValidQuaternionSamples = trackValid,
                            InvalidQuaternionSamples = trackInvalid,
                            UnitLikeQuaternionSamples = trackUnitLike,
                            UnitLikeRatio = trackValid > 0 ? trackUnitLike / (double)trackValid : 0.0,
                            QuaternionDecoderPaths = trackDecoderPaths.OrderBy(x => x, StringComparer.Ordinal).ToList(),
                            RawQuaternionNormMin = rawNormMin,
                            RawQuaternionNormMean = rawNormMean,
                            RawQuaternionNormMax = rawNormMax,
                            SignFlipsCorrected = trackSignFlips,
                            Moving = moving,
                            AngularStepMeanRad = angularMean,
                            AngularStepRmsRad = angularRms,
                            AngularStepMaxRad = angularMax,
                            AngularTravelTotalRad = angularTotal,
                            SwingStepMeanRad = swingMean,
                            SwingStepRmsRad = swingRms,
                            SwingStepMaxRad = swingMax,
                            SwingTravelTotalRad = swingTotal,
                            PositionTrackIndex = positionTrackIndex,
                            PositionFirst = positionFirst,
                            PositionStaticDelta = positionStaticDelta,
                            QuaternionSamples = sampled,
                            AngularStepFingerprint = ResampleSeries(angularSteps, fingerprintBins),
                            SwingStepFingerprint = ResampleSeries(swingSteps, fingerprintBins),
                            AngularSpectrum = Spectrum(angularSteps, spectrumHarmonics),
                            SwingSpectrum = Spectrum(swingSteps, spectrumHarmonics),
                        });
                    }

                    animationRows.Add(new
                    {
                        entry.Name,
                        entry.SourcePath,
                        Signature = $"0x{entry.Signature:X8}",
                        GaitLabels = gaitLabels,
                        GaitDictionaries = gaitDictionaries,
                        FrameCount = frameCount,
                        entry.Duration,
                        EffectiveFramesPerSecond = entry.Duration > 0.000001f && frameCount > 1
                            ? (frameCount - 1) / (double)entry.Duration
                            : 0.0,
                        SequenceSize = anim.SequenceSize,
                        TotalTracks = ids.Length,
                        RotationTracks = animationRotationTracks,
                        ValidQuaternionSamples = animationValidSamples,
                        InvalidQuaternionSamples = animationInvalidSamples,
                        Tracks = trackRows,
                    });
                }

                var totalQuaternionSamples = validQuaternionSamples + invalidQuaternionSamples;
                var probe = new
                {
                    Format = "CTB-RSC8-TEMPORAL-ROTATION-FINGERPRINTS-v4",
                    report.PedName,
                    FingerprintBins = fingerprintBins,
                    SpectrumHarmonics = spectrumHarmonics,
                    CanonicalAnimationReferences = canonicalRefs,
                    Summary = new
                    {
                        CanonicalAnimations = animationRows.Count,
                        RotationTracks = totalRotationTracks,
                        UniqueRotationIds = uniqueRotationIds.Count,
                        DirectAnchorIds = directAnchorIds.Count,
                        AlternateIds = alternateIds.Count,
                        ValidQuaternionSamples = validQuaternionSamples,
                        InvalidQuaternionSamples = invalidQuaternionSamples,
                        UnitLikeQuaternionSamples = unitLikeQuaternionSamples,
                        UnitLikeRatio = validQuaternionSamples > 0 ? unitLikeQuaternionSamples / (double)validQuaternionSamples : 0.0,
                        TracksWithMotion = tracksWithMotion,
                        SignFlipsCorrected = signFlipsCorrected,
                        CachedQuaternionQuantizationClamps = cachedQuaternionQuantizationClamps,
                        CachedQuaternionMaxXyzNormSq = cachedQuaternionMaxXyzNormSq,
                        QuaternionDecoderPaths = quaternionDecoderPaths.OrderBy(x => x, StringComparer.Ordinal).ToList(),
                    },
                    DirectAnchorIds = directAnchorIds.OrderBy(x => x).Select(x => $"0x{x:X4}").ToList(),
                    AlternateIds = alternateIds.OrderBy(x => x).Select(x => $"0x{x:X4}").ToList(),
                    Animations = animationRows,
                    Rules = new[]
                    {
                        "Evidence-only. No alternate BoneId mapping is promoted by this file.",
                        "Rotation rows are decoded channel-aware: StaticQuaternion uses its unit Vector4 payload; CachedQuaternion1 reconstructs omitted W as the canonical positive hemisphere sqrt(1-x^2-y^2-z^2).",
                        "CachedQuaternion1 +W reconstruction is an evidence hypothesis, not a promoted mapping rule; the 46 direct anchors must calibrate it against runtime motion before alternate IDs are trusted.",
                        "Tiny CachedQuaternion1 XYZ norm-squared overshoot <=0.001 is treated as quantization drift and projected to the unit boundary; larger overshoot fails closed.",
                        "Quaternion samples are normalized defensively and sign-continuous before fingerprinting; decoded norm statistics are retained as a decoder sanity check.",
                        "Angular fingerprints use sign-invariant quaternion step angles.",
                        "Swing fingerprints rotate a +Y reference axis and are diagnostic only; anchor calibration must prove whether this basis is comparable to the RedM derived-direction recorder.",
                        "The 46 known direct-tag anchors are the calibration gate before scoring any of the 104 alternate IDs.",
                        "ReadyForRsc7Bake remains governed by the existing authoritative track-map gate and stays blocked in this checkpoint."
                    },
                };

                File.WriteAllText(probePath, JsonSerializer.Serialize(probe, new JsonSerializerOptions { WriteIndented = true }));

                report.Rsc8AnimationTemporalRotationFingerprintPath = probePath;
                report.Rsc8AnimationTemporalRotationFingerprintWritten = true;
                report.Rsc8AnimationTemporalRotationFingerprintBins = fingerprintBins;
                report.Rsc8AnimationTemporalRotationFingerprintAnimations = animationRows.Count;
                report.Rsc8AnimationTemporalRotationFingerprintRotationTracks = totalRotationTracks;
                report.Rsc8AnimationTemporalRotationFingerprintUniqueRotationIds = uniqueRotationIds.Count;
                report.Rsc8AnimationTemporalRotationFingerprintDirectAnchorIds = directAnchorIds.Count;
                report.Rsc8AnimationTemporalRotationFingerprintAlternateIds = alternateIds.Count;
                report.Rsc8AnimationTemporalRotationFingerprintValidQuaternionSamples = validQuaternionSamples;
                report.Rsc8AnimationTemporalRotationFingerprintInvalidQuaternionSamples = invalidQuaternionSamples;
                report.Rsc8AnimationTemporalRotationFingerprintUnitLikeQuaternionSamples = unitLikeQuaternionSamples;
                report.Rsc8AnimationTemporalRotationFingerprintTracksWithMotion = tracksWithMotion;
                report.Rsc8AnimationTemporalRotationFingerprintSignFlipsCorrected = signFlipsCorrected;

                log?.Invoke(
                    $"[RDR-ANIM] RSC8 temporal rotation fingerprints: animations={animationRows.Count:N0}, " +
                    $"rotationTracks={totalRotationTracks:N0}, uniqueIds={uniqueRotationIds.Count:N0}, " +
                    $"directAnchors={directAnchorIds.Count:N0}, alternates={alternateIds.Count:N0}, " +
                    $"validQ={validQuaternionSamples:N0}/{totalQuaternionSamples:N0}, unitLike={unitLikeQuaternionSamples:N0}, " +
                    $"movingTracks={tracksWithMotion:N0}, signFlips={signFlipsCorrected:N0}, " +
                    $"cachedClamps={cachedQuaternionQuantizationClamps:N0}, cachedMaxXYZSq={cachedQuaternionMaxXyzNormSq:R}, " +
                    $"quatDecoder={(quaternionDecoderPaths.Count > 0 ? "YES" : "NO")}");
                foreach (var decoderPath in quaternionDecoderPaths.OrderBy(x => x, StringComparer.Ordinal))
                    log?.Invoke($"[RDR-ANIM] temporal-quaternion-decoder: {decoderPath}");
                log?.Invoke($"[RDR-ANIM] RSC8 TEMPORAL ROTATION FINGERPRINT REPORT: {probePath}");
            }
            catch (Exception ex)
            {
                report.Rsc8AnimationTemporalRotationFingerprintWritten = false;
                report.Rsc8AnimationTemporalRotationFingerprintErrors++;
                report.Rsc8AnimationTemporalRotationFingerprintError = $"{ex.GetType().Name}: {ex.Message}";
                log?.Invoke($"[RDR-ANIM] RSC8 TEMPORAL ROTATION FINGERPRINT ERROR: {report.Rsc8AnimationTemporalRotationFingerprintError}");
            }
        }


        private static void WriteRdr2RuntimeBoneIndexProbePackage(
            Rdr2AnimationDiscoveryReport report,
            SkeletonIR sourceSkeleton,
            Rsc8Skeleton seedRuntimeSkeleton,
            Action<string> log)
        {
            if (report == null || sourceSkeleton == null || seedRuntimeSkeleton == null ||
                !report.AuthoritativeGaitMegaAuthoritative ||
                !report.Rsc8MappingNamespaceProbeWritten ||
                report.Rsc8MappingNamespaceRotationIds <= 0)
                return;

            try
            {
                var outputPath = report.OutputPath;
                if (string.IsNullOrWhiteSpace(outputPath))
                    throw new InvalidOperationException("Animation report output path is empty.");

                const string animationsSuffix = ".animations.json";
                var prefix = outputPath.EndsWith(animationsSuffix, StringComparison.OrdinalIgnoreCase)
                    ? outputPath.Substring(0, outputPath.Length - animationsSuffix.Length)
                    : outputPath;

                var inputPath = prefix + ".rdr2-runtime-bone-index-input.json";
                var scriptPath = prefix + ".CTB_RDR2_RuntimeBoneIndexProbe.cs";
                var readmePath = prefix + ".RDR2_RUNTIME_BONE_INDEX_PROBE_README.txt";

                var canonicalRefs = report.AuthoritativeGaitMegaCanonicalMappings
                    .Where(x => x != null)
                    .SelectMany(x => x.AnimationHashes ?? new List<string>())
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var canonicalEntries = canonicalRefs
                    .Select(reference =>
                    {
                        var normalized = NormalizeAnimationLeaf(reference);
                        return report.AnimationEntries
                            .Where(x => x?.RuntimeAnimation != null &&
                                report.AuthoritativeGaitMegaPaths.Contains(x.SourcePath, StringComparer.OrdinalIgnoreCase) &&
                                string.Equals(NormalizeAnimationLeaf(x.Name), normalized, StringComparison.OrdinalIgnoreCase))
                            .OrderByDescending(x => x.RuntimeAnimation?.BoneIds.Items?.Length ?? 0)
                            .FirstOrDefault();
                    })
                    .Where(x => x?.RuntimeAnimation?.BoneIds.Items != null)
                    .Distinct()
                    .ToList();

                var bodyEntry = canonicalEntries
                    .OrderByDescending(x => x.RuntimeAnimation.BoneIds.Items.Length)
                    .ThenByDescending(x => x.Tracks)
                    .FirstOrDefault();

                var bodyIds = bodyEntry?.RuntimeAnimation?.BoneIds.Items ?? Array.Empty<Rsc8AnimBoneId>();
                var rotationIds = bodyIds
                    .Where(x => x.TypeId == 1 && x.TrackId == 1)
                    .Select(x => x.BoneId)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList();
                if (rotationIds.Count == 0)
                    throw new InvalidOperationException("Canonical body rotation namespace is empty.");

                var seedTags = (seedRuntimeSkeleton.BonesMap?.Keys ?? Enumerable.Empty<ushort>()).ToHashSet();
                var anchors = rotationIds.Where(seedTags.Contains).ToHashSet();
                var alternates = rotationIds.Where(x => !seedTags.Contains(x)).ToHashSet();

                var sourceByTag = sourceSkeleton.Bones
                    .GroupBy(x => x.Tag)
                    .ToDictionary(g => g.Key, g => g.OrderBy(x => x.Index).ToList());

                var rows = rotationIds.Select(id =>
                {
                    BoneIR expected = null;
                    if (anchors.Contains(id) && sourceByTag.TryGetValue(id, out var matches) && matches.Count > 0)
                        expected = matches[0];
                    return new
                    {
                        BoneId = id,
                        BoneIdHex = $"0x{id:X4}",
                        Kind = anchors.Contains(id) ? "anchor" : "alternate",
                        ExpectedCompositeIndex = expected?.Index ?? -1,
                        ExpectedCompositeTag = expected != null ? $"0x{expected.Tag:X4}" : null,
                        ExpectedCompositeName = expected?.Name,
                        ExpectedCompositeParentIndex = expected?.ParentIndex ?? -1,
                    };
                }).ToList();

                var sentinels = new ushort[] { 0xFFFF, 0xFFFE, 0x7FFF, 0x1234 }
                    .Where(x => !rotationIds.Contains(x))
                    .ToArray();

                var input = new
                {
                    Format = "CTB-RDR2-RUNTIME-BONE-INDEX-INPUT-v1",
                    report.PedName,
                    PedModelHash = "0x423417A7",
                    BodyAnimation = bodyEntry?.Name,
                    BodySignature = bodyEntry != null ? $"0x{bodyEntry.Signature:X8}" : null,
                    SourceCompositeBones = sourceSkeleton.Bones.Count,
                    RotationIds = rotationIds.Count,
                    AnchorIds = anchors.Count,
                    AlternateIds = alternates.Count,
                    Rows = rows,
                    SentinelIds = sentinels.Select(x => $"0x{x:X4}").ToList(),
                    RuntimeNative = "PED.GET_PED_BONE_INDEX / 0x3F428D08BE5AAE31",
                    ValidationRule = "Do not trust alternate mappings unless all known anchors resolve to their expected composite indexes. Sentinel return values are recorded to identify native not-found behavior.",
                };

                File.WriteAllText(
                    inputPath,
                    JsonSerializer.Serialize(input, new JsonSerializerOptions { WriteIndented = true }));

                string EscapeCSharp(string value)
                {
                    if (value == null) return string.Empty;
                    return value.Replace("\\", "\\\\").Replace("\"", "\\\"");
                }

                var cs = new StringBuilder();
                cs.AppendLine("using System;");
                cs.AppendLine("using System.Collections.Generic;");
                cs.AppendLine("using System.IO;");
                cs.AppendLine("using System.Linq;");
                cs.AppendLine("using System.Text;");
                cs.AppendLine("using RDR2;");
                cs.AppendLine("using RDR2.Math;");
                cs.AppendLine("using RDR2.Native;");
                cs.AppendLine();
                cs.AppendLine("namespace CTB_RDR2_RuntimeBoneIndexProbe");
                cs.AppendLine("{");
                cs.AppendLine("    public class Main : Script");
                cs.AppendLine("    {");
                cs.AppendLine("        private bool _ran;");
                cs.AppendLine("        private const int CompositeBoneCount = " + sourceSkeleton.Bones.Count.ToString(CultureInfo.InvariantCulture) + ";");
                cs.AppendLine();
                cs.AppendLine("        private sealed class ProbeRow");
                cs.AppendLine("        {");
                cs.AppendLine("            public readonly ushort BoneId;");
                cs.AppendLine("            public readonly bool Anchor;");
                cs.AppendLine("            public readonly int ExpectedIndex;");
                cs.AppendLine("            public ProbeRow(ushort boneId, bool anchor, int expectedIndex) { BoneId = boneId; Anchor = anchor; ExpectedIndex = expectedIndex; }");
                cs.AppendLine("        }");
                cs.AppendLine();
                cs.AppendLine("        private static readonly ProbeRow[] Rows = new ProbeRow[]");
                cs.AppendLine("        {");
                foreach (var row in rows)
                    cs.AppendLine($"            new ProbeRow(0x{row.BoneId:X4}, {(row.Kind == "anchor" ? "true" : "false")}, {row.ExpectedCompositeIndex}),");
                cs.AppendLine("        };");
                cs.AppendLine();
                cs.AppendLine("        private static readonly ushort[] Sentinels = new ushort[]");
                cs.AppendLine("        {");
                foreach (var id in sentinels)
                    cs.AppendLine($"            0x{id:X4},");
                cs.AppendLine("        };");
                cs.AppendLine();
                cs.AppendLine("        public Main()");
                cs.AppendLine("        {");
                cs.AppendLine("            Tick += OnTick;");
                cs.AppendLine("            Interval = 250;");
                cs.AppendLine("        }");
                cs.AppendLine();
                cs.AppendLine("        private void OnTick(object sender, EventArgs e)");
                cs.AppendLine("        {");
                cs.AppendLine("            if (_ran) return;");
                cs.AppendLine("            _ran = true;");
                cs.AppendLine("            RunProbe();");
                cs.AppendLine("        }");
                cs.AppendLine();
                cs.AppendLine("        private static string Hex(ushort value) { return \"0x\" + value.ToString(\"X4\"); }");
                cs.AppendLine("        private static string JsonEscape(string value)");
                cs.AppendLine("        {");
                cs.AppendLine("            if (value == null) return \"\";");
                cs.AppendLine("            return value.Replace(\"\\\\\", \"\\\\\\\\\").Replace(\"\\\"\", \"\\\\\\\"\").Replace(\"\\r\", \"\\\\r\").Replace(\"\\n\", \"\\\\n\");");
                cs.AppendLine("        }");
                cs.AppendLine();
                cs.AppendLine("        private void RunProbe()");
                cs.AppendLine("        {");
                cs.AppendLine("            string outputPath = Path.Combine(Environment.CurrentDirectory, \"CTB-deer-runtime-bone-index-map.json\");");
                cs.AppendLine("            Ped deer = null;");
                cs.AppendLine("            try");
                cs.AppendLine("            {");
                cs.AppendLine("                Ped player = Game.Player.Character;");
                cs.AppendLine("                Vector3 position = player.GetOffsetPosition(new Vector3(0.0f, 4.0f, 0.0f));");
                cs.AppendLine("                deer = World.CreatePed(PedHash.a_c_deer_01, position, player.Heading);");
                cs.AppendLine("                if (deer == null || !deer.Exists()) throw new InvalidOperationException(\"Could not spawn A_C_Deer_01.\");");
                cs.AppendLine("                Wait(750);");
                cs.AppendLine();
                cs.AppendLine("                var sentinelReturns = new Dictionary<ushort, int>();");
                cs.AppendLine("                foreach (ushort id in Sentinels) sentinelReturns[id] = PED.GET_PED_BONE_INDEX(deer.Handle, (int)id);");
                cs.AppendLine("                var sentinelValues = new HashSet<int>(sentinelReturns.Values);");
                cs.AppendLine("                var native = new int[Rows.Length];");
                cs.AppendLine("                int anchorExact = 0;");
                cs.AppendLine("                int anchorTotal = 0;");
                cs.AppendLine("                int alternateResolved = 0;");
                cs.AppendLine("                var alternateIndexes = new Dictionary<int, int>();");
                cs.AppendLine("                int outOfRange = 0;");
                cs.AppendLine();
                cs.AppendLine("                for (int i = 0; i < Rows.Length; i++)");
                cs.AppendLine("                {");
                cs.AppendLine("                    ProbeRow row = Rows[i];");
                cs.AppendLine("                    int index = PED.GET_PED_BONE_INDEX(deer.Handle, (int)row.BoneId);");
                cs.AppendLine("                    native[i] = index;");
                cs.AppendLine("                    if (row.Anchor)");
                cs.AppendLine("                    {");
                cs.AppendLine("                        anchorTotal++;");
                cs.AppendLine("                        if (index == row.ExpectedIndex) anchorExact++;");
                cs.AppendLine("                    }");
                cs.AppendLine("                    else");
                cs.AppendLine("                    {");
                cs.AppendLine("                        bool inRange = index >= 0 && index < CompositeBoneCount;");
                cs.AppendLine("                        bool looksMissing = sentinelValues.Contains(index);");
                cs.AppendLine("                        if (!inRange) outOfRange++;");
                cs.AppendLine("                        if (inRange && !looksMissing)");
                cs.AppendLine("                        {");
                cs.AppendLine("                            alternateResolved++;");
                cs.AppendLine("                            alternateIndexes[index] = alternateIndexes.ContainsKey(index) ? alternateIndexes[index] + 1 : 1;");
                cs.AppendLine("                        }");
                cs.AppendLine("                    }");
                cs.AppendLine("                }");
                cs.AppendLine();
                cs.AppendLine("                int alternateCollisions = alternateIndexes.Values.Count(x => x > 1);");
                cs.AppendLine("                bool completeCandidate = anchorTotal == " + anchors.Count.ToString(CultureInfo.InvariantCulture) + " && anchorExact == anchorTotal && alternateResolved == " + alternates.Count.ToString(CultureInfo.InvariantCulture) + " && alternateCollisions == 0 && outOfRange == 0;");
                cs.AppendLine();
                cs.AppendLine("                var json = new StringBuilder();");
                cs.AppendLine("                json.AppendLine(\"{\");");
                cs.AppendLine("                json.AppendLine(\"  \\\"Format\\\": \\\"CTB-RDR2-RUNTIME-BONE-INDEX-MAP-v1\\\",\");");
                cs.AppendLine("                json.AppendLine(\"  \\\"PedName\\\": \\\"A_C_Deer_01\\\",\");");
                cs.AppendLine("                json.AppendLine(\"  \\\"PedModelHash\\\": \\\"0x423417A7\\\",\");");
                cs.AppendLine("                json.AppendLine(\"  \\\"CompositeBoneCount\\\": \" + CompositeBoneCount + \",\");");
                cs.AppendLine("                json.AppendLine(\"  \\\"AnchorExactMatches\\\": \" + anchorExact + \",\");");
                cs.AppendLine("                json.AppendLine(\"  \\\"AnchorTotal\\\": \" + anchorTotal + \",\");");
                cs.AppendLine("                json.AppendLine(\"  \\\"AlternateResolvedCandidates\\\": \" + alternateResolved + \",\");");
                cs.AppendLine("                json.AppendLine(\"  \\\"AlternateTotal\\\": " + alternates.Count.ToString(CultureInfo.InvariantCulture) + ",\");");
                cs.AppendLine("                json.AppendLine(\"  \\\"AlternateIndexCollisions\\\": \" + alternateCollisions + \",\");");
                cs.AppendLine("                json.AppendLine(\"  \\\"OutOfRangeAlternateIndexes\\\": \" + outOfRange + \",\");");
                cs.AppendLine("                json.AppendLine(\"  \\\"CompleteCandidate\\\": \" + (completeCandidate ? \"true\" : \"false\") + \",\");");
                cs.AppendLine("                json.AppendLine(\"  \\\"SentinelReturns\\\": [\");");
                cs.AppendLine("                for (int i = 0; i < Sentinels.Length; i++)");
                cs.AppendLine("                {");
                cs.AppendLine("                    ushort id = Sentinels[i];");
                cs.AppendLine("                    json.Append(\"    { \\\"BoneId\\\": \\\"\" + Hex(id) + \"\\\", \\\"NativeBoneIndex\\\": \" + sentinelReturns[id] + \" }\");");
                cs.AppendLine("                    json.AppendLine(i + 1 < Sentinels.Length ? \",\" : \"\");");
                cs.AppendLine("                }");
                cs.AppendLine("                json.AppendLine(\"  ],\");");
                cs.AppendLine("                json.AppendLine(\"  \\\"Rows\\\": [\");");
                cs.AppendLine("                for (int i = 0; i < Rows.Length; i++)");
                cs.AppendLine("                {");
                cs.AppendLine("                    ProbeRow row = Rows[i];");
                cs.AppendLine("                    int index = native[i];");
                cs.AppendLine("                    bool anchorMatch = row.Anchor && index == row.ExpectedIndex;");
                cs.AppendLine("                    bool looksMissing = sentinelValues.Contains(index);");
                cs.AppendLine("                    json.Append(\"    { \\\"BoneId\\\": \\\"\" + Hex(row.BoneId) + \"\\\", \\\"Kind\\\": \\\"\" + (row.Anchor ? \"anchor\" : \"alternate\") + \"\\\", \\\"NativeBoneIndex\\\": \" + index + \", \\\"ExpectedAnchorIndex\\\": \" + row.ExpectedIndex + \", \\\"AnchorMatch\\\": \" + (anchorMatch ? \"true\" : \"false\") + \", \\\"MatchesSentinelReturn\\\": \" + (looksMissing ? \"true\" : \"false\") + \" }\");");
                cs.AppendLine("                    json.AppendLine(i + 1 < Rows.Length ? \",\" : \"\");");
                cs.AppendLine("                }");
                cs.AppendLine("                json.AppendLine(\"  ]\");");
                cs.AppendLine("                json.AppendLine(\"}\");");
                cs.AppendLine("                File.WriteAllText(outputPath, json.ToString());");
                cs.AppendLine("                RDR2.UI.Screen.PrintSubtitle(\"CTB runtime bone probe complete: \" + anchorExact + \"/\" + anchorTotal + \" anchors, \" + alternateResolved + \" alternates. Output: \" + outputPath, 10000);");
                cs.AppendLine("            }");
                cs.AppendLine("            catch (Exception ex)");
                cs.AppendLine("            {");
                cs.AppendLine("                File.WriteAllText(outputPath, \"{\\n  \\\"Format\\\": \\\"CTB-RDR2-RUNTIME-BONE-INDEX-MAP-v1\\\",\\n  \\\"Error\\\": \\\"\" + JsonEscape(ex.ToString()) + \"\\\"\\n}\\n\");");
                cs.AppendLine("                RDR2.UI.Screen.PrintSubtitle(\"CTB runtime bone probe ERROR. See \" + outputPath, 10000);");
                cs.AppendLine("            }");
                cs.AppendLine("            finally");
                cs.AppendLine("            {");
                cs.AppendLine("                try { if (deer != null && deer.Exists()) deer.Delete(); } catch { }");
                cs.AppendLine("            }");
                cs.AppendLine("        }");
                cs.AppendLine("    }");
                cs.AppendLine("}");

                File.WriteAllText(scriptPath, cs.ToString());

                var readme = new StringBuilder();
                readme.AppendLine("CTB Creature Bridge v0.7.35 - RDR2 Runtime Bone Index Probe");
                readme.AppendLine();
                readme.AppendLine("PURPOSE");
                readme.AppendLine("Ask the live RDR2 runtime to resolve the 150 canonical deer animation BoneIds with PED.GET_PED_BONE_INDEX.");
                readme.AppendLine("The 46 known anchor IDs are checked against the expected 311-bone composite indexes before any alternate result can be trusted.");
                readme.AppendLine();
                readme.AppendLine("STORY MODE ONLY");
                readme.AppendLine("1. Use C++ ScriptHookRDR2 plus ScriptHookRDR2DotNet-V2 from the same current release/API package.");
                readme.AppendLine("2. Copy the generated CTB_RDR2_RuntimeBoneIndexProbe.cs file into <RDR2>\\scripts\\.");
                readme.AppendLine("3. Launch RDR2 STORY MODE. The script spawns one A_C_Deer_01 near the player, queries the IDs once, writes JSON, then deletes the deer.");
                readme.AppendLine("4. Send CTB-deer-runtime-bone-index-map.json back to the CTB project review.");
                readme.AppendLine("5. Remove/disable ScriptHookRDR2 and mods before entering Red Dead Online.");
                readme.AppendLine();
                readme.AppendLine("OUTPUT");
                readme.AppendLine("<RDR2>\\CTB-deer-runtime-bone-index-map.json");
                readme.AppendLine();
                readme.AppendLine("ACCEPTANCE RULE");
                readme.AppendLine("Do not promote the runtime map unless AnchorExactMatches == AnchorTotal == 46. Alternate IDs must then resolve to valid non-sentinel indexes and be collision-checked.");
                readme.AppendLine();
                readme.AppendLine("Generated input evidence:");
                readme.AppendLine(inputPath);
                File.WriteAllText(readmePath, readme.ToString());

                report.Rdr2RuntimeBoneIndexProbeInputPath = inputPath;
                report.Rdr2RuntimeBoneIndexProbeScriptPath = scriptPath;
                report.Rdr2RuntimeBoneIndexProbeReadmePath = readmePath;
                report.Rdr2RuntimeBoneIndexProbePackageWritten = true;
                report.Rdr2RuntimeBoneIndexProbeRotationIds = rotationIds.Count;
                report.Rdr2RuntimeBoneIndexProbeAnchorIds = anchors.Count;
                report.Rdr2RuntimeBoneIndexProbeAlternateIds = alternates.Count;

                log?.Invoke(
                    $"[RDR-ANIM] RDR2 runtime bone-index probe package READY: ids={rotationIds.Count:N0}, " +
                    $"anchors={anchors.Count:N0}, alternates={alternates.Count:N0}, script={scriptPath}");
                log?.Invoke($"[RDR-ANIM] RDR2 RUNTIME BONE INDEX INPUT: {inputPath}");
                log?.Invoke($"[RDR-ANIM] RDR2 RUNTIME BONE INDEX README: {readmePath}");
            }
            catch (Exception ex)
            {
                report.Rdr2RuntimeBoneIndexProbePackageWritten = false;
                report.Rdr2RuntimeBoneIndexProbeError = ex.Message;
                log?.Invoke($"[RDR-ANIM] RDR2 RUNTIME BONE INDEX PROBE PACKAGE ERROR: {ex.GetType().Name}: {ex.Message}");
            }
        }


        private static void WriteAuthoritativeGaitRsc7BakeManifest(
            Rdr2AnimationDiscoveryReport report,
            Action<string> log)
        {
            if (report == null ||
                !report.AuthoritativeGaitMegaAuthoritative)
                return;

            try
            {
                var manifestPath = report.OutputPath;
                if (string.IsNullOrWhiteSpace(manifestPath))
                    throw new InvalidOperationException("Animation report output path is empty.");

                const string animationsSuffix = ".animations.json";
                manifestPath = manifestPath.EndsWith(animationsSuffix, StringComparison.OrdinalIgnoreCase)
                    ? manifestPath.Substring(0, manifestPath.Length - animationsSuffix.Length) + ".rsc7-bake-manifest.json"
                    : manifestPath + ".rsc7-bake-manifest.json";

                var mappings = new List<object>();
                var uniqueAnimations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var animationReferences = 0;
                var resolvedReferences = 0;

                foreach (var map in report.AuthoritativeGaitMegaCanonicalMappings
                    .Where(x => x != null)
                    .OrderBy(x => x.DictionaryHash))
                {
                    var animations = new List<object>();
                    var refs = map.AnimationHashes?
                        .Where(x => !string.IsNullOrWhiteSpace(x))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList() ?? new List<string>();

                    foreach (var hash in refs)
                    {
                        animationReferences++;
                        var normalized = NormalizeAnimationLeaf(hash);
                        var entry = report.AnimationEntries
                            .Where(x => x != null &&
                                report.AuthoritativeGaitMegaPaths.Contains(
                                    x.SourcePath,
                                    StringComparer.OrdinalIgnoreCase) &&
                                string.Equals(
                                    NormalizeAnimationLeaf(x.Name),
                                    normalized,
                                    StringComparison.OrdinalIgnoreCase))
                            .OrderByDescending(x => x.MatchedSkeletonTags)
                            .ThenBy(x => x.MissingSkeletonTags)
                            .ThenByDescending(x => x.Tracks)
                            .FirstOrDefault();

                        if (entry == null)
                        {
                            animations.Add(new
                            {
                                Reference = hash,
                                Resolved = false,
                            });
                            continue;
                        }

                        resolvedReferences++;
                        uniqueAnimations.Add(entry.Name ?? hash);
                        animations.Add(new
                        {
                            Reference = hash,
                            Resolved = true,
                            Name = entry.Name,
                            entry.DictionaryName,
                            entry.SourcePath,
                            entry.FrameCount,
                            entry.Duration,
                            entry.Tracks,
                            entry.UniqueBoneIds,
                            entry.MatchedSkeletonTags,
                            entry.MissingSkeletonTags,
                            entry.RootPositionTracks,
                            entry.RootRotationTracks,
                            entry.IncrementalFloatChannels,
                            entry.Flags,
                            entry.Signature,
                        });
                    }

                    mappings.Add(new
                    {
                        map.DictionaryName,
                        DictionaryHash = FormatHash(map.DictionaryHash),
                        map.GaitLabels,
                        map.ClipName,
                        ClipNameHash = FormatHash(map.ClipNameHash),
                        map.ClipType,
                        AnimationReferences = refs,
                        Animations = animations,
                    });
                }

                var complete =
                    mappings.Count == report.AuthoritativeGaitMegaCanonicalMappings.Count &&
                    mappings.Count == 5 &&
                    animationReferences == report.AuthoritativeGaitMegaCanonicalAnimationReferences &&
                    resolvedReferences == animationReferences &&
                    uniqueAnimations.Count == report.AuthoritativeGaitMegaUniqueCanonicalAnimations;

                report.Rsc7BakeManifestPath = manifestPath;
                report.Rsc7BakeManifestMappings = mappings.Count;
                report.Rsc7BakeManifestAnimationReferences = animationReferences;
                report.Rsc7BakeManifestResolvedAnimationReferences = resolvedReferences;
                report.Rsc7BakeManifestUniqueAnimations = uniqueAnimations.Count;
                report.Rsc7BakeManifestError = complete
                    ? null
                    : "Authoritative gait bake-manifest reconstruction did not match the verified mega-container proof.";

                if (!complete)
                {
                    report.Rsc7BakeManifestWritten = false;
                    log?.Invoke(
                        $"[RDR-ANIM] RSC7 BAKE MANIFEST BLOCKED: mappings={mappings.Count:N0}/5, " +
                        $"refs={resolvedReferences:N0}/{animationReferences:N0}, " +
                        $"uniqueAnimations={uniqueAnimations.Count:N0}/{report.AuthoritativeGaitMegaUniqueCanonicalAnimations:N0}");
                    return;
                }

                var manifest = new
                {
                    Format = "CTB-RSC7-GAIT-BAKE-MANIFEST-v1",
                    report.PedName,
                    report.SourceSkeletonBones,
                    report.ReadyForRsc7Bake,
                    TrackMap = new
                    {
                        report.Rsc7TrackMapPath,
                        report.Rsc7TrackMapWritten,
                        report.Rsc7TrackMapAuthoritative,
                        report.Rsc7TrackMapUniqueAnimations,
                        report.Rsc7TrackMapResolvedAnimations,
                        report.Rsc7TrackMapTracks,
                        report.Rsc7TrackMapZeroBoneTracks,
                        report.Rsc7TrackMapDirectTagTracks,
                        report.Rsc7TrackMapUnresolvedTracks,
                        report.Rsc7TrackMapDirectTagBoneIds,
                        report.Rsc7TrackMapUnresolvedBoneIds,
                        report.Rsc7TrackMapIndexCandidateBoneIds,
                        report.Rsc7TrackMapErrors,
                        report.Rsc7TrackMapError,
                    },
                    BoneIdSemanticProbe = new
                    {
                        report.Rsc8BoneIdSemanticProbePath,
                        report.Rsc8BoneIdSemanticProbeWritten,
                        report.Rsc8BoneIdSemanticUnresolvedIds,
                        report.Rsc8BoneIdSemanticRanges,
                        report.Rsc8BoneIdSemanticSignatures,
                        report.Rsc8BoneIdSemanticRuntimeHits,
                        report.Rsc8BoneIdSemanticByteSwapTagMatches,
                        report.Rsc8BoneIdSemanticClearHighBitTagMatches,
                        report.Rsc8BoneIdSemanticByteSwapClearHighBitTagMatches,
                        report.Rsc8BoneIdSemanticErrors,
                        report.Rsc8BoneIdSemanticError,
                    },
                    SeedBonesMapProbe = new
                    {
                        report.Rsc8SeedBoneMapProbePath,
                        report.Rsc8SeedBoneMapProbeWritten,
                        report.Rsc8SeedBoneMapEntries,
                        report.Rsc8SeedBoneMapKeyEqualsTag,
                        report.Rsc8SeedBoneMapCanonicalIds,
                        report.Rsc8SeedBoneMapPriorUnresolvedIds,
                        report.Rsc8SeedBoneMapPriorUnresolvedHits,
                        report.Rsc8SeedBoneMapLinkedPriorUnresolvedHits,
                        report.Rsc8SeedBoneMapRemainingUnresolvedIds,
                        report.Rsc8SeedBoneMapAmbiguousLinks,
                        report.Rsc8SeedBoneMapUnlinkedHits,
                        report.Rsc8SeedBoneMapProofComplete,
                        report.Rsc8SeedBoneMapErrors,
                        report.Rsc8SeedBoneMapError,
                    },
                    MappingNamespaceProbe = new
                    {
                        report.Rsc8MappingNamespaceProbePath,
                        report.Rsc8MappingNamespaceProbeWritten,
                        report.Rsc8MappingNamespaceRotationIds,
                        report.Rsc8MappingNamespaceSeedMapEntries,
                        report.Rsc8MappingNamespaceRotationSeedIntersection,
                        report.Rsc8MappingNamespaceRotationOnlyIds,
                        report.Rsc8MappingNamespaceSeedOnlyIds,
                        report.Rsc8MappingNamespaceUnresolvedValueHits,
                        report.Rsc8MappingNamespaceRemainingIds,
                        report.Rsc8MappingNamespaceNodesVisited,
                        report.Rsc8MappingNamespaceReflectionErrors,
                        report.Rsc8MappingNamespaceErrors,
                        report.Rsc8MappingNamespaceError,
                    },
                    MappingStructureProbe = new
                    {
                        report.Rsc8MappingStructureProbePath,
                        report.Rsc8MappingStructureProbeWritten,
                        report.Rsc8MappingStructureRotationRows,
                        report.Rsc8MappingStructureSeedBones,
                        report.Rsc8MappingStructureAnchorTotal,
                        report.Rsc8MappingStructureIntegralVectors,
                        report.Rsc8MappingStructurePermutationCandidates,
                        report.Rsc8MappingStructureBestAnchorMatches,
                        report.Rsc8MappingStructureNodesVisited,
                        report.Rsc8MappingStructureReflectionErrors,
                        report.Rsc8MappingStructureErrors,
                        report.Rsc8MappingStructureError,
                    },
                    AnimationRigSkeletonCensus = new
                    {
                        report.Rsc8AnimationRigCensusPath,
                        report.Rsc8AnimationRigCensusWritten,
                        report.Rsc8AnimationRigYftEntriesTotal,
                        report.Rsc8AnimationRigYftRawScanned,
                        report.Rsc8AnimationRigBytesScanned,
                        report.Rsc8AnimationRigRawHitFiles,
                        report.Rsc8AnimationRigSkeletonsLoaded,
                        report.Rsc8AnimationRigPerfectCandidates,
                        report.Rsc8AnimationRigBestRotationMatches,
                        report.Rsc8AnimationRigBestAlternateMatches,
                        report.Rsc8AnimationRigBestSkeletonBones,
                        report.Rsc8AnimationRigBestPath,
                        report.Rsc8AnimationRigScanTruncated,
                        report.Rsc8AnimationRigErrors,
                        report.Rsc8AnimationRigError,
                    },
                    AnimationBoneNameCensus = new
                    {
                        report.Rsc8AnimationBoneNameCensusPath,
                        report.Rsc8AnimationBoneNameCensusWritten,
                        report.Rsc8AnimationBoneNameYftEntriesTotal,
                        report.Rsc8AnimationBoneNameSkeletonsLoaded,
                        report.Rsc8AnimationBoneNameAnchorTotal,
                        report.Rsc8AnimationBoneNameAnchorObserved,
                        report.Rsc8AnimationBoneNameAnchorExactMatches,
                        report.Rsc8AnimationBoneNameAlternateTotal,
                        report.Rsc8AnimationBoneNameAlternateObserved,
                        report.Rsc8AnimationBoneNameExactAlternateLinks,
                        report.Rsc8AnimationBoneNameUniqueAlternateLinks,
                        report.Rsc8AnimationBoneNameAmbiguousAlternateIds,
                        report.Rsc8AnimationBoneNameCollisionTargets,
                        report.Rsc8AnimationBoneNameRemainingAlternateIds,
                        report.Rsc8AnimationBoneNameErrors,
                        report.Rsc8AnimationBoneNameError,
                    },
                    Rdr2RuntimeBoneIndexProbe = new
                    {
                        report.Rdr2RuntimeBoneIndexProbeInputPath,
                        report.Rdr2RuntimeBoneIndexProbeScriptPath,
                        report.Rdr2RuntimeBoneIndexProbeReadmePath,
                        report.Rdr2RuntimeBoneIndexProbePackageWritten,
                        report.Rdr2RuntimeBoneIndexProbeRotationIds,
                        report.Rdr2RuntimeBoneIndexProbeAnchorIds,
                        report.Rdr2RuntimeBoneIndexProbeAlternateIds,
                        report.Rdr2RuntimeBoneIndexProbeError,
                    },
                    AnimationPositionSignatureProbe = new
                    {
                        report.Rsc8AnimationPositionSignatureProbePath,
                        report.Rsc8AnimationPositionSignatureProbeWritten,
                        report.Rsc8AnimationPositionRows,
                        report.Rsc8AnimationPositionAnchorRows,
                        report.Rsc8AnimationPositionAnchorMatches,
                        report.Rsc8AnimationPositionAnchorMaxDistance,
                        report.Rsc8AnimationPositionAlternateRows,
                        report.Rsc8AnimationPositionStaticAlternateRows,
                        report.Rsc8AnimationPositionCandidateLinks,
                        report.Rsc8AnimationPositionUniqueAlternateLinks,
                        report.Rsc8AnimationPositionCollisionTargets,
                        report.Rsc8AnimationPositionRemainingAlternateIds,
                        report.Rsc8AnimationPositionRemainingSeedBones,
                        report.Rsc8AnimationPositionCalibrated,
                        report.Rsc8AnimationPositionErrors,
                        report.Rsc8AnimationPositionError,
                    },
                    AnimationGlobalPositionAssignmentProbe = new
                    {
                        report.Rsc8AnimationGlobalPositionProbePath,
                        report.Rsc8AnimationGlobalPositionProbeWritten,
                        report.Rsc8AnimationGlobalPositionAnchorRows,
                        report.Rsc8AnimationGlobalPositionAnchorMatches,
                        report.Rsc8AnimationGlobalPositionAnchorMaxDistance,
                        report.Rsc8AnimationGlobalPositionCalibrated,
                        report.Rsc8AnimationGlobalPositionAlternateRows,
                        report.Rsc8AnimationGlobalPositionSeedBones,
                        report.Rsc8AnimationGlobalPositionAssignedRows,
                        report.Rsc8AnimationGlobalPositionAssignedNearest,
                        report.Rsc8AnimationGlobalPositionAmbiguousRows,
                        report.Rsc8AnimationGlobalPositionWithin0025,
                        report.Rsc8AnimationGlobalPositionWithin0050,
                        report.Rsc8AnimationGlobalPositionWithin0100,
                        report.Rsc8AnimationGlobalPositionMissingAlternateIds,
                        report.Rsc8AnimationGlobalPositionUnmatchedSeedBones,
                        report.Rsc8AnimationGlobalPositionMeanDistance,
                        report.Rsc8AnimationGlobalPositionMedianDistance,
                        report.Rsc8AnimationGlobalPositionMaxDistance,
                        report.Rsc8AnimationGlobalPositionErrors,
                        report.Rsc8AnimationGlobalPositionError,
                    },
                    AnimationTemporalRotationFingerprintProbe = new
                    {
                        report.Rsc8AnimationTemporalRotationFingerprintPath,
                        report.Rsc8AnimationTemporalRotationFingerprintWritten,
                        report.Rsc8AnimationTemporalRotationFingerprintBins,
                        report.Rsc8AnimationTemporalRotationFingerprintAnimations,
                        report.Rsc8AnimationTemporalRotationFingerprintRotationTracks,
                        report.Rsc8AnimationTemporalRotationFingerprintUniqueRotationIds,
                        report.Rsc8AnimationTemporalRotationFingerprintDirectAnchorIds,
                        report.Rsc8AnimationTemporalRotationFingerprintAlternateIds,
                        report.Rsc8AnimationTemporalRotationFingerprintValidQuaternionSamples,
                        report.Rsc8AnimationTemporalRotationFingerprintInvalidQuaternionSamples,
                        report.Rsc8AnimationTemporalRotationFingerprintUnitLikeQuaternionSamples,
                        report.Rsc8AnimationTemporalRotationFingerprintTracksWithMotion,
                        report.Rsc8AnimationTemporalRotationFingerprintSignFlipsCorrected,
                        report.Rsc8AnimationTemporalRotationFingerprintErrors,
                        report.Rsc8AnimationTemporalRotationFingerprintError,
                    },
                    StaticRotationBindPoseProbe = new
                    {
                        report.Rsc8StaticRotationBindProbePath,
                        report.Rsc8StaticRotationBindProbeWritten,
                        report.Rsc8StaticRotationBindStaticAnchorRows,
                        report.Rsc8StaticRotationBindAnchorTop1,
                        report.Rsc8StaticRotationBindAnchorTop3,
                        report.Rsc8StaticRotationBindAnchorMedianAngleDeg,
                        report.Rsc8StaticRotationBindAnchorMaxAngleDeg,
                        report.Rsc8StaticRotationBindConvention,
                        report.Rsc8StaticRotationBindAlternateRows,
                        report.Rsc8StaticRotationBindAssignedRows,
                        report.Rsc8StaticRotationBindAssignedNearest,
                        report.Rsc8StaticRotationBindAmbiguousRows,
                        report.Rsc8StaticRotationBindMissingAlternateIds,
                        report.Rsc8StaticRotationBindErrors,
                        report.Rsc8StaticRotationBindError,
                    },
                    CombinedStaticTransformProbe = new
                    {
                        report.Rsc8CombinedStaticTransformProbePath,
                        report.Rsc8CombinedStaticTransformProbeWritten,
                        report.Rsc8CombinedStaticTransformCalibrationRows,
                        report.Rsc8CombinedStaticTransformAnchorTop1,
                        report.Rsc8CombinedStaticTransformAnchorTop3,
                        report.Rsc8CombinedStaticTransformPositionWeight,
                        report.Rsc8CombinedStaticTransformAlternateRows,
                        report.Rsc8CombinedStaticTransformAssignedRows,
                        report.Rsc8CombinedStaticTransformAssignedBest,
                        report.Rsc8CombinedStaticTransformAmbiguousRows,
                        report.Rsc8CombinedStaticTransformWithinCalibratedBoth,
                        report.Rsc8CombinedStaticTransformHighConfidenceRows,
                        report.Rsc8CombinedStaticTransformMissingPositionRows,
                        report.Rsc8CombinedStaticTransformErrors,
                        report.Rsc8CombinedStaticTransformError,
                    },
                    AuthoritativeGaitMega = new
                    {
                        FileHash = FormatHash(report.AuthoritativeGaitMegaFileHash),
                        report.AuthoritativeGaitMegaDictionaryName,
                        Paths = report.AuthoritativeGaitMegaPaths,
                        CanonicalMappings = report.AuthoritativeGaitMegaCanonicalMappings.Count,
                        AnimationReferences = report.AuthoritativeGaitMegaCanonicalAnimationReferences,
                        UniqueAnimations = report.AuthoritativeGaitMegaUniqueCanonicalAnimations,
                        DecodePassed = report.AuthoritativeGaitMegaDecodePassed,
                        DecodeTotal = report.AuthoritativeGaitMegaDecodeAnimations,
                        FiniteSamples = report.AuthoritativeGaitMegaDecodeFiniteSamples,
                        TotalSamples = report.AuthoritativeGaitMegaDecodeSamples,
                    },
                    Mappings = mappings,
                };

                File.WriteAllText(
                    manifestPath,
                    JsonSerializer.Serialize(
                        manifest,
                        new JsonSerializerOptions { WriteIndented = true }));

                report.Rsc7BakeManifestWritten = true;
                log?.Invoke(
                    $"[RDR-ANIM] RSC7 BAKE INPUT MANIFEST READY: path={manifestPath}, " +
                    $"mappings={mappings.Count:N0}/5, refs={resolvedReferences:N0}/{animationReferences:N0}, " +
                    $"uniqueAnimations={uniqueAnimations.Count:N0}, " +
                    $"trackMapAuthoritative={(report.Rsc7TrackMapAuthoritative ? "YES" : "NO")}, " +
                    $"readyForProductionBake={(report.ReadyForRsc7Bake ? "YES" : "NO")}");
            }
            catch (Exception ex)
            {
                report.Rsc7BakeManifestWritten = false;
                report.Rsc7BakeManifestError = ex.Message;
                log?.Invoke($"[RDR-ANIM] RSC7 BAKE MANIFEST ERROR: {ex.Message}");
            }
        }


        private static void ProbeAuthoritativeMotionSetDictionaries(
            Rpf8FileManager manager,
            HashSet<ushort> skeletonTags,
            HashSet<string> seen,
            Rdr2AnimationDiscoveryReport report,
            Action<string> log)
        {
            if (manager == null || report == null || skeletonTags == null || seen == null) return;
            var dfm = manager.DataFileMgr;
            if (dfm?.EnabledDataFiles == null) return;

            // v0.7.15 completed both the semantic clip_creatures_mammal family scan
            // and a full 36,296-YCD raw scan. Neither resolved 0x322DBB3B as an
            // internal top-level YCD dictionary identity. Treat that result as a
            // rejected mapping hypothesis and follow the stronger authoritative
            // locomotion edge proven by v0.7.11 instead:
            //   DEER TASK_LOCO -> motions collection -> MotionSet -> MOTION_SETS
            // The normal deer collection 0xC780FE33 references MotionSet 0x97F5DD77,
            // which resolves exactly to MOTION_SETS entry 440. Motion-set DictionaryIds
            // are expected to point at streamed motion animation dictionaries (YADs).
            // This checkpoint is diagnostic/hydration only; it does not open the
            // production RSC7 bake gate by itself.

            const uint normalDeerCollection = 0xC780FE33;
            const uint normalSelector = 0x4F485502;

            var candidates = report.LocoCollectionGraphEntries
                .Where(graph => graph != null && graph.ExactCollectionMatch && graph.MotionSetKeyLinks != null)
                .SelectMany(graph => graph.MotionSetKeyLinks
                    .Where(link => link != null &&
                                   string.Equals(link.ResourceKind, "MOTION_SETS_FILE", StringComparison.OrdinalIgnoreCase) &&
                                   link.Hash != 0 && !string.IsNullOrWhiteSpace(link.Path) && link.EntryIndex >= 0)
                    .Select(link => new
                    {
                        Graph = graph,
                        Link = link,
                        Priority = graph.CollectionIdentifier == normalDeerCollection &&
                                   graph.SelectorHash == normalSelector ? 2 :
                                   graph.CollectionIdentifier == normalDeerCollection ? 1 : 0,
                    }))
                .OrderByDescending(x => x.Priority)
                .ThenBy(x => x.Link.Path, StringComparer.OrdinalIgnoreCase)
                .ThenBy(x => x.Link.EntryIndex)
                .ToList();

            report.AuthoritativeMotionSetProbeLinks = candidates.Count;
            log?.Invoke($"[RDR-ANIM] Authoritative motion-set probe: links={candidates.Count:N0}");

            var processedEntries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var loadedYads = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var candidate in candidates)
            {
                var graph = candidate.Graph;
                var source = candidate.Link;
                var entryKey = $"{source.Path}|{source.EntryIndex}|{source.Hash}";
                if (!processedEntries.Add(entryKey)) continue;

                try
                {
                    var bag = manager.GetFileDataBag(source.Path);
                    if (bag == null)
                    {
                        report.AuthoritativeMotionSetErrors++;
                        continue;
                    }

                    object exactEntry = null;
                    string exactKeyText = source.KeyText;
                    uint exactKeyHash = 0;
                    foreach (var indexed in EnumerateDataBagIndexedEntries(bag, Math.Max(source.EntryIndex + 1, 1200)))
                    {
                        if (indexed.Index != source.EntryIndex) continue;
                        if (!TryGetDataBagEntryKeyHash(indexed.Entry, out exactKeyHash, out var keyText) || exactKeyHash == 0)
                            break;
                        exactKeyText = keyText ?? exactKeyText;
                        if (exactKeyHash == source.Hash) exactEntry = indexed.Entry;
                        break;
                    }

                    if (exactEntry == null)
                    {
                        report.AuthoritativeMotionSetErrors++;
                        log?.Invoke(
                            $"[RDR-ANIM] authoritative-motion-set-error stage=exact-entry collection={FormatHash(graph.CollectionIdentifier)} " +
                            $"motionSet={FormatHash(source.Hash)} expectedEntry={source.EntryIndex} actualKey={FormatHash(exactKeyHash)}");
                        continue;
                    }

                    report.AuthoritativeMotionSetEntries++;
                    var semantic = FlattenDataBagSemanticScalars(exactEntry, 16, 60000, 6000);
                    log?.Invoke(
                        $"[RDR-ANIM] authoritative-motion-set-entry collection={FormatHash(graph.CollectionIdentifier)} " +
                        $"selector={(string.IsNullOrWhiteSpace(graph.SelectorText) ? FormatHash(graph.SelectorHash) : graph.SelectorText)} " +
                        $"motionSet={FormatHash(source.Hash)} entry={source.EntryIndex} key={exactKeyText ?? FormatHash(source.Hash)} " +
                        $"scalars={semantic.Count:N0} exact=YES");

                    var dictionaryNames = new Dictionary<int, string>();
                    var dictionaryHashes = new Dictionary<int, uint>();
                    uint fallbackHash = 0;
                    string fallbackName = null;

                    foreach (var scalar in semantic)
                    {
                        if (string.IsNullOrWhiteSpace(scalar)) continue;

                        var textMatch = Regex.Match(
                            scalar,
                            @"^entry\.Item\.DictionaryIds\[(?<index>\d+)\]=(?<value>.*)$",
                            RegexOptions.IgnoreCase);
                        if (textMatch.Success &&
                            int.TryParse(textMatch.Groups["index"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var textIndex))
                        {
                            dictionaryNames[textIndex] = textMatch.Groups["value"].Value.Trim();
                            continue;
                        }

                        var hashMatch = Regex.Match(
                            scalar,
                            @"^entry\.Item\.DictionaryIds\[(?<index>\d+)\]\.Hash=(?<value>\d+)$",
                            RegexOptions.IgnoreCase);
                        if (hashMatch.Success &&
                            int.TryParse(hashMatch.Groups["index"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var hashIndex) &&
                            uint.TryParse(hashMatch.Groups["value"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var dictionaryHash))
                        {
                            dictionaryHashes[hashIndex] = dictionaryHash;
                            continue;
                        }

                        if (scalar.StartsWith("entry.Item.FallbackId=", StringComparison.OrdinalIgnoreCase))
                            fallbackName = scalar.Substring("entry.Item.FallbackId=".Length).Trim();
                        else if (scalar.StartsWith("entry.Item.FallbackId.Hash=", StringComparison.OrdinalIgnoreCase))
                        {
                            var raw = scalar.Substring("entry.Item.FallbackId.Hash=".Length).Trim();
                            uint.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out fallbackHash);
                        }
                    }

                    var indices = dictionaryNames.Keys
                        .Concat(dictionaryHashes.Keys)
                        .Distinct()
                        .OrderBy(x => x)
                        .ToArray();

                    if (indices.Length == 0)
                    {
                        log?.Invoke(
                            $"[RDR-ANIM] authoritative-motion-set-entry-no-dictionaries motionSet={FormatHash(source.Hash)} " +
                            $"fallback={(fallbackHash == 0 ? (fallbackName ?? "-") : FormatHash(fallbackHash))}");
                    }

                    foreach (var dictionaryIndex in indices)
                    {
                        dictionaryNames.TryGetValue(dictionaryIndex, out var dictionaryName);
                        dictionaryHashes.TryGetValue(dictionaryIndex, out var dictionaryHash);
                        if (dictionaryHash == 0 && !string.IsNullOrWhiteSpace(dictionaryName))
                        {
                            if (!TryParseCollisionHash(dictionaryName, out dictionaryHash))
                                dictionaryHash = new JenkHash(dictionaryName.ToLowerInvariant()).Hash;
                        }
                        if (dictionaryHash == 0) continue;

                        report.AuthoritativeMotionSetDictionaryReferences++;

                        Rpf8FileEntry yadEntry = null;
                        try { yadEntry = dfm.TryGetStreamEntry(new JenkHash(dictionaryHash), Rpf8FileExt.yad); }
                        catch { }
                        if (yadEntry == null)
                        {
                            yadEntry = manager.EntryDict.Values
                                .OfType<Rpf8FileEntry>()
                                .FirstOrDefault(x => x.FileExtId == Rpf8FileExt.yad && x.FileHash.Hash == dictionaryHash);
                        }

                        Rpf8FileEntry ycdEntry = null;
                        try { ycdEntry = dfm.TryGetStreamEntry(new JenkHash(dictionaryHash), Rpf8FileExt.ycd); }
                        catch { }
                        if (ycdEntry == null)
                        {
                            ycdEntry = manager.EntryDict.Values
                                .OfType<Rpf8FileEntry>()
                                .FirstOrDefault(x => x.FileExtId == Rpf8FileExt.ycd && x.FileHash.Hash == dictionaryHash);
                        }

                        var link = new Rdr2AuthoritativeMotionSetLink
                        {
                            SourceCollectionIdentifier = graph.CollectionIdentifier,
                            SelectorHash = graph.SelectorHash,
                            SelectorText = graph.SelectorText,
                            MotionSetHash = source.Hash,
                            MotionSetPath = source.Path,
                            MotionSetEntryIndex = source.EntryIndex,
                            MotionSetKeyText = exactKeyText ?? source.KeyText,
                            DictionaryIndex = dictionaryIndex,
                            DictionaryName = dictionaryName,
                            DictionaryHash = dictionaryHash,
                            FallbackName = fallbackName,
                            FallbackHash = fallbackHash,
                            YadPath = yadEntry?.Path,
                            YadFileHash = yadEntry?.FileHash.Hash ?? 0,
                            ExactYad = yadEntry != null,
                            YadResolutionKind = yadEntry != null ? "exact-stream-hash" : null,
                            YcdPath = ycdEntry?.Path,
                            YcdFileHash = ycdEntry?.FileHash.Hash ?? 0,
                            ExactYcd = ycdEntry != null,
                            Evidence = "TASK_LOCO -> motions collection -> exact MOTION_SETS key -> DictionaryId -> streamed animation resource",
                            MotionSetSemanticScalars = semantic.Take(300).ToList(),
                        };

                        if (yadEntry != null)
                        {
                            report.AuthoritativeMotionSetExactYadLinks++;
                            try
                            {
                                var yad = manager.LoadFilePack<YadFile>(yadEntry);
                                var dict = yad?.Anims;
                                if (dict != null)
                                {
                                    link.YadDictionaryName = dict.Name;
                                    link.YadDictionaryHash = dict.NameHash.ToString();
                                    link.YadAnimationCount = dict.Animations?.Length ?? 0;

                                    if (loadedYads.Add(yadEntry.Path ?? dictionaryHash.ToString(CultureInfo.InvariantCulture)))
                                    {
                                        var animationsBefore = report.AnimationEntries.Count;
                                        report.AnimationDictionaries++;
                                        AddDictionary(
                                            dict,
                                            "authoritative-motion-set-yad",
                                            yadEntry.Path,
                                            skeletonTags,
                                            report,
                                            seen,
                                            log: null);
                                        var added = Math.Max(0, report.AnimationEntries.Count - animationsBefore);
                                        report.AuthoritativeMotionSetYadsLoaded++;
                                        report.AuthoritativeMotionSetAnimationsAdded += added;

                                        log?.Invoke(
                                            $"[RDR-ANIM] authoritative-motion-yad path={yadEntry.Path} " +
                                            $"dict={dict.Name ?? "(unknown)"} animations={link.YadAnimationCount:N0} added={added:N0}");

                                        foreach (var anim in (dict.Animations ?? Array.Empty<Rsc8Anim>()).Where(x => x != null).Take(16))
                                        {
                                            log?.Invoke(
                                                $"[RDR-ANIM] authoritative-motion-yad-animation dict={dict.Name ?? "(unknown)"} " +
                                                $"name={anim.Name ?? "(unknown)"} frames={anim.FrameCount:N0} duration={anim.Duration:0.000}s " +
                                                $"tracks={anim.BoneIds.Items?.Length ?? 0:N0}");
                                        }
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                report.AuthoritativeMotionSetErrors++;
                                link.Error = ex.GetType().Name + ": " + ex.Message;
                            }
                        }

                        report.AuthoritativeMotionSetLinks.Add(link);
                        log?.Invoke(
                            $"[RDR-ANIM] authoritative-motion-dictionary collection={FormatHash(graph.CollectionIdentifier)} " +
                            $"motionSet={FormatHash(source.Hash)} index={dictionaryIndex} " +
                            $"name={(string.IsNullOrWhiteSpace(dictionaryName) ? "-" : dictionaryName)} hash={FormatHash(dictionaryHash)} " +
                            $"yad={(yadEntry?.Path ?? "-")} exactYad={(yadEntry != null ? "YES" : "NO")} " +
                            $"ycd={(ycdEntry?.Path ?? "-")} exactYcd={(ycdEntry != null ? "YES" : "NO")}");
                    }
                }
                catch (Exception ex)
                {
                    report.AuthoritativeMotionSetErrors++;
                    if (report.AuthoritativeMotionSetErrors <= 20)
                        log?.Invoke(
                            $"[RDR-ANIM] authoritative-motion-set-error stage=probe motionSet={FormatHash(source.Hash)} " +
                            $"path={source.Path} error={ex.GetType().Name}: {ex.Message}");
                }
            }

            ResolveAuthoritativeMotionDictionaryYads(
                manager,
                skeletonTags,
                seen,
                report,
                loadedYads,
                log);

            log?.Invoke(
                $"[RDR-ANIM] Authoritative motion-set result: links={report.AuthoritativeMotionSetProbeLinks:N0}, " +
                $"entries={report.AuthoritativeMotionSetEntries:N0}, dictionaries={report.AuthoritativeMotionSetDictionaryReferences:N0}, " +
                $"exactYads={report.AuthoritativeMotionSetExactYadLinks:N0}, loadedYads={report.AuthoritativeMotionSetYadsLoaded:N0}, " +
                $"animationsAdded={report.AuthoritativeMotionSetAnimationsAdded:N0}, " +
                $"yadScan={report.AuthoritativeMotionYadFilesScanned:N0}/{report.AuthoritativeMotionYadEntriesTotal:N0}, " +
                $"yadMatches={report.AuthoritativeMotionYadExactMatches:N0}, yadTruncated={(report.AuthoritativeMotionYadScanTruncated ? "YES" : "NO")}, " +
                $"errors={report.AuthoritativeMotionSetErrors + report.AuthoritativeMotionYadScanErrors:N0}");
        }


        private static void ResolveAuthoritativeMotionDictionaryYads(
            Rpf8FileManager manager,
            HashSet<ushort> skeletonTags,
            HashSet<string> seen,
            Rdr2AnimationDiscoveryReport report,
            HashSet<string> loadedYads,
            Action<string> log)
        {
            if (manager == null || report == null || skeletonTags == null || seen == null || loadedYads == null) return;

            var unresolved = report.AuthoritativeMotionSetLinks
                .Where(x => x != null && x.DictionaryHash != 0 && !x.ExactYad)
                .GroupBy(x => x.DictionaryHash)
                .ToDictionary(g => g.Key, g => g.ToList());
            if (unresolved.Count == 0) return;

            // v0.7.16 proved that exact stream-file-hash lookup is not the right mapping
            // for the authoritative MotionSet DictionaryIds (normal deer 0x30F6D52C,
            // injured 0xD838F35A, etc.). v0.7.19 therefore treats those values as
            // logical/internal animation-dictionary identities and checks the actual
            // RSC8 YAD dictionary NameHash instead of assuming DictionaryId == YAD file hash.
            const int yadEntryBudget = 50000;
            var allYads = manager.EntryDict.Values
                .OfType<Rpf8FileEntry>()
                .Where(x => x.FileExtId == Rpf8FileExt.yad)
                .GroupBy(x => x.Path ?? (x.FileHash.Hash.ToString(CultureInfo.InvariantCulture) + ".yad"), StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .OrderBy(x => x.Path, StringComparer.OrdinalIgnoreCase)
                .ToList();

            report.AuthoritativeMotionYadEntriesTotal = allYads.Count;
            report.AuthoritativeMotionYadScanTruncated = allYads.Count > yadEntryBudget;
            log?.Invoke(
                $"[RDR-ANIM] Logical motion YAD scan: targets={unresolved.Count:N0}, totalYad={allYads.Count:N0}, " +
                $"budget={yadEntryBudget:N0}");

            foreach (var yadEntry in allYads.Take(yadEntryBudget))
            {
                report.AuthoritativeMotionYadFilesScanned++;
                try
                {
                    var yad = manager.LoadFilePack<YadFile>(yadEntry);
                    var dict = yad?.Anims;
                    if (dict == null) continue;

                    uint internalHash = 0;
                    TryGetHashLikeUInt(dict.NameHash, out internalHash, out _);
                    if (internalHash == 0 && !string.IsNullOrWhiteSpace(dict.Name))
                    {
                        if (!TryParseCollisionHash(dict.Name, out internalHash))
                            internalHash = new JenkHash(dict.Name.ToLowerInvariant()).Hash;
                    }
                    if (internalHash == 0 || !unresolved.ContainsKey(internalHash)) continue;

                    var match = new Rdr2AuthoritativeMotionYadMatch
                    {
                        DictionaryHash = internalHash,
                        DictionaryName = unresolved[internalHash]
                            .Select(x => x.DictionaryName)
                            .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)),
                        YadPath = yadEntry.Path,
                        YadFileHash = yadEntry.FileHash.Hash,
                        InternalDictionaryName = dict.Name,
                        InternalDictionaryHash = internalHash,
                        AnimationCount = dict.Animations?.Length ?? 0,
                        Evidence = "exact loaded YAD Anims.NameHash == authoritative MOTION_SETS DictionaryId",
                    };
                    report.AuthoritativeMotionYadMatches.Add(match);
                    report.AuthoritativeMotionYadExactMatches++;

                    log?.Invoke(
                        $"[RDR-ANIM] logical-motion-yad-match target={FormatHash(internalHash)} path={yadEntry.Path} " +
                        $"fileHash={FormatHash(yadEntry.FileHash.Hash)} dict={dict.Name ?? "(unknown)"} " +
                        $"animations={match.AnimationCount:N0}");
                }
                catch (Exception ex)
                {
                    report.AuthoritativeMotionYadScanErrors++;
                    if (report.AuthoritativeMotionYadScanErrors <= 20)
                    {
                        log?.Invoke(
                            $"[RDR-ANIM] logical-motion-yad-error path={yadEntry.Path} " +
                            $"error={ex.GetType().Name}: {ex.Message}");
                    }
                }
            }

            foreach (var pair in unresolved)
            {
                var matches = report.AuthoritativeMotionYadMatches
                    .Where(x => x.DictionaryHash == pair.Key)
                    .ToList();
                var unique = matches.Count == 1 && !report.AuthoritativeMotionYadScanTruncated;

                log?.Invoke(
                    $"[RDR-ANIM] logical-motion-yad-target hash={FormatHash(pair.Key)} " +
                    $"matches={matches.Count:N0} authoritative={(unique ? "YES" : "NO")}");

                if (!unique) continue;
                var match = matches[0];

                Rpf8FileEntry matchedEntry = manager.EntryDict.Values
                    .OfType<Rpf8FileEntry>()
                    .FirstOrDefault(x => x.FileExtId == Rpf8FileExt.yad &&
                                         string.Equals(x.Path, match.YadPath, StringComparison.OrdinalIgnoreCase));
                if (matchedEntry == null) continue;

                YadFile matchedYad = null;
                Rsc8AnimDictionary matchedDict = null;
                try
                {
                    matchedYad = manager.LoadFilePack<YadFile>(matchedEntry);
                    matchedDict = matchedYad?.Anims;
                }
                catch (Exception ex)
                {
                    report.AuthoritativeMotionYadScanErrors++;
                    log?.Invoke(
                        $"[RDR-ANIM] logical-motion-yad-error stage=authoritative-reload path={match.YadPath} " +
                        $"error={ex.GetType().Name}: {ex.Message}");
                }
                if (matchedDict == null) continue;

                foreach (var link in pair.Value)
                {
                    link.YadPath = match.YadPath;
                    link.YadFileHash = match.YadFileHash;
                    link.YadDictionaryName = match.InternalDictionaryName;
                    link.YadDictionaryHash = FormatHash(match.InternalDictionaryHash);
                    link.YadAnimationCount = match.AnimationCount;
                    link.ExactYad = true;
                    link.YadResolutionKind = "exact-internal-dictionary-hash";
                    report.AuthoritativeMotionSetExactYadLinks++;
                }

                if (loadedYads.Add(match.YadPath ?? pair.Key.ToString(CultureInfo.InvariantCulture)))
                {
                    var animationsBefore = report.AnimationEntries.Count;
                    report.AnimationDictionaries++;
                    AddDictionary(
                        matchedDict,
                        "authoritative-motion-set-yad-internal",
                        match.YadPath,
                        skeletonTags,
                        report,
                        seen,
                        log: null);
                    var added = Math.Max(0, report.AnimationEntries.Count - animationsBefore);
                    report.AuthoritativeMotionSetYadsLoaded++;
                    report.AuthoritativeMotionSetAnimationsAdded += added;

                    log?.Invoke(
                        $"[RDR-ANIM] authoritative-motion-yad path={match.YadPath} " +
                        $"dict={matchedDict.Name ?? "(unknown)"} animations={match.AnimationCount:N0} added={added:N0} " +
                        $"resolution=exact-internal-dictionary-hash");

                    foreach (var anim in (matchedDict.Animations ?? Array.Empty<Rsc8Anim>()).Where(x => x != null).Take(24))
                    {
                        log?.Invoke(
                            $"[RDR-ANIM] authoritative-motion-yad-animation dict={matchedDict.Name ?? "(unknown)"} " +
                            $"name={anim.Name ?? "(unknown)"} frames={anim.FrameCount:N0} duration={anim.Duration:0.000}s " +
                            $"tracks={anim.BoneIds.Items?.Length ?? 0:N0}");
                    }
                }
            }

            log?.Invoke(
                $"[RDR-ANIM] Logical motion YAD result: scanned={report.AuthoritativeMotionYadFilesScanned:N0}/{report.AuthoritativeMotionYadEntriesTotal:N0}, " +
                $"matches={report.AuthoritativeMotionYadExactMatches:N0}, " +
                $"truncated={(report.AuthoritativeMotionYadScanTruncated ? "YES" : "NO")}, " +
                $"errors={report.AuthoritativeMotionYadScanErrors:N0}");
        }


        private static void ProbeAuthoritativeMotionDictionaryMetadataReferences(
            Rpf8FileManager manager,
            Rdr2AnimationDiscoveryReport report,
            Action<string> log)
        {
            if (manager == null || report == null) return;
            var dfm = manager.DataFileMgr;
            if (dfm?.EnabledDataFiles == null) return;

            // v0.7.18 completed a full 12,996-YAD internal NameHash scan and found zero
            // matches for the exact MotionSet DictionaryIds (normal deer 0x30F6D52C,
            // injured 0xD838F35A, alternate 0x72C1DF54). Do not keep guessing at the
            // streamed resource layer. v0.7.19 asks the metadata graph itself where those
            // exact IDs are referenced: scan every enabled DataFile for the hashes, then
            // semantic-decode only hit files. The originating MOTION_SETS file is marked
            // self/source evidence; any other exact hit is a downstream edge worth following.
            var targetLinks = report.AuthoritativeMotionSetLinks
                .Where(x => x != null && x.DictionaryHash != 0)
                .GroupBy(x => x.DictionaryHash)
                .ToDictionary(g => g.Key, g => g.ToList());
            if (targetLinks.Count == 0) return;

            report.AuthoritativeMotionDictionaryMetadataTargets = targetLinks.Count;
            var sourcePaths = new HashSet<string>(
                targetLinks.Values.SelectMany(x => x)
                    .Select(x => x.MotionSetPath)
                    .Where(x => !string.IsNullOrWhiteSpace(x)),
                StringComparer.OrdinalIgnoreCase);

            var allEntries = new Dictionary<string, (string Type, Rpf8FileEntry Entry)>(StringComparer.OrdinalIgnoreCase);
            foreach (var typeName in dfm.EnabledDataFiles.Keys.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                object container;
                try { container = dfm.EnabledDataFiles[typeName]; }
                catch { continue; }
                if (container is not IEnumerable enumerable) continue;

                var count = 0;
                foreach (var item in enumerable)
                {
                    if (item is not Rpf8FileEntry entry || string.IsNullOrWhiteSpace(entry.Path)) continue;
                    count++;
                    if (count > 8192) break;
                    if (!allEntries.ContainsKey(entry.Path)) allEntries.Add(entry.Path, (typeName, entry));
                    if (allEntries.Count >= 24000) break;
                }
                if (allEntries.Count >= 24000) break;
            }

            report.AuthoritativeMotionDictionaryMetadataCandidateFiles = allEntries.Count;
            log?.Invoke(
                $"[RDR-ANIM] Motion dictionary metadata probe: targets={targetLinks.Count:N0}, " +
                $"candidateFiles={allEntries.Count:N0}, enabledTypes={dfm.EnabledDataFiles.Count:N0}");
            foreach (var target in targetLinks.OrderBy(x => x.Key))
            {
                var name = target.Value.Select(x => x.DictionaryName).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));
                log?.Invoke(
                    $"[RDR-ANIM] motion-dict-meta-target hash={FormatHash(target.Key)} " +
                    $"name={(string.IsNullOrWhiteSpace(name) ? "-" : name)} refs={target.Value.Count:N0}");
            }

            static uint ReadUInt32LE(byte[] data, int offset) =>
                (uint)data[offset] |
                ((uint)data[offset + 1] << 8) |
                ((uint)data[offset + 2] << 16) |
                ((uint)data[offset + 3] << 24);

            static uint ReadUInt32BE(byte[] data, int offset) =>
                ((uint)data[offset] << 24) |
                ((uint)data[offset + 1] << 16) |
                ((uint)data[offset + 2] << 8) |
                data[offset + 3];

            const long maxTotalBytes = 1536L * 1024L * 1024L;
            const int maxFileBytes = 64 * 1024 * 1024;
            var targetHashes = new HashSet<uint>(targetLinks.Keys);
            var matchedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var hitKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var pair in allEntries)
            {
                if (report.AuthoritativeMotionDictionaryMetadataBytesScanned >= maxTotalBytes)
                {
                    report.AuthoritativeMotionDictionaryMetadataScanTruncated = true;
                    break;
                }

                var typeName = pair.Value.Type;
                var entry = pair.Value.Entry;
                byte[] data;
                try { data = manager.GetFileData(entry.Path); }
                catch (Exception ex)
                {
                    report.AuthoritativeMotionDictionaryMetadataErrors++;
                    if (report.AuthoritativeMotionDictionaryMetadataErrors <= 20)
                        log?.Invoke($"[RDR-ANIM] motion-dict-meta-error stage=raw type={typeName} path={entry.Path} error={ex.GetType().Name}: {ex.Message}");
                    continue;
                }
                if (data == null || data.Length == 0) continue;
                if (data.Length > maxFileBytes) continue;

                report.AuthoritativeMotionDictionaryMetadataFilesScanned++;
                report.AuthoritativeMotionDictionaryMetadataBytesScanned += data.LongLength;
                var found = new Dictionary<uint, (int Offset, string Evidence)>();
                if (data.Length >= 4)
                {
                    for (var i = 0; i <= data.Length - 4; i++)
                    {
                        var le = ReadUInt32LE(data, i);
                        if (targetHashes.Contains(le) && !found.ContainsKey(le))
                            found.Add(le, (i, "hash-le"));
                        var be = ReadUInt32BE(data, i);
                        if (be != le && targetHashes.Contains(be) && !found.ContainsKey(be))
                            found.Add(be, (i, "hash-be"));
                        if (found.Count == targetHashes.Count) break;
                    }
                }

                foreach (var hit in found)
                {
                    var downstream = !sourcePaths.Contains(entry.Path);
                    var key = $"{entry.Path}|{hit.Key}|{hit.Value.Evidence}";
                    if (!hitKeys.Add(key)) continue;

                    matchedFiles.Add(entry.Path);
                    report.AuthoritativeMotionDictionaryMetadataRawHits++;
                    if (downstream) report.AuthoritativeMotionDictionaryMetadataDownstreamRawHits++;
                    var name = targetLinks[hit.Key]
                        .Select(x => x.DictionaryName)
                        .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));

                    if (report.AuthoritativeMotionDictionaryMetadataHits.Count < 400)
                    {
                        report.AuthoritativeMotionDictionaryMetadataHits.Add(new Rdr2RawMetadataReferenceHit
                        {
                            DataFileType = typeName,
                            Path = entry.Path,
                            FileSize = data.Length,
                            TokenKind = "motion-set-dictionary-id",
                            TokenName = name ?? FormatHash(hit.Key),
                            TokenHash = hit.Key,
                            Evidence = hit.Value.Evidence,
                            ByteOffset = hit.Value.Offset,
                            Downstream = downstream,
                        });
                    }

                    if (report.AuthoritativeMotionDictionaryMetadataRawHits <= 120)
                    {
                        log?.Invoke(
                            $"[RDR-ANIM] motion-dict-meta-hit type={typeName} path={entry.Path} " +
                            $"hash={FormatHash(hit.Key)} evidence={hit.Value.Evidence} offset={hit.Value.Offset:N0} " +
                            $"downstream={(downstream ? "YES" : "NO")}");
                    }
                }
            }

            foreach (var path in matchedFiles.Take(120))
            {
                if (!allEntries.TryGetValue(path, out var source)) continue;
                object bag = null;
                try { bag = manager.GetFileDataBag(path); }
                catch (Exception ex)
                {
                    report.AuthoritativeMotionDictionaryMetadataErrors++;
                    if (report.AuthoritativeMotionDictionaryMetadataErrors <= 20)
                        log?.Invoke($"[RDR-ANIM] motion-dict-meta-error stage=databag type={source.Type} path={path} error={ex.GetType().Name}: {ex.Message}");
                }
                if (bag == null) continue;
                report.AuthoritativeMotionDictionaryMetadataSemanticFilesDecoded++;

                var fileHashes = report.AuthoritativeMotionDictionaryMetadataHits
                    .Where(x => string.Equals(x.Path, path, StringComparison.OrdinalIgnoreCase) && x.TokenHash != 0)
                    .Select(x => x.TokenHash)
                    .Distinct()
                    .ToArray();
                if (fileHashes.Length == 0) continue;

                foreach (var indexed in EnumerateDataBagIndexedEntries(bag, 30000))
                {
                    var semantic = FlattenDataBagSemanticScalars(indexed.Entry, 14, 22000, 1400);
                    if (semantic.Count == 0) continue;
                    TryGetDataBagEntryKeyHash(indexed.Entry, out var entryKeyHash, out var entryKeyText);

                    foreach (var hash in fileHashes)
                    {
                        var hashSuffix = ".Hash=" + hash.ToString(CultureInfo.InvariantCulture);
                        var matching = semantic.Where(line =>
                        {
                            if (string.IsNullOrWhiteSpace(line)) return false;
                            if (line.EndsWith(hashSuffix, StringComparison.OrdinalIgnoreCase)) return true;
                            var eq = line.IndexOf('=');
                            if (eq < 0 || eq + 1 >= line.Length) return false;
                            var value = line.Substring(eq + 1).Trim();
                            return TryParseCollisionHash(value, out var parsed) && parsed == hash;
                        }).Take(32).ToList();
                        if (matching.Count == 0) continue;

                        var downstream = !sourcePaths.Contains(path);
                        report.AuthoritativeMotionDictionaryMetadataSemanticHits++;
                        if (downstream) report.AuthoritativeMotionDictionaryMetadataDownstreamSemanticHits++;
                        var name = targetLinks[hash]
                            .Select(x => x.DictionaryName)
                            .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));

                        if (report.AuthoritativeMotionDictionaryMetadataHits.Count < 500)
                        {
                            report.AuthoritativeMotionDictionaryMetadataHits.Add(new Rdr2RawMetadataReferenceHit
                            {
                                DataFileType = source.Type,
                                Path = path,
                                TokenKind = "motion-set-dictionary-id",
                                TokenName = name ?? FormatHash(hash),
                                TokenHash = hash,
                                Evidence = "databag-semantic",
                                ByteOffset = -1,
                                Downstream = downstream,
                                EntryIndex = indexed.Index,
                                EntryKeyHash = entryKeyHash,
                                EntryKeyText = entryKeyText,
                                MatchingScalars = matching,
                                SemanticScalars = semantic.Take(900).ToList(),
                            });
                        }

                        if (report.AuthoritativeMotionDictionaryMetadataSemanticHits <= 120)
                        {
                            log?.Invoke(
                                $"[RDR-ANIM] motion-dict-meta-semantic type={source.Type} path={path} " +
                                $"entry={indexed.Index} key={entryKeyText ?? (entryKeyHash == 0 ? "-" : FormatHash(entryKeyHash))} " +
                                $"hash={FormatHash(hash)} downstream={(downstream ? "YES" : "NO")} " +
                                $"fields={string.Join(",", matching.Select(x => x.Split('=')[0]).Take(12))}");
                        }
                    }
                }
            }

            var downstreamTypes = report.AuthoritativeMotionDictionaryMetadataHits
                .Where(x => x.Downstream && !string.IsNullOrWhiteSpace(x.DataFileType))
                .GroupBy(x => x.DataFileType, StringComparer.OrdinalIgnoreCase)
                .Select(g => $"{g.Key}:{g.Count()}")
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                .Take(20)
                .ToArray();

            log?.Invoke(
                $"[RDR-ANIM] Motion dictionary metadata result: targets={report.AuthoritativeMotionDictionaryMetadataTargets:N0}, " +
                $"candidates={report.AuthoritativeMotionDictionaryMetadataCandidateFiles:N0}, " +
                $"files={report.AuthoritativeMotionDictionaryMetadataFilesScanned:N0}, bytes={report.AuthoritativeMotionDictionaryMetadataBytesScanned:N0}, " +
                $"rawHits={report.AuthoritativeMotionDictionaryMetadataRawHits:N0}, downstreamRaw={report.AuthoritativeMotionDictionaryMetadataDownstreamRawHits:N0}, " +
                $"semanticFiles={report.AuthoritativeMotionDictionaryMetadataSemanticFilesDecoded:N0}, semanticHits={report.AuthoritativeMotionDictionaryMetadataSemanticHits:N0}, " +
                $"downstreamSemantic={report.AuthoritativeMotionDictionaryMetadataDownstreamSemanticHits:N0}, " +
                $"truncated={(report.AuthoritativeMotionDictionaryMetadataScanTruncated ? "YES" : "NO")}, " +
                $"errors={report.AuthoritativeMotionDictionaryMetadataErrors:N0}, " +
                $"downstreamTypes={(downstreamTypes.Length == 0 ? "-" : string.Join(";", downstreamTypes))}");
        }


        private static void ProbeMovementReferenceCrossLinks(
            Rpf8FileManager manager,
            Rdr2AnimationDiscoveryReport report,
            Action<string> log)
        {
            if (manager == null || report == null) return;
            var dfm = manager.DataFileMgr;
            if (dfm?.EnabledDataFiles == null) return;

            // v0.7.3 proved that the authoritative DEER TASK_LOCO entries contain
            // Loco__MotionReference records with CollectionIdentifier + selector hashes.
            // v0.7.4 tested the simplest interpretation (TASK_LOCO hash == top-level
            // MOTION_SETS/CLIP_SETS key) and the real preflight returned links=0.
            // v0.7.5 preserved that negative result and expanded the resolver:
            // exact TASK_LOCO hashes are searched inside semantic MOTION_SETS values,
            // then any exact CLIP_SETS top-level hashes referenced by the matched motion
            // entry are followed. A bounded target-deer CLIP_SETS semantic fallback is
            // also used only when no stronger motion-set chain resolves.
            var seedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var context in report.MovementMetadataEntryContexts
                .Where(x => string.Equals(x.DataFileType, "TASK_LOCO_FILE", StringComparison.OrdinalIgnoreCase) &&
                            x.SemanticScalars != null))
            {
                foreach (var scalar in context.SemanticScalars)
                {
                    if (string.IsNullOrWhiteSpace(scalar)) continue;
                    var match = Regex.Match(
                        scalar,
                        @"^entry\.(?<path>.+?(?:CollectionIdentifier|OdAJOFA_0xE532732B))\.Hash=(?<hash>\d+)$",
                        RegexOptions.IgnoreCase);
                    if (!match.Success || !uint.TryParse(match.Groups["hash"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var hash) || hash == 0)
                        continue;

                    var path = match.Groups["path"].Value;
                    var kind = path.EndsWith("CollectionIdentifier", StringComparison.OrdinalIgnoreCase)
                        ? "task-loco-collection"
                        : "task-loco-motion-selector";
                    var key = $"{kind}|{hash}";
                    if (!seedKeys.Add(key)) continue;

                    report.MovementReferenceSeeds.Add(new Rdr2MovementReferenceSeed
                    {
                        Kind = kind,
                        Hash = hash,
                        SourceDataFileType = context.DataFileType,
                        SourcePath = context.Path,
                        SourceEntryIndex = context.EntryIndex,
                        SourceFieldPath = path,
                    });
                }
            }

            report.MovementReferenceSeedCount = report.MovementReferenceSeeds.Count;
            log?.Invoke($"[RDR-ANIM] Movement reference xref: seeds={report.MovementReferenceSeedCount:N0}");
            foreach (var seed in report.MovementReferenceSeeds.Take(40))
                log?.Invoke($"[RDR-ANIM] movement-xref-seed kind={seed.Kind} hash={FormatHash(seed.Hash)} source={seed.SourceDataFileType}[{seed.SourceEntryIndex}] field={seed.SourceFieldPath}");

            if (report.MovementReferenceSeeds.Count == 0) return;

            var motionIndex = new Dictionary<uint, List<(string Path, int Index, string KeyText, object Entry)>>();
            var clipIndex = new Dictionary<uint, List<(string Path, int Index, string KeyText, object Entry)>>();
            var motionEntries = new List<(string Path, int Index, uint KeyHash, string KeyText, object Entry)>();
            var clipEntries = new List<(string Path, int Index, uint KeyHash, string KeyText, object Entry)>();

            void IndexType(
                string dataFileType,
                Dictionary<uint, List<(string Path, int Index, string KeyText, object Entry)>> index,
                List<(string Path, int Index, uint KeyHash, string KeyText, object Entry)> allEntries)
            {
                if (!dfm.EnabledDataFiles.ContainsKey(dataFileType)) return;
                var container = dfm.EnabledDataFiles[dataFileType] as IEnumerable;
                if (container == null) return;

                foreach (var item in container)
                {
                    if (item is not Rpf8FileEntry fileEntry) continue;
                    object bag = null;
                    try { bag = manager.GetFileDataBag(fileEntry.Path); }
                    catch (Exception ex)
                    {
                        report.MovementReferenceCrossLinkErrors++;
                        if (report.MovementReferenceCrossLinkErrors <= 10)
                            log?.Invoke($"[RDR-ANIM] movement-xref-error type={dataFileType} path={fileEntry.Path} error={ex.GetType().Name}: {ex.Message}");
                    }
                    if (bag == null) continue;

                    var count = 0;
                    foreach (var pair in EnumerateDataBagIndexedEntries(bag, 12000))
                    {
                        count++;
                        if (!TryGetDataBagEntryKeyHash(pair.Entry, out var keyHash, out var keyText) || keyHash == 0) continue;
                        allEntries.Add((fileEntry.Path, pair.Index, keyHash, keyText, pair.Entry));
                        if (!index.TryGetValue(keyHash, out var list))
                        {
                            list = new List<(string Path, int Index, string KeyText, object Entry)>();
                            index[keyHash] = list;
                        }
                        list.Add((fileEntry.Path, pair.Index, keyText, pair.Entry));
                    }
                    log?.Invoke($"[RDR-ANIM] movement-xref-index type={dataFileType} path={fileEntry.Path} entries={count:N0} uniqueKeys={index.Count:N0}");
                }
            }

            IndexType("MOTION_SETS_FILE", motionIndex, motionEntries);
            IndexType("CLIP_SETS_FILE", clipIndex, clipEntries);
            report.MovementReferenceMotionSetIndexKeys = motionIndex.Count;
            report.MovementReferenceClipSetIndexKeys = clipIndex.Count;

            var knownYcds = report.LocomotionYcdCandidates
                .Where(x => x.TargetAnimalMatch && !string.IsNullOrWhiteSpace(x.Name) && !string.IsNullOrWhiteSpace(x.Path))
                .OrderByDescending(x => x.TotalScore)
                .ToArray();

            Rdr2LocomotionYcdCandidate FindKnownYcd(string keyText, IEnumerable<string> semantic)
            {
                var values = semantic?.ToArray() ?? Array.Empty<string>();
                foreach (var ycd in knownYcds)
                {
                    if (!string.IsNullOrWhiteSpace(keyText) && keyText.IndexOf(ycd.Name, StringComparison.OrdinalIgnoreCase) >= 0)
                        return ycd;
                    if (values.Any(x => x != null && x.IndexOf(ycd.Name, StringComparison.OrdinalIgnoreCase) >= 0))
                        return ycd;
                }
                return null;
            }

            HashSet<uint> ExtractHashes(IEnumerable<string> semantic)
            {
                var hashes = new HashSet<uint>();
                if (semantic == null) return hashes;
                foreach (var line in semantic)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var m = Regex.Match(line, @"\.Hash=(?<hash>\d+)$", RegexOptions.IgnoreCase);
                    if (m.Success && uint.TryParse(m.Groups["hash"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var hash) && hash != 0)
                        hashes.Add(hash);
                }
                return hashes;
            }

            List<string> MatchingHashScalars(IEnumerable<string> semantic, uint hash, int max)
            {
                var suffix = ".Hash=" + hash.ToString(CultureInfo.InvariantCulture);
                return (semantic ?? Array.Empty<string>())
                    .Where(x => x != null && x.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                    .Take(max)
                    .ToList();
            }

            void RecordSemanticHit(
                string dataFileType,
                string path,
                int entryIndex,
                uint entryKeyHash,
                string entryKeyText,
                Rdr2MovementReferenceSeed seed,
                IEnumerable<string> semantic,
                Rdr2LocomotionYcdCandidate ycd)
            {
                var matching = MatchingHashScalars(semantic, seed.Hash, 24);
                var key = $"{dataFileType}|{path}|{entryIndex}|{seed.Kind}|{seed.Hash}";
                if (!report.MovementReferenceSemanticHitKeys.Add(key)) return;

                report.MovementReferenceSemanticHits.Add(new Rdr2MovementReferenceSemanticHit
                {
                    DataFileType = dataFileType,
                    Path = path,
                    EntryIndex = entryIndex,
                    EntryKeyHash = entryKeyHash,
                    EntryKeyText = entryKeyText,
                    SeedKind = seed.Kind,
                    SeedHash = seed.Hash,
                    MatchingScalars = matching,
                    KnownYcdName = ycd?.Name,
                    KnownYcdPath = ycd?.Path,
                });

                log?.Invoke(
                    $"[RDR-ANIM] movement-xref-semantic-hit type={dataFileType} seed={FormatHash(seed.Hash)} kind={seed.Kind} " +
                    $"entry={entryKeyText ?? FormatHash(entryKeyHash)}@{entryIndex} ycd={ycd?.Name ?? "-"} " +
                    $"fields={(matching.Count == 0 ? "-" : string.Join(",", matching.Select(x => x.Split('=')[0]).Take(8)))}");
            }

            void AddLink(Rdr2MovementReferenceCrossLink link)
            {
                var key = $"{link.SeedKind}|{link.SeedHash}|{link.MotionSetPath}|{link.MotionSetEntryIndex}|{link.ClipSetPath}|{link.ClipSetEntryIndex}|{link.YcdPath}";
                if (!report.MovementReferenceCrossLinkKeys.Add(key)) return;
                report.MovementReferenceCrossLinks.Add(link);
                if (!string.IsNullOrWhiteSpace(link.YcdPath))
                {
                    var ycdKey = $"{link.YcdPath}|{link.YcdName}";
                    if (report.MovementReferenceAuthoritativeYcdKeys.Add(ycdKey))
                    {
                        report.MovementReferenceAuthoritativeYcdMatches.Add(new Rdr2MovementReferenceYcdMatch
                        {
                            YcdPath = link.YcdPath,
                            YcdName = link.YcdName,
                            SeedKind = link.SeedKind,
                            SeedHash = link.SeedHash,
                            MotionSetPath = link.MotionSetPath,
                            MotionSetEntryIndex = link.MotionSetEntryIndex,
                            ClipSetPath = link.ClipSetPath,
                            ClipSetEntryIndex = link.ClipSetEntryIndex,
                            Evidence = link.Evidence,
                        });
                    }
                }
            }

            // Keep the v0.7.4 top-level-key hypothesis as a permanent negative/positive test.
            foreach (var seed in report.MovementReferenceSeeds)
            {
                if (clipIndex.TryGetValue(seed.Hash, out var directClips))
                {
                    foreach (var clip in directClips.Take(12))
                    {
                        var clipSemantic = FlattenDataBagSemanticScalars(clip.Entry, 10, 10000, 700);
                        var ycd = FindKnownYcd(clip.KeyText, clipSemantic);
                        AddLink(new Rdr2MovementReferenceCrossLink
                        {
                            SeedKind = seed.Kind,
                            SeedHash = seed.Hash,
                            ClipSetPath = clip.Path,
                            ClipSetEntryIndex = clip.Index,
                            ClipSetKeyHash = seed.Hash,
                            ClipSetKeyText = clip.KeyText,
                            YcdName = ycd?.Name,
                            YcdPath = ycd?.Path,
                            Evidence = "TASK_LOCO reference hash == CLIP_SETS top-level key",
                            ClipSetSemanticScalars = clipSemantic,
                        });
                    }
                }

                if (!motionIndex.TryGetValue(seed.Hash, out var motions)) continue;
                foreach (var motion in motions.Take(12))
                {
                    var motionSemantic = FlattenDataBagSemanticScalars(motion.Entry, 12, 16000, 1200);
                    var motionHashes = ExtractHashes(motionSemantic);
                    var matchedClipHashes = motionHashes.Where(clipIndex.ContainsKey).Distinct().Take(80).ToArray();

                    if (matchedClipHashes.Length == 0)
                    {
                        AddLink(new Rdr2MovementReferenceCrossLink
                        {
                            SeedKind = seed.Kind,
                            SeedHash = seed.Hash,
                            MotionSetPath = motion.Path,
                            MotionSetEntryIndex = motion.Index,
                            MotionSetKeyHash = seed.Hash,
                            MotionSetKeyText = motion.KeyText,
                            Evidence = "TASK_LOCO reference hash == MOTION_SETS top-level key; no CLIP_SETS key intersection yet",
                            MotionSetSemanticScalars = motionSemantic,
                        });
                    }

                    foreach (var clipHash in matchedClipHashes)
                    {
                        foreach (var clip in clipIndex[clipHash].Take(12))
                        {
                            var clipSemantic = FlattenDataBagSemanticScalars(clip.Entry, 10, 10000, 700);
                            var ycd = FindKnownYcd(clip.KeyText, clipSemantic);
                            AddLink(new Rdr2MovementReferenceCrossLink
                            {
                                SeedKind = seed.Kind,
                                SeedHash = seed.Hash,
                                MotionSetPath = motion.Path,
                                MotionSetEntryIndex = motion.Index,
                                MotionSetKeyHash = seed.Hash,
                                MotionSetKeyText = motion.KeyText,
                                ClipSetPath = clip.Path,
                                ClipSetEntryIndex = clip.Index,
                                ClipSetKeyHash = clipHash,
                                ClipSetKeyText = clip.KeyText,
                                YcdName = ycd?.Name,
                                YcdPath = ycd?.Path,
                                Evidence = "TASK_LOCO reference -> MOTION_SETS top-level key -> exact semantic hash intersection -> CLIP_SETS key",
                                MotionSetSemanticScalars = motionSemantic,
                                ClipSetSemanticScalars = clipSemantic,
                            });
                        }
                    }
                }
            }

            // v0.7.5: the real v0.7.4 run proved none of the 24 DEER TASK_LOCO
            // hashes were MOTION_SETS/CLIP_SETS top-level keys. Search the semantic
            // values of every motion-set entry for those exact hashes instead.
            var semanticSeeds = report.MovementReferenceSeeds.ToList();
            if (report.MovementClipSetHash != 0)
            {
                semanticSeeds.Add(new Rdr2MovementReferenceSeed
                {
                    Kind = "ped-movement-clipset",
                    Hash = report.MovementClipSetHash,
                    SourceDataFileType = "PED_METADATA_FILE",
                    SourcePath = report.PedName,
                    SourceEntryIndex = -1,
                    SourceFieldPath = "MovementClipSet",
                });
            }

            var seedsByHash = semanticSeeds
                .GroupBy(x => x.Hash)
                .ToDictionary(x => x.Key, x => x.ToArray());
            var seedHashSet = new HashSet<uint>(seedsByHash.Keys);
            report.MovementReferenceSemanticTargetCount = semanticSeeds.Count;

            // Resolve selector/reference hashes back inside the same authoritative TASK_LOCO
            // record before treating them as external resource IDs. The v0.7.3 dump already
            // showed examples such as 0x1EC01CE0 reappearing as local map keys and
            // 0x2187B493 as a Controllers key. These are diagnostic internal edges; they
            // do not open the production bake gate by themselves.
            foreach (var context in report.MovementMetadataEntryContexts
                .Where(x => string.Equals(x.DataFileType, "TASK_LOCO_FILE", StringComparison.OrdinalIgnoreCase) &&
                            x.SemanticScalars != null))
            {
                foreach (var seed in report.MovementReferenceSeeds
                    .Where(x => string.Equals(x.Kind, "task-loco-motion-selector", StringComparison.OrdinalIgnoreCase)))
                {
                    var suffix = ".Hash=" + seed.Hash.ToString(CultureInfo.InvariantCulture);
                    var localMatches = context.SemanticScalars
                        .Where(x => x != null &&
                                    x.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) &&
                                    x.IndexOf("CollectionIdentifier", StringComparison.OrdinalIgnoreCase) < 0 &&
                                    x.IndexOf("OdAJOFA_0xE532732B", StringComparison.OrdinalIgnoreCase) < 0)
                        .Take(24)
                        .ToList();
                    if (localMatches.Count == 0) continue;

                    var key = $"TASK_LOCO_LOCAL|{context.Path}|{context.EntryIndex}|{seed.Hash}";
                    if (report.MovementReferenceSemanticHitKeys.Add(key))
                    {
                        report.MovementReferenceTaskLocoLocalSelectorHits++;
                        report.MovementReferenceSemanticHits.Add(new Rdr2MovementReferenceSemanticHit
                        {
                            DataFileType = "TASK_LOCO_LOCAL",
                            Path = context.Path,
                            EntryIndex = context.EntryIndex,
                            EntryKeyText = $"TASK_LOCO[{context.EntryIndex}]",
                            SeedKind = seed.Kind,
                            SeedHash = seed.Hash,
                            MatchingScalars = localMatches,
                        });
                        log?.Invoke(
                            $"[RDR-ANIM] movement-xref-local-selector seed={FormatHash(seed.Hash)} entry=TASK_LOCO[{context.EntryIndex}] " +
                            $"matches={localMatches.Count:N0} fields={string.Join(",", localMatches.Select(x => x.Split('=')[0]).Take(10))}");
                    }
                }
            }

            // v0.7.6: the real v0.7.5 preflight proved that exact first-order
            // TASK_LOCO hashes still do not occur inside MOTION_SETS or target-deer
            // CLIP_SETS semantics. However several selector hashes resolve locally
            // inside the same authoritative TASK_LOCO record. Follow those *local*
            // selector branches one step further and collect their descendant Key
            // hashes. Also collect keys from the TASK_LOCO motion-type map. These are
            // second-order diagnostic seeds only; they are NOT allowed to open the
            // production bake gate in this checkpoint.
            var derivedSeedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void AddDerivedSeed(
                string kind,
                uint hash,
                Rdr2MovementMetadataEntryContext context,
                string fieldPath,
                uint parentHash,
                string evidence)
            {
                if (hash == 0 || context == null) return;
                var key = $"{kind}|{hash}|{context.Path}|{context.EntryIndex}|{fieldPath}|{parentHash}";
                if (!derivedSeedKeys.Add(key)) return;
                report.MovementReferenceDerivedSeeds.Add(new Rdr2MovementReferenceSeed
                {
                    Kind = kind,
                    Hash = hash,
                    SourceDataFileType = context.DataFileType,
                    SourcePath = context.Path,
                    SourceEntryIndex = context.EntryIndex,
                    SourceFieldPath = fieldPath,
                    ParentHash = parentHash,
                    Evidence = evidence,
                });
            }

            foreach (var context in report.MovementMetadataEntryContexts
                .Where(x => string.Equals(x.DataFileType, "TASK_LOCO_FILE", StringComparison.OrdinalIgnoreCase) &&
                            x.SemanticScalars != null))
            {
                // A selector can reappear as a local dictionary/map key. Descendant Key
                // hashes under that exact branch are the strongest second-order candidates.
                foreach (var selector in report.MovementReferenceSeeds
                    .Where(x => string.Equals(x.Kind, "task-loco-motion-selector", StringComparison.OrdinalIgnoreCase)))
                {
                    var selectorSuffix = ".Hash=" + selector.Hash.ToString(CultureInfo.InvariantCulture);
                    var localSelectorPaths = context.SemanticScalars
                        .Where(x => x != null &&
                                    x.EndsWith(selectorSuffix, StringComparison.OrdinalIgnoreCase) &&
                                    x.IndexOf("CollectionIdentifier", StringComparison.OrdinalIgnoreCase) < 0 &&
                                    x.IndexOf("OdAJOFA_0xE532732B", StringComparison.OrdinalIgnoreCase) < 0)
                        .Select(x => x.Split('=')[0])
                        .Where(x => x.EndsWith(".Key.Hash", StringComparison.OrdinalIgnoreCase))
                        .Select(x => x.Substring(0, x.Length - ".Key.Hash".Length))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToArray();

                    foreach (var branch in localSelectorPaths)
                    {
                        var childPrefix = branch + ".Item.";
                        foreach (var line in context.SemanticScalars.Where(x =>
                                     x != null &&
                                     x.StartsWith(childPrefix, StringComparison.OrdinalIgnoreCase) &&
                                     x.IndexOf(".Key.Hash=", StringComparison.OrdinalIgnoreCase) >= 0))
                        {
                            var match = Regex.Match(
                                line,
                                @"^(?<path>.+?\.Key)\.Hash=(?<hash>\d+)$",
                                RegexOptions.IgnoreCase);
                            if (!match.Success ||
                                !uint.TryParse(match.Groups["hash"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var childHash) ||
                                childHash == 0 ||
                                childHash == selector.Hash)
                                continue;

                            AddDerivedSeed(
                                "task-loco-selector-child-key",
                                childHash,
                                context,
                                match.Groups["path"].Value,
                                selector.Hash,
                                $"descendant Key under local selector branch {FormatHash(selector.Hash)}");
                        }
                    }
                }

                // MotionTypes/gait maps are authoritative TASK_LOCO content but are not
                // yet proven resource identifiers. Preserve them as a separate diagnostic
                // class so common gait hashes (idle/walk/etc.) cannot become authority.
                foreach (var line in context.SemanticScalars.Where(x =>
                             x != null &&
                             x.IndexOf("uIePTRA_", StringComparison.OrdinalIgnoreCase) >= 0 &&
                             x.IndexOf(".Key.Hash=", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    var match = Regex.Match(
                        line,
                        @"^(?<path>.+?\.Key)\.Hash=(?<hash>\d+)$",
                        RegexOptions.IgnoreCase);
                    if (!match.Success ||
                        !uint.TryParse(match.Groups["hash"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var hash) ||
                        hash == 0)
                        continue;

                    AddDerivedSeed(
                        "task-loco-motion-type-key",
                        hash,
                        context,
                        match.Groups["path"].Value,
                        0,
                        "Key from authoritative TASK_LOCO motion-type map");
                }
            }

            report.MovementReferenceDerivedSeedCount = report.MovementReferenceDerivedSeeds.Count;
            foreach (var derived in report.MovementReferenceDerivedSeeds.Take(80))
            {
                log?.Invoke(
                    $"[RDR-ANIM] movement-xref-derived kind={derived.Kind} hash={FormatHash(derived.Hash)} " +
                    $"parent={(derived.ParentHash == 0 ? "-" : FormatHash(derived.ParentHash))} " +
                    $"entry=TASK_LOCO[{derived.SourceEntryIndex}] field={derived.SourceFieldPath}");
            }

            // Before scanning nested semantics, test whether any second-order hash is
            // itself an exact top-level MOTION_SETS/CLIP_SETS key. This remains
            // diagnostic only in v0.7.6.
            foreach (var derived in report.MovementReferenceDerivedSeeds)
            {
                if (motionIndex.TryGetValue(derived.Hash, out var derivedMotionTop))
                {
                    report.MovementReferenceDerivedTopLevelMotionHits += derivedMotionTop.Count;
                    foreach (var hit in derivedMotionTop.Take(8))
                        log?.Invoke(
                            $"[RDR-ANIM] movement-xref-derived-top type=MOTION_SETS hash={FormatHash(derived.Hash)} kind={derived.Kind} " +
                            $"entry={hit.KeyText ?? FormatHash(derived.Hash)}@{hit.Index} parent={(derived.ParentHash == 0 ? "-" : FormatHash(derived.ParentHash))}");
                }

                if (clipIndex.TryGetValue(derived.Hash, out var derivedClipTop))
                {
                    report.MovementReferenceDerivedTopLevelClipHits += derivedClipTop.Count;
                    foreach (var hit in derivedClipTop.Take(8))
                        log?.Invoke(
                            $"[RDR-ANIM] movement-xref-derived-top type=CLIP_SETS hash={FormatHash(derived.Hash)} kind={derived.Kind} " +
                            $"entry={hit.KeyText ?? FormatHash(derived.Hash)}@{hit.Index} parent={(derived.ParentHash == 0 ? "-" : FormatHash(derived.ParentHash))}");
                }
            }

            var derivedSeedsByHash = report.MovementReferenceDerivedSeeds
                .GroupBy(x => x.Hash)
                .ToDictionary(x => x.Key, x => x.ToArray());
            var derivedHashSet = new HashSet<uint>(derivedSeedsByHash.Keys);
            var motionProfiles = new List<Rdr2MovementSetProfile>();

            report.MovementReferenceMotionEntriesScanned = motionEntries.Count;

            foreach (var motion in motionEntries)
            {
                var motionSemantic = FlattenDataBagSemanticScalars(motion.Entry, 14, 22000, 1800);
                if (motionSemantic.Count == 0) continue;

                var motionHashes = ExtractHashes(motionSemantic);
                var matchedSeeds = motionHashes.Where(seedHashSet.Contains).Distinct().ToArray();
                var matchedDerived = motionHashes.Where(derivedHashSet.Contains).Distinct().ToArray();
                var motionYcd = FindKnownYcd(motion.KeyText, motionSemantic);
                var matchedClipHashes = motionHashes
                    .Where(x => x != motion.KeyHash && clipIndex.ContainsKey(x))
                    .Distinct()
                    .Take(120)
                    .ToArray();

                if (matchedDerived.Length > 0)
                {
                    report.MovementReferenceDerivedMotionSemanticHits += matchedDerived.Length;
                    foreach (var derivedHash in matchedDerived.Take(24))
                    {
                        foreach (var derived in derivedSeedsByHash[derivedHash].Take(8))
                        {
                            var fields = MatchingHashScalars(motionSemantic, derivedHash, 12);
                            log?.Invoke(
                                $"[RDR-ANIM] movement-xref-derived-semantic-hit type=MOTION_SETS hash={FormatHash(derivedHash)} kind={derived.Kind} " +
                                $"parent={(derived.ParentHash == 0 ? "-" : FormatHash(derived.ParentHash))} " +
                                $"entry={motion.KeyText ?? FormatHash(motion.KeyHash)}@{motion.Index} " +
                                $"clipKeyIntersections={matchedClipHashes.Length:N0} ycd={motionYcd?.Name ?? "-"} " +
                                $"fields={(fields.Count == 0 ? "-" : string.Join(",", fields.Select(x => x.Split('=')[0]).Take(6)))}");
                        }
                    }
                }

                // Build a bounded semantic profile for the real MOTION_SETS entries.
                // This is especially useful when all exact hashes miss: it tells the next
                // checkpoint whether the file is species-specific, gait-specific, or only
                // an indirect numeric/controller table.
                var profileText = string.Join("|", motionSemantic);
                var signals = new List<string>();
                void Signal(string token)
                {
                    if (profileText.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0 &&
                        !signals.Contains(token, StringComparer.OrdinalIgnoreCase))
                        signals.Add(token);
                }
                Signal("deer");
                Signal("buck");
                Signal("doe");
                Signal("mammal");
                Signal("creature");
                Signal("locom");
                Signal("idle");
                Signal("walk");
                Signal("trot");
                Signal("canter");
                Signal("gallop");
                Signal("run");
                Signal("sprint");

                var profileScore =
                    (signals.Any(x => x.Equals("deer", StringComparison.OrdinalIgnoreCase) ||
                                      x.Equals("buck", StringComparison.OrdinalIgnoreCase) ||
                                      x.Equals("doe", StringComparison.OrdinalIgnoreCase)) ? 300 : 0) +
                    (signals.Any(x => x.Equals("mammal", StringComparison.OrdinalIgnoreCase) ||
                                      x.Equals("creature", StringComparison.OrdinalIgnoreCase)) ? 120 : 0) +
                    (signals.Count(x => x.Equals("idle", StringComparison.OrdinalIgnoreCase) ||
                                        x.Equals("walk", StringComparison.OrdinalIgnoreCase) ||
                                        x.Equals("trot", StringComparison.OrdinalIgnoreCase) ||
                                        x.Equals("canter", StringComparison.OrdinalIgnoreCase) ||
                                        x.Equals("gallop", StringComparison.OrdinalIgnoreCase) ||
                                        x.Equals("run", StringComparison.OrdinalIgnoreCase) ||
                                        x.Equals("sprint", StringComparison.OrdinalIgnoreCase)) * 25) +
                    Math.Min(100, matchedClipHashes.Length * 10) +
                    Math.Min(180, matchedDerived.Length * 45) +
                    Math.Min(240, matchedSeeds.Length * 80);

                if (profileScore > 0)
                {
                    motionProfiles.Add(new Rdr2MovementSetProfile
                    {
                        Path = motion.Path,
                        EntryIndex = motion.Index,
                        KeyHash = motion.KeyHash,
                        KeyText = motion.KeyText,
                        Score = profileScore,
                        ClipSetKeyIntersections = matchedClipHashes.Length,
                        FirstOrderSeedHits = matchedSeeds.Length,
                        DerivedSeedHits = matchedDerived.Length,
                        Signals = signals,
                        SignalScalars = motionSemantic
                            .Where(line => signals.Any(sig =>
                                !string.IsNullOrWhiteSpace(line) &&
                                line.IndexOf(sig, StringComparison.OrdinalIgnoreCase) >= 0))
                            .Take(120)
                            .ToList(),
                        SemanticScalars = motionSemantic.Take(700).ToList(),
                    });
                }

                if (matchedSeeds.Length == 0) continue;


                foreach (var seedHash in matchedSeeds)
                {
                    foreach (var seed in seedsByHash[seedHash])
                    {
                        report.MovementReferenceMotionSemanticSeedHits++;
                        RecordSemanticHit(
                            "MOTION_SETS_FILE",
                            motion.Path,
                            motion.Index,
                            motion.KeyHash,
                            motion.KeyText,
                            seed,
                            motionSemantic,
                            motionYcd);

                        if (motionYcd != null)
                        {
                            AddLink(new Rdr2MovementReferenceCrossLink
                            {
                                SeedKind = seed.Kind,
                                SeedHash = seed.Hash,
                                MotionSetPath = motion.Path,
                                MotionSetEntryIndex = motion.Index,
                                MotionSetKeyHash = motion.KeyHash,
                                MotionSetKeyText = motion.KeyText,
                                YcdName = motionYcd.Name,
                                YcdPath = motionYcd.Path,
                                Evidence = "TASK_LOCO exact hash found inside MOTION_SETS semantic entry containing exact target-deer YCD name",
                                MotionSetSemanticScalars = motionSemantic,
                            });
                        }

                        if (matchedClipHashes.Length == 0 && motionYcd == null)
                        {
                            AddLink(new Rdr2MovementReferenceCrossLink
                            {
                                SeedKind = seed.Kind,
                                SeedHash = seed.Hash,
                                MotionSetPath = motion.Path,
                                MotionSetEntryIndex = motion.Index,
                                MotionSetKeyHash = motion.KeyHash,
                                MotionSetKeyText = motion.KeyText,
                                Evidence = "TASK_LOCO exact hash found inside MOTION_SETS semantic entry; no exact CLIP_SETS top-level hash intersection yet",
                                MotionSetSemanticScalars = motionSemantic,
                            });
                        }

                        foreach (var clipHash in matchedClipHashes)
                        {
                            foreach (var clip in clipIndex[clipHash].Take(16))
                            {
                                var clipSemantic = FlattenDataBagSemanticScalars(clip.Entry, 11, 12000, 900);
                                var ycd = FindKnownYcd(clip.KeyText, clipSemantic);
                                AddLink(new Rdr2MovementReferenceCrossLink
                                {
                                    SeedKind = seed.Kind,
                                    SeedHash = seed.Hash,
                                    MotionSetPath = motion.Path,
                                    MotionSetEntryIndex = motion.Index,
                                    MotionSetKeyHash = motion.KeyHash,
                                    MotionSetKeyText = motion.KeyText,
                                    ClipSetPath = clip.Path,
                                    ClipSetEntryIndex = clip.Index,
                                    ClipSetKeyHash = clipHash,
                                    ClipSetKeyText = clip.KeyText,
                                    YcdName = ycd?.Name,
                                    YcdPath = ycd?.Path,
                                    Evidence = "TASK_LOCO exact hash -> nested MOTION_SETS semantic hit -> exact motion semantic hash == CLIP_SETS top-level key",
                                    MotionSetSemanticScalars = motionSemantic,
                                    ClipSetSemanticScalars = clipSemantic,
                                });
                            }
                        }
                    }
                }
            }

            report.MovementReferenceMotionProfiles = motionProfiles
                .OrderByDescending(x => x.Score)
                .ThenBy(x => x.KeyText)
                .Take(60)
                .ToList();
            foreach (var profile in report.MovementReferenceMotionProfiles.Take(30))
            {
                log?.Invoke(
                    $"[RDR-ANIM] movement-xref-motion-profile score={profile.Score} entry={profile.KeyText ?? FormatHash(profile.KeyHash)}@{profile.EntryIndex} " +
                    $"signals={(profile.Signals.Count == 0 ? "-" : string.Join(",", profile.Signals))} " +
                    $"clipKeyIntersections={profile.ClipSetKeyIntersections:N0} firstOrderHits={profile.FirstOrderSeedHits:N0} derivedHits={profile.DerivedSeedHits:N0}");
                if (profile.SignalScalars.Count > 0)
                {
                    log?.Invoke(
                        $"[RDR-ANIM] movement-xref-motion-profile-detail entry={profile.KeyText ?? FormatHash(profile.KeyHash)}@{profile.EntryIndex} " +
                        $"values={string.Join(" | ", profile.SignalScalars.Take(20))}");
                }
            }

            // If the stronger motion-set chain still has no authoritative YCD, inspect
            // only target-deer CLIP_SETS entries (not all 12k) for exact seed hashes.
            // This is diagnostic/authoritative only when the same entry also resolves to
            // a real target-deer YCD and ultimately the selected candidate's exact path.
            if (report.MovementReferenceAuthoritativeYcdMatches.Count == 0)
            {
                var targetClipEntries = clipEntries
                    .Where(x =>
                        (!string.IsNullOrWhiteSpace(x.KeyText) &&
                         (x.KeyText.IndexOf("deer", StringComparison.OrdinalIgnoreCase) >= 0 ||
                          x.KeyText.IndexOf("buck", StringComparison.OrdinalIgnoreCase) >= 0 ||
                          x.KeyText.IndexOf("doe", StringComparison.OrdinalIgnoreCase) >= 0)) ||
                        knownYcds.Any(y => !string.IsNullOrWhiteSpace(x.KeyText) && x.KeyText.IndexOf(y.Name, StringComparison.OrdinalIgnoreCase) >= 0))
                    .ToArray();

                report.MovementReferenceClipEntriesScanned = targetClipEntries.Length;
                foreach (var clip in targetClipEntries)
                {
                    var clipSemantic = FlattenDataBagSemanticScalars(clip.Entry, 11, 14000, 1000);
                    if (clipSemantic.Count == 0) continue;
                    var hashes = ExtractHashes(clipSemantic);
                    var matchedSeeds = hashes.Where(seedHashSet.Contains).Distinct().ToArray();
                    var matchedDerived = hashes.Where(derivedHashSet.Contains).Distinct().ToArray();
                    var ycd = FindKnownYcd(clip.KeyText, clipSemantic);

                    if (matchedDerived.Length > 0)
                    {
                        report.MovementReferenceDerivedClipSemanticHits += matchedDerived.Length;
                        foreach (var derivedHash in matchedDerived.Take(24))
                        {
                            foreach (var derived in derivedSeedsByHash[derivedHash].Take(8))
                            {
                                var fields = MatchingHashScalars(clipSemantic, derivedHash, 12);
                                log?.Invoke(
                                    $"[RDR-ANIM] movement-xref-derived-semantic-hit type=CLIP_SETS hash={FormatHash(derivedHash)} kind={derived.Kind} " +
                                    $"parent={(derived.ParentHash == 0 ? "-" : FormatHash(derived.ParentHash))} " +
                                    $"entry={clip.KeyText ?? FormatHash(clip.KeyHash)}@{clip.Index} ycd={ycd?.Name ?? "-"} " +
                                    $"fields={(fields.Count == 0 ? "-" : string.Join(",", fields.Select(x => x.Split('=')[0]).Take(6)))}");
                            }
                        }
                    }

                    if (matchedSeeds.Length == 0) continue;
                    foreach (var seedHash in matchedSeeds)
                    {
                        foreach (var seed in seedsByHash[seedHash])
                        {
                            report.MovementReferenceClipSemanticSeedHits++;
                            RecordSemanticHit(
                                "CLIP_SETS_FILE",
                                clip.Path,
                                clip.Index,
                                clip.KeyHash,
                                clip.KeyText,
                                seed,
                                clipSemantic,
                                ycd);

                            AddLink(new Rdr2MovementReferenceCrossLink
                            {
                                SeedKind = seed.Kind,
                                SeedHash = seed.Hash,
                                ClipSetPath = clip.Path,
                                ClipSetEntryIndex = clip.Index,
                                ClipSetKeyHash = clip.KeyHash,
                                ClipSetKeyText = clip.KeyText,
                                YcdName = ycd?.Name,
                                YcdPath = ycd?.Path,
                                Evidence = ycd != null
                                    ? "TASK_LOCO exact hash found inside target-deer CLIP_SETS semantic entry containing exact YCD dictionary"
                                    : "TASK_LOCO exact hash found inside target-deer CLIP_SETS semantic entry; YCD name unresolved",
                                ClipSetSemanticScalars = clipSemantic,
                            });
                        }
                    }
                }
            }

            report.MovementReferenceAuthoritativeYcd = report.MovementReferenceAuthoritativeYcdMatches.Count > 0;
            log?.Invoke(
                $"[RDR-ANIM] Movement reference xref result: seeds={report.MovementReferenceSeeds.Count:N0}, " +
                $"motionKeys={motionIndex.Count:N0}, clipKeys={clipIndex.Count:N0}, semanticTargets={report.MovementReferenceSemanticTargetCount:N0}, " +
                $"localSelectorHits={report.MovementReferenceTaskLocoLocalSelectorHits:N0}, " +
                $"derivedSeeds={report.MovementReferenceDerivedSeedCount:N0}, derivedTopMotion={report.MovementReferenceDerivedTopLevelMotionHits:N0}, derivedTopClip={report.MovementReferenceDerivedTopLevelClipHits:N0}, " +
                $"motionScanned={report.MovementReferenceMotionEntriesScanned:N0}, motionSemanticHits={report.MovementReferenceMotionSemanticSeedHits:N0}, derivedMotionHits={report.MovementReferenceDerivedMotionSemanticHits:N0}, " +
                $"clipScanned={report.MovementReferenceClipEntriesScanned:N0}, clipSemanticHits={report.MovementReferenceClipSemanticSeedHits:N0}, derivedClipHits={report.MovementReferenceDerivedClipSemanticHits:N0}, " +
                $"motionProfiles={report.MovementReferenceMotionProfiles.Count:N0}, links={report.MovementReferenceCrossLinks.Count:N0}, " +
                $"authoritativeYcd={(report.MovementReferenceAuthoritativeYcd ? "YES" : "NO")}, " +
                $"ycdMatches={report.MovementReferenceAuthoritativeYcdMatches.Count:N0}, errors={report.MovementReferenceCrossLinkErrors:N0}");

            foreach (var link in report.MovementReferenceCrossLinks.Take(40))
                log?.Invoke(
                    $"[RDR-ANIM] movement-xref-link seed={FormatHash(link.SeedHash)} kind={link.SeedKind} " +
                    $"motion={link.MotionSetKeyText ?? "-"}@{link.MotionSetEntryIndex} " +
                    $"clip={link.ClipSetKeyText ?? "-"}@{link.ClipSetEntryIndex} " +
                    $"ycd={link.YcdName ?? "-"} evidence={link.Evidence}");
        }

        private static IEnumerable<(int Index, object Entry)> EnumerateDataBagIndexedEntries(object bag, int maxEntries)
        {
            if (bag == null || maxEntries <= 0) yield break;
            IEnumerable allValues = null;
            try { allValues = GetPublicMemberValue(bag, "AllValues") as IEnumerable; } catch { }
            if (allValues == null) yield break;

            object first = null;
            foreach (var item in allValues) { first = item; break; }
            if (first == null) yield break;

            IEnumerable values = null;
            try { values = GetPublicMemberValue(first, "Value") as IEnumerable; } catch { }
            if (values == null || values is string) yield break;

            var index = 0;
            foreach (var item in values)
            {
                if (index >= maxEntries) yield break;
                if (item != null) yield return (index, item);
                index++;
            }
        }

        private static bool TryGetDataBagEntryKeyHash(object entry, out uint hash, out string text)
        {
            hash = 0;
            text = null;
            if (entry == null) return false;
            try
            {
                var allValues = GetPublicMemberValue(entry, "AllValues") as IEnumerable;
                if (allValues == null) return false;
                var fallbackValues = new List<object>();
                foreach (var allValue in allValues)
                {
                    if (allValue == null) continue;
                    var field = GetPublicMemberValue(allValue, "Field");
                    var name = GetPublicMemberValue(field, "Name");
                    var fieldName = GetPublicMemberValue(name, "Str") as string;
                    var value = GetPublicMemberValue(allValue, "Value");
                    if (value != null) fallbackValues.Add(value);
                    if (!string.Equals(fieldName, "Key", StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(fieldName, "Name", StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (TryGetHashLikeUInt(value, out hash, out text)) return true;
                }
                foreach (var value in fallbackValues.Take(4))
                    if (TryGetHashLikeUInt(value, out hash, out text)) return true;
            }
            catch { }
            return false;
        }

        private static bool TryGetHashLikeUInt(object value, out uint hash, out string text)
        {
            hash = 0;
            text = null;
            if (value == null) return false;
            try
            {
                if (value is uint u) { hash = u; text = u.ToString(CultureInfo.InvariantCulture); return u != 0; }
                if (value is int i) { hash = unchecked((uint)i); text = i.ToString(CultureInfo.InvariantCulture); return hash != 0; }
                var hashValue = GetPublicMemberValue(value, "Hash");
                if (hashValue is uint hu) hash = hu;
                else if (hashValue is int hi) hash = unchecked((uint)hi);
                else if (hashValue != null && uint.TryParse(Convert.ToString(hashValue, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)) hash = parsed;
                var str = GetPublicMemberValue(value, "Str") as string;
                text = !string.IsNullOrWhiteSpace(str) ? str : SafeDiagnosticText(value);
                return hash != 0;
            }
            catch { }
            return false;
        }

        private static bool TryGetDataBagIndexedEntry(object bag, int index, out object entry)
        {
            entry = null;
            if (bag == null || index < 0) return false;
            try
            {
                var allValues = GetPublicMemberValue(bag, "AllValues") as IEnumerable;
                if (allValues == null) return false;
                object first = null;
                foreach (var item in allValues) { first = item; break; }
                if (first == null) return false;
                var value = GetPublicMemberValue(first, "Value") as IEnumerable;
                if (value == null || value is string) return false;
                var i = 0;
                foreach (var item in value)
                {
                    if (i == index) { entry = item; return item != null; }
                    i++;
                }
            }
            catch { }
            return false;
        }

        private static object GetPublicMemberValue(object obj, string name)
        {
            if (obj == null) return null;
            var type = obj.GetType();
            var p = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public);
            if (p != null && p.CanRead && p.GetIndexParameters().Length == 0)
            {
                try { return p.GetValue(obj); } catch { }
            }
            var f = type.GetField(name, BindingFlags.Instance | BindingFlags.Public);
            if (f != null)
            {
                try { return f.GetValue(obj); } catch { }
            }
            return null;
        }

        private static List<string> FlattenDataBagSemanticScalars(object root, int maxDepth, int maxNodes, int maxValues)
        {
            var results = new List<string>();
            var visited = new HashSet<object>(ReferenceObjectComparer.Instance);
            var nodes = 0;

            void Add(string path, object value)
            {
                if (results.Count >= maxValues || value == null) return;
                var text = SafeDiagnosticText(value);
                if (string.IsNullOrWhiteSpace(text)) return;
                results.Add($"{path}={text}");
            }

            string GetFieldName(object allValue, int index)
            {
                try
                {
                    var field = GetPublicMemberValue(allValue, "Field");
                    var name = GetPublicMemberValue(field, "Name");
                    if (name != null)
                    {
                        var str = GetPublicMemberValue(name, "Str");
                        var text = str as string ?? SafeDiagnosticText(name);
                        if (!string.IsNullOrWhiteSpace(text) &&
                            !string.Equals(text, name.GetType().Name, StringComparison.OrdinalIgnoreCase))
                            return text;
                    }
                }
                catch
                {
                }
                return $"Field{index}";
            }

            bool TryAddHashLike(object value, string path)
            {
                if (value == null) return false;
                var type = value.GetType();
                if (value is string || type.IsPrimitive || value is decimal || value is Enum)
                    return false;

                object str = null;
                object hex = null;
                object dec = null;
                object hash = null;
                try { str = GetPublicMemberValue(value, "Str"); } catch { }
                try { hex = GetPublicMemberValue(value, "Hex"); } catch { }
                try { dec = GetPublicMemberValue(value, "Dec"); } catch { }
                try { hash = GetPublicMemberValue(value, "Hash"); } catch { }

                var found = false;
                if (str is string s && !string.IsNullOrWhiteSpace(s))
                {
                    Add(path, s);
                    found = true;
                }
                if (hash != null)
                {
                    Add(path + ".Hash", hash);
                    found = true;
                }
                if (hex != null)
                {
                    Add(path + ".Hex", hex);
                    found = true;
                }
                if (dec != null)
                {
                    Add(path + ".Dec", dec);
                    found = true;
                }
                return found;
            }

            void Walk(object value, string path, int depth)
            {
                if (value == null || depth > maxDepth || nodes >= maxNodes || results.Count >= maxValues) return;
                nodes++;
                var type = value.GetType();

                if (value is string || type.IsPrimitive || value is decimal || value is Enum)
                {
                    Add(path, value);
                    return;
                }
                if (value is byte[]) return;
                if (!type.IsValueType && !visited.Add(value)) return;

                // CodeX DataBag/DataBag2 values are best understood through AllValues:
                // use the schema field names and recurse into the actual values while skipping
                // Class/Schema/FieldsLookup bookkeeping that exhausted the v0.7.2 diagnostic budget.
                var allValuesObject = GetPublicMemberValue(value, "AllValues");
                if (allValuesObject is IEnumerable allValues && allValuesObject is not string)
                {
                    var i = 0;
                    foreach (var allValue in allValues)
                    {
                        if (i >= 512 || results.Count >= maxValues || nodes >= maxNodes) break;
                        if (allValue == null) { i++; continue; }
                        var fieldName = GetFieldName(allValue, i);
                        var child = GetPublicMemberValue(allValue, "Value");
                        Walk(child, path + "." + fieldName, depth + 1);
                        i++;
                    }
                    return;
                }

                if (TryAddHashLike(value, path)) return;

                if (value is IDictionary dict)
                {
                    var i = 0;
                    foreach (DictionaryEntry pair in dict)
                    {
                        if (i >= 256 || results.Count >= maxValues || nodes >= maxNodes) break;
                        Walk(pair.Key, path + $".key[{i}]", depth + 1);
                        Walk(pair.Value, path + $".value[{i}]", depth + 1);
                        i++;
                    }
                    return;
                }

                if (value is IEnumerable enumerable && value is not string)
                {
                    var i = 0;
                    foreach (var child in enumerable)
                    {
                        if (i >= 512 || results.Count >= maxValues || nodes >= maxNodes) break;
                        Walk(child, path + $"[{i}]", depth + 1);
                        i++;
                    }
                    return;
                }

                var flags = BindingFlags.Instance | BindingFlags.Public;
                foreach (var property in type.GetProperties(flags))
                {
                    if (!property.CanRead || property.GetIndexParameters().Length != 0) continue;
                    if (IsDiagnosticMetadataMember(property.Name)) continue;
                    try { Walk(property.GetValue(value), path + "." + property.Name, depth + 1); } catch { }
                    if (results.Count >= maxValues || nodes >= maxNodes) break;
                }
                foreach (var field in type.GetFields(flags))
                {
                    if (IsDiagnosticMetadataMember(field.Name)) continue;
                    try { Walk(field.GetValue(value), path + "." + field.Name, depth + 1); } catch { }
                    if (results.Count >= maxValues || nodes >= maxNodes) break;
                }
            }

            Walk(root, "entry", 0);
            return results.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static bool IsDiagnosticMetadataMember(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return false;
            return name.Equals("Class", StringComparison.OrdinalIgnoreCase) ||
                   name.Equals("Schema", StringComparison.OrdinalIgnoreCase) ||
                   name.Equals("FieldsLookup", StringComparison.OrdinalIgnoreCase) ||
                   name.Equals("Objects", StringComparison.OrdinalIgnoreCase) ||
                   name.Equals("IndexInfo", StringComparison.OrdinalIgnoreCase) ||
                   name.Equals("Entries", StringComparison.OrdinalIgnoreCase) ||
                   name.Equals("EntriesCount", StringComparison.OrdinalIgnoreCase) ||
                   name.Equals("Offset", StringComparison.OrdinalIgnoreCase) ||
                   name.Equals("DataSize", StringComparison.OrdinalIgnoreCase) ||
                   name.StartsWith("Unk", StringComparison.OrdinalIgnoreCase);
        }

        private static List<string> FlattenDiagnosticScalars(object root, int maxDepth, int maxNodes, int maxValues)
        {
            var results = new List<string>();
            var visited = new HashSet<object>(ReferenceObjectComparer.Instance);
            var nodes = 0;

            void Add(string path, object value)
            {
                if (results.Count >= maxValues) return;
                var text = SafeDiagnosticText(value);
                if (string.IsNullOrWhiteSpace(text)) return;
                results.Add($"{path}={text}");
            }

            void Walk(object value, string path, int depth)
            {
                if (value == null || depth > maxDepth || nodes >= maxNodes || results.Count >= maxValues) return;
                nodes++;
                var type = value.GetType();

                if (value is string || type.IsPrimitive || value is decimal || value is Enum)
                {
                    Add(path, value);
                    return;
                }
                if (value is byte[]) return;
                if (!type.IsValueType && !visited.Add(value)) return;

                if (value is IDictionary dict)
                {
                    var i = 0;
                    foreach (DictionaryEntry pair in dict)
                    {
                        if (i >= 128 || results.Count >= maxValues) break;
                        Walk(pair.Key, path + $".key[{i}]", depth + 1);
                        Walk(pair.Value, path + $".value[{i}]", depth + 1);
                        i++;
                    }
                    return;
                }
                if (value is IEnumerable enumerable && value is not string)
                {
                    var i = 0;
                    foreach (var child in enumerable)
                    {
                        if (i >= 256 || results.Count >= maxValues) break;
                        Walk(child, path + $"[{i}]", depth + 1);
                        i++;
                    }
                    return;
                }

                var flags = BindingFlags.Instance | BindingFlags.Public;
                foreach (var property in type.GetProperties(flags))
                {
                    if (!property.CanRead || property.GetIndexParameters().Length != 0) continue;
                    try { Walk(property.GetValue(value), path + "." + property.Name, depth + 1); } catch { }
                    if (results.Count >= maxValues) break;
                }
                foreach (var field in type.GetFields(flags))
                {
                    try { Walk(field.GetValue(value), path + "." + field.Name, depth + 1); } catch { }
                    if (results.Count >= maxValues) break;
                }
            }

            Walk(root, "entry", 0);
            return results.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static IEnumerable<string> FindHashMembers(
            object root,
            uint targetHash,
            int maxDepth,
            int maxNodes)
        {
            var results = new List<string>();
            var visited = new HashSet<object>(ReferenceObjectComparer.Instance);
            var nodes = 0;

            void Walk(object value, string path, int depth)
            {
                if (value == null || depth > maxDepth || nodes >= maxNodes) return;
                nodes++;

                var type = value.GetType();
                if (!type.IsValueType && value is not string)
                {
                    if (!visited.Add(value)) return;
                }

                if (TryExtractHash(value, out var hash) && hash == targetHash)
                {
                    results.Add($"{path} type={type.FullName ?? type.Name} value={SafeDiagnosticText(value)}");
                    if (results.Count >= 40) return;
                }

                if (value is string text)
                {
                    if (text.IndexOf(targetHash.ToString("X8"), StringComparison.OrdinalIgnoreCase) >= 0)
                        results.Add($"{path} string={text}");
                    return;
                }

                if (depth == maxDepth || results.Count >= 40) return;

                if (value is IDictionary dictionary)
                {
                    var i = 0;
                    foreach (DictionaryEntry item in dictionary)
                    {
                        if (i++ >= 512 || nodes >= maxNodes || results.Count >= 40) break;
                        Walk(item.Key, path + $".key[{i - 1}]", depth + 1);
                        Walk(item.Value, path + $".value[{i - 1}]", depth + 1);
                    }
                    return;
                }

                if (value is IEnumerable enumerable && value is not string)
                {
                    var i = 0;
                    foreach (var item in enumerable)
                    {
                        if (i >= 512 || nodes >= maxNodes || results.Count >= 40) break;
                        Walk(item, path + $"[{i}]", depth + 1);
                        i++;
                    }
                    return;
                }

                var flags = BindingFlags.Instance | BindingFlags.Public;
                foreach (var property in type.GetProperties(flags))
                {
                    if (!property.CanRead || property.GetIndexParameters().Length != 0) continue;
                    if (!ShouldInspectHashMember(property.Name, property.PropertyType)) continue;
                    try
                    {
                        Walk(property.GetValue(value), path + "." + property.Name, depth + 1);
                    }
                    catch
                    {
                    }
                }

                foreach (var field in type.GetFields(flags))
                {
                    if (!ShouldInspectHashMember(field.Name, field.FieldType)) continue;
                    try
                    {
                        Walk(field.GetValue(value), path + "." + field.Name, depth + 1);
                    }
                    catch
                    {
                    }
                }
            }

            Walk(root, "root", 0);
            return results.Distinct(StringComparer.OrdinalIgnoreCase);
        }

        private static bool ShouldInspectHashMember(string name, Type type)
        {
            name = name ?? string.Empty;
            var relevantName =
                name.IndexOf("hash", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("clip", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("move", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("motion", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("anim", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("item", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("value", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("key", StringComparison.OrdinalIgnoreCase) >= 0;

            return relevantName ||
                   type == typeof(uint) ||
                   type == typeof(int) ||
                   type == typeof(ushort) ||
                   type == typeof(string) ||
                   typeof(IEnumerable).IsAssignableFrom(type);
        }

        private static bool TryExtractHash(object value, out uint hash)
        {
            hash = 0;
            if (value == null) return false;

            switch (value)
            {
                case uint u:
                    hash = u;
                    return true;
                case int i when i >= 0:
                    hash = unchecked((uint)i);
                    return true;
                case ushort us:
                    hash = us;
                    return true;
            }

            var type = value.GetType();
            var property = type.GetProperty("Hash", BindingFlags.Instance | BindingFlags.Public);
            if (property != null && property.GetIndexParameters().Length == 0)
            {
                try
                {
                    var raw = property.GetValue(value);
                    if (raw is uint pu) { hash = pu; return true; }
                    if (raw is int pi) { hash = unchecked((uint)pi); return true; }
                }
                catch
                {
                }
            }

            var field = type.GetField("Hash", BindingFlags.Instance | BindingFlags.Public);
            if (field != null)
            {
                try
                {
                    var raw = field.GetValue(value);
                    if (raw is uint fu) { hash = fu; return true; }
                    if (raw is int fi) { hash = unchecked((uint)fi); return true; }
                }
                catch
                {
                }
            }

            return false;
        }

        private static string SafeDiagnosticText(object value)
        {
            if (value == null) return "null";
            try
            {
                var text = value.ToString() ?? value.GetType().Name;
                return text.Length <= 180 ? text : text.Substring(0, 180);
            }
            catch
            {
                return value.GetType().Name;
            }
        }

        private sealed class ReferenceObjectComparer : IEqualityComparer<object>
        {
            public static readonly ReferenceObjectComparer Instance = new();
            public new bool Equals(object x, object y) => ReferenceEquals(x, y);
            public int GetHashCode(object obj) => RuntimeHelpers.GetHashCode(obj);
        }

        private static string BuildClipContentText(Rsc8ClipDictionary clips)
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(clips?.Name)) parts.Add(clips.Name);

            foreach (var clip in clips?.Clips ?? Array.Empty<Rsc8Clip>())
            {
                if (clip == null) continue;
                if (!string.IsNullOrWhiteSpace(clip.Name)) parts.Add(clip.Name);

                if (clip is Rsc8ClipSingle single)
                {
                    parts.Add(single.AnimationHash.ToString());
                }
                else if (clip is Rsc8ClipMulti multi && multi.Parts.Items != null)
                {
                    foreach (var part in multi.Parts.Items)
                    {
                        if (part?.Clips.Items == null) continue;
                        foreach (var sub in part.Clips.Items)
                            if (sub != null) parts.Add(sub.AnimationHash.ToString());
                    }
                }
            }

            return string.Join("|", parts).ToLowerInvariant();
        }

        private static int ScoreLocomotionText(string text, IReadOnlyCollection<string> animalTokens)
        {
            text = (text ?? string.Empty).ToLowerInvariant();
            var score = 0;

            foreach (var token in animalTokens ?? Array.Empty<string>())
            {
                if (!string.IsNullOrWhiteSpace(token) && text.Contains(token, StringComparison.OrdinalIgnoreCase))
                    score += 150;
            }

            if (text.Contains("mammal")) score += 70;
            if (text.Contains("quadruped") || text.Contains("quad")) score += 70;
            if (text.Contains("locom")) score += 220;
            if (text.Contains("walk")) score += 150;
            if (text.Contains("trot")) score += 150;
            if (text.Contains("run")) score += 130;
            if (text.Contains("sprint")) score += 130;
            if (text.Contains("gait")) score += 110;
            if (text.Contains("move")) score += 90;
            if (text.Contains("motion")) score += 80;
            if (text.Contains("idle")) score += 70;
            if (text.Contains("stand")) score += 60;
            if (text.Contains("turn")) score += 40;

            if (text.Contains("biped") || text.Contains("human")) score -= 350;
            if (text.Contains("mech_skin") || text.Contains("skinning")) score -= 400;
            if (text.Contains("pickup") || text.Contains("carry") || text.Contains("carcass")) score -= 320;
            if (text.Contains("predator") || text.Contains("prey")) score -= 220;
            if (text.Contains("cougar") || text.Contains("eat_deer") || text.Contains("eat@")) score -= 220;
            if (text.Contains("attack") || text.Contains("combat")) score -= 100;
            if (text.Contains("death") || text.Contains("dead")) score -= 120;

            return score;
        }

        private static bool HasTargetAnimalEvidence(
            string text,
            IReadOnlyCollection<string> animalTokens)
        {
            text = (text ?? string.Empty).ToLowerInvariant();
            foreach (var token in animalTokens ?? Array.Empty<string>())
            {
                if (!string.IsNullOrWhiteSpace(token) &&
                    text.Contains(token, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static bool HasLocomotionEvidence(string text)
        {
            text = (text ?? string.Empty).ToLowerInvariant();
            return text.Contains("locom") ||
                   text.Contains("walk") ||
                   text.Contains("trot") ||
                   text.Contains("run") ||
                   text.Contains("sprint") ||
                   text.Contains("gait") ||
                   text.Contains("move") ||
                   text.Contains("motion") ||
                   text.Contains("idle") ||
                   text.Contains("stand");
        }

        private static bool HasInteractionOnlyEvidence(string text)
        {
            text = (text ?? string.Empty).ToLowerInvariant();
            return text.Contains("mech_skin") ||
                   text.Contains("skinning") ||
                   text.Contains("pickup") ||
                   text.Contains("carry") ||
                   text.Contains("carcass") ||
                   text.Contains("predator") ||
                   text.Contains("prey") ||
                   text.Contains("eat_deer");
        }

        private static IReadOnlyCollection<string> GetAnimalTokens(string pedName)
        {
            var token = ExtractAnimalToken(pedName);
            var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrWhiteSpace(token)) result.Add(token);

            if (string.Equals(token, "deer", StringComparison.OrdinalIgnoreCase))
            {
                result.Add("buck");
                result.Add("doe");
            }

            return result;
        }

        private static Rpf8FileEntry ResolveYcdEntry(
            Rpf8FileManager manager,
            string clipDictionaryName,
            string pedName,
            out string resolutionKind,
            out uint requestedHash)
        {
            resolutionKind = "none";
            requestedHash = 0;
            var dfm = manager.DataFileMgr;

            if (!string.IsNullOrWhiteSpace(clipDictionaryName))
            {
                // CodeX represents unknown Jenkins strings as collision labels such as:
                // xkRBgQA_0x322DBB3B
                // Hashing that literal string is WRONG. The authoritative hash is the
                // hexadecimal suffix.
                if (TryParseCollisionHash(clipDictionaryName, out requestedHash))
                {
                    // C# does not allow an out/ref parameter to be captured by a lambda.
                    // Copy the resolved value into an ordinary local before LINQ uses it.
                    var resolvedHash = requestedHash;
                    var hash = new JenkHash(resolvedHash);

                    var exactStream = dfm?.TryGetStreamEntry(hash, Rpf8FileExt.ycd);
                    if (exactStream != null)
                    {
                        resolutionKind = "exact-stream-hash";
                        return exactStream;
                    }

                    var exactFileHash = manager.EntryDict.Values
                        .OfType<Rpf8FileEntry>()
                        .FirstOrDefault(x =>
                            x.FileExtId == Rpf8FileExt.ycd &&
                            x.FileHash.Hash == resolvedHash);

                    if (exactFileHash != null)
                    {
                        resolutionKind = "exact-file-hash";
                        return exactFileHash;
                    }
                }
                else
                {
                    var literalHash = new JenkHash(clipDictionaryName.ToLowerInvariant());
                    requestedHash = literalHash.Hash;

                    var direct = dfm?.TryGetStreamEntry(literalHash, Rpf8FileExt.ycd);
                    if (direct != null)
                    {
                        resolutionKind = "exact-stream-hash";
                        return direct;
                    }
                }

                var stem = Path.GetFileNameWithoutExtension(clipDictionaryName);
                var exactName = manager.EntryDict.Values
                    .OfType<Rpf8FileEntry>()
                    .FirstOrDefault(x =>
                        x.Name.EndsWith(".ycd", StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(
                            Path.GetFileNameWithoutExtension(x.Name),
                            stem,
                            StringComparison.OrdinalIgnoreCase));

                if (exactName != null)
                {
                    resolutionKind = "exact-name";
                    return exactName;
                }
            }

            // Diagnostic fallback only. Caller MUST NOT allow RSC7 bake from this
            // result because it is not an authoritative CPedModelInfo reference.
            var animalToken = ExtractAnimalToken(pedName);
            var fallback = manager.EntryDict.Values
                .OfType<Rpf8FileEntry>()
                .Where(x => x.FileExtId == Rpf8FileExt.ycd)
                .Select(x => new
                {
                    Entry = x,
                    Score = ScoreFallbackYcd(x, animalToken),
                })
                .OrderByDescending(x => x.Score)
                .ThenBy(x => x.Entry.Path, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault();

            if (fallback != null)
            {
                resolutionKind = "fallback-ranked";
                return fallback.Entry;
            }

            return null;
        }

        private static int ScoreFallbackYcd(
            Rpf8FileEntry entry,
            string animalToken)
        {
            var text = ((entry.Path ?? string.Empty) + "\\" + (entry.Name ?? string.Empty))
                .ToLowerInvariant();

            var score = 0;
            if (!string.IsNullOrWhiteSpace(animalToken) &&
                text.Contains(animalToken, StringComparison.OrdinalIgnoreCase))
                score += 200;

            if (text.Contains("mammal")) score += 80;
            if (text.Contains("locom")) score += 120;
            if (text.Contains("move")) score += 60;
            if (text.Contains("idle")) score += 50;
            if (text.Contains("walk")) score += 50;
            if (text.Contains("run")) score += 40;

            if (text.Contains("mech_skin")) score -= 250;
            if (text.Contains("pickup")) score -= 180;
            if (text.Contains("carry")) score -= 160;
            if (text.Contains("biped")) score -= 150;
            if (text.Contains("carcass")) score -= 150;

            return score;
        }

        private static bool TryParseCollisionHash(
            string value,
            out uint hash)
        {
            hash = 0;
            if (string.IsNullOrWhiteSpace(value)) return false;

            var marker = value.LastIndexOf(
                "_0x",
                StringComparison.OrdinalIgnoreCase);

            if (marker < 0 || marker + 3 >= value.Length)
                return false;

            var hex = value.Substring(marker + 3);
            if (hex.Length > 8) hex = hex.Substring(0, 8);

            return uint.TryParse(
                hex,
                NumberStyles.HexNumber,
                CultureInfo.InvariantCulture,
                out hash);
        }

        private static string FormatHash(uint hash) =>
            hash == 0 ? "(none)" : $"0x{hash:X8}";

        private static string ExtractAnimalToken(string pedName)
        {
            if (string.IsNullOrWhiteSpace(pedName)) return null;

            var value = pedName.ToLowerInvariant();
            if (value.StartsWith("a_c_", StringComparison.OrdinalIgnoreCase))
                value = value.Substring(4);

            var parts = value.Split(
                new[] { '_', '-', '.', ' ' },
                StringSplitOptions.RemoveEmptyEntries);

            return parts.FirstOrDefault(x =>
                x.Length >= 3 &&
                !int.TryParse(x, out _));
        }

        private static bool IsAnimalAnimationName(
            string animationName,
            IReadOnlyCollection<string> animalTokens)
        {
            var n = (animationName ?? string.Empty).ToLowerInvariant();

            if (n.Contains("biped") || n.Contains("human"))
                return false;

            foreach (var token in animalTokens ?? Array.Empty<string>())
            {
                if (!string.IsNullOrWhiteSpace(token) &&
                    n.Contains(token, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return n.Contains("mammal") ||
                   n.Contains("quadruped") ||
                   n.Contains("q5") ||
                   n.Contains("q3");
        }

        private static string NormalizeFolder(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return path;
            return Path.GetFullPath(path.Trim().Trim('"'))
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }
    }

    public sealed class Rdr2AnimationDiscoveryReport
    {
        public string PedName { get; set; }
        public string ClipDictionaryName { get; set; }
        public string YcdPath { get; set; }
        public string YcdName { get; set; }
        public string YcdResolutionKind { get; set; }
        public uint RequestedClipDictionaryHash { get; set; }
        public uint ResolvedYcdFileHash { get; set; }
        public bool ExactYcdReference { get; set; }
        public string OutputPath { get; set; }
        public int SourceSkeletonBones { get; set; }
        public int Clips { get; set; }
        public int AnimMapEntries { get; set; }
        public int EmbeddedAnimDicts { get; set; }
        public int ImportedAnimDicts { get; set; }
        public int AnimationDictionaries { get; set; }
        public int MissingImports { get; set; }
        public int Animations { get; set; }
        public List<Rdr2ClipInfo> ClipEntries { get; set; } = new();
        public List<Rdr2AnimationDictionaryInfo> DictionarySources { get; set; } = new();
        public List<Rdr2AnimationEntry> AnimationEntries { get; set; } = new();
        public List<Rdr2AnimationCandidate> RankedCandidates { get; set; } = new();
        public Rdr2AnimationCandidate SelectedCandidate { get; set; }
        public int EvaluationSamples { get; set; }
        public int EvaluationFiniteSamples { get; set; }
        public bool EvaluationProbeSuccess { get; set; }
        public string EvaluationProbeError { get; set; }
        public bool DecoderReady { get; set; }
        public bool LocomotionCandidateReady { get; set; }
        public bool ReadyForRsc7Bake { get; set; }
        public string Rsc7BakeManifestPath { get; set; }
        public bool Rsc7BakeManifestWritten { get; set; }
        public int Rsc7BakeManifestMappings { get; set; }
        public int Rsc7BakeManifestAnimationReferences { get; set; }
        public int Rsc7BakeManifestResolvedAnimationReferences { get; set; }
        public int Rsc7BakeManifestUniqueAnimations { get; set; }
        public string Rsc7BakeManifestError { get; set; }
        public string Rsc7TrackMapPath { get; set; }
        public bool Rsc7TrackMapWritten { get; set; }
        public bool Rsc7TrackMapAuthoritative { get; set; }
        public int Rsc7TrackMapUniqueAnimations { get; set; }
        public int Rsc7TrackMapResolvedAnimations { get; set; }
        public int Rsc7TrackMapTracks { get; set; }
        public int Rsc7TrackMapZeroBoneTracks { get; set; }
        public int Rsc7TrackMapDirectTagTracks { get; set; }
        public int Rsc7TrackMapUnresolvedTracks { get; set; }
        public int Rsc7TrackMapDirectTagBoneIds { get; set; }
        public int Rsc7TrackMapUnresolvedBoneIds { get; set; }
        public int Rsc7TrackMapIndexCandidateBoneIds { get; set; }
        public int Rsc7TrackMapErrors { get; set; }
        public string Rsc7TrackMapError { get; set; }
        public string Rsc8BoneIdSemanticProbePath { get; set; }
        public bool Rsc8BoneIdSemanticProbeWritten { get; set; }
        public int Rsc8BoneIdSemanticUnresolvedIds { get; set; }
        public int Rsc8BoneIdSemanticRanges { get; set; }
        public int Rsc8BoneIdSemanticSignatures { get; set; }
        public int Rsc8BoneIdSemanticRuntimeHits { get; set; }
        public int Rsc8BoneIdSemanticByteSwapTagMatches { get; set; }
        public int Rsc8BoneIdSemanticClearHighBitTagMatches { get; set; }
        public int Rsc8BoneIdSemanticByteSwapClearHighBitTagMatches { get; set; }
        public int Rsc8BoneIdSemanticErrors { get; set; }
        public string Rsc8BoneIdSemanticError { get; set; }
        public string Rsc8SeedBoneMapProbePath { get; set; }
        public bool Rsc8SeedBoneMapProbeWritten { get; set; }
        public int Rsc8SeedBoneMapEntries { get; set; }
        public int Rsc8SeedBoneMapKeyEqualsTag { get; set; }
        public int Rsc8SeedBoneMapCanonicalIds { get; set; }
        public int Rsc8SeedBoneMapPriorUnresolvedIds { get; set; }
        public int Rsc8SeedBoneMapPriorUnresolvedHits { get; set; }
        public int Rsc8SeedBoneMapLinkedPriorUnresolvedHits { get; set; }
        public int Rsc8SeedBoneMapRemainingUnresolvedIds { get; set; }
        public int Rsc8SeedBoneMapAmbiguousLinks { get; set; }
        public int Rsc8SeedBoneMapUnlinkedHits { get; set; }
        public bool Rsc8SeedBoneMapProofComplete { get; set; }
        public int Rsc8SeedBoneMapErrors { get; set; }
        public string Rsc8SeedBoneMapError { get; set; }
        public string Rsc8MappingNamespaceProbePath { get; set; }
        public bool Rsc8MappingNamespaceProbeWritten { get; set; }
        public int Rsc8MappingNamespaceRotationIds { get; set; }
        public int Rsc8MappingNamespaceSeedMapEntries { get; set; }
        public int Rsc8MappingNamespaceRotationSeedIntersection { get; set; }
        public int Rsc8MappingNamespaceRotationOnlyIds { get; set; }
        public int Rsc8MappingNamespaceSeedOnlyIds { get; set; }
        public int Rsc8MappingNamespaceUnresolvedValueHits { get; set; }
        public int Rsc8MappingNamespaceRemainingIds { get; set; }
        public int Rsc8MappingNamespaceNodesVisited { get; set; }
        public int Rsc8MappingNamespaceReflectionErrors { get; set; }
        public int Rsc8MappingNamespaceErrors { get; set; }
        public string Rsc8MappingNamespaceError { get; set; }
        public string Rsc8MappingStructureProbePath { get; set; }
        public bool Rsc8MappingStructureProbeWritten { get; set; }
        public int Rsc8MappingStructureRotationRows { get; set; }
        public int Rsc8MappingStructureSeedBones { get; set; }
        public int Rsc8MappingStructureAnchorTotal { get; set; }
        public int Rsc8MappingStructureIntegralVectors { get; set; }
        public int Rsc8MappingStructurePermutationCandidates { get; set; }
        public int Rsc8MappingStructureBestAnchorMatches { get; set; }
        public int Rsc8MappingStructureNodesVisited { get; set; }
        public int Rsc8MappingStructureReflectionErrors { get; set; }
        public int Rsc8MappingStructureErrors { get; set; }
        public string Rsc8MappingStructureError { get; set; }
        public string Rsc8AnimationRigCensusPath { get; set; }
        public bool Rsc8AnimationRigCensusWritten { get; set; }
        public int Rsc8AnimationRigYftEntriesTotal { get; set; }
        public int Rsc8AnimationRigYftRawScanned { get; set; }
        public long Rsc8AnimationRigBytesScanned { get; set; }
        public int Rsc8AnimationRigRawHitFiles { get; set; }
        public int Rsc8AnimationRigSkeletonsLoaded { get; set; }
        public int Rsc8AnimationRigPerfectCandidates { get; set; }
        public int Rsc8AnimationRigBestRotationMatches { get; set; }
        public int Rsc8AnimationRigBestAlternateMatches { get; set; }
        public int Rsc8AnimationRigBestSkeletonBones { get; set; }
        public string Rsc8AnimationRigBestPath { get; set; }
        public bool Rsc8AnimationRigScanTruncated { get; set; }
        public int Rsc8AnimationRigErrors { get; set; }
        public string Rsc8AnimationRigError { get; set; }
        public string Rsc8AnimationBoneNameCensusPath { get; set; }
        public bool Rsc8AnimationBoneNameCensusWritten { get; set; }
        public int Rsc8AnimationBoneNameYftEntriesTotal { get; set; }
        public int Rsc8AnimationBoneNameSkeletonsLoaded { get; set; }
        public int Rsc8AnimationBoneNameAnchorTotal { get; set; }
        public int Rsc8AnimationBoneNameAnchorObserved { get; set; }
        public int Rsc8AnimationBoneNameAnchorExactMatches { get; set; }
        public int Rsc8AnimationBoneNameAlternateTotal { get; set; }
        public int Rsc8AnimationBoneNameAlternateObserved { get; set; }
        public int Rsc8AnimationBoneNameExactAlternateLinks { get; set; }
        public int Rsc8AnimationBoneNameUniqueAlternateLinks { get; set; }
        public int Rsc8AnimationBoneNameAmbiguousAlternateIds { get; set; }
        public int Rsc8AnimationBoneNameCollisionTargets { get; set; }
        public int Rsc8AnimationBoneNameRemainingAlternateIds { get; set; }
        public int Rsc8AnimationBoneNameErrors { get; set; }
        public string Rsc8AnimationBoneNameError { get; set; }
        public string Rdr2RuntimeBoneIndexProbeInputPath { get; set; }
        public string Rdr2RuntimeBoneIndexProbeScriptPath { get; set; }
        public string Rdr2RuntimeBoneIndexProbeReadmePath { get; set; }
        public bool Rdr2RuntimeBoneIndexProbePackageWritten { get; set; }
        public int Rdr2RuntimeBoneIndexProbeRotationIds { get; set; }
        public int Rdr2RuntimeBoneIndexProbeAnchorIds { get; set; }
        public int Rdr2RuntimeBoneIndexProbeAlternateIds { get; set; }
        public string Rdr2RuntimeBoneIndexProbeError { get; set; }
        public string Rsc8AnimationPositionSignatureProbePath { get; set; }
        public bool Rsc8AnimationPositionSignatureProbeWritten { get; set; }
        public int Rsc8AnimationPositionRows { get; set; }
        public int Rsc8AnimationPositionAnchorRows { get; set; }
        public int Rsc8AnimationPositionAnchorMatches { get; set; }
        public float Rsc8AnimationPositionAnchorMaxDistance { get; set; }
        public int Rsc8AnimationPositionAlternateRows { get; set; }
        public int Rsc8AnimationPositionStaticAlternateRows { get; set; }
        public int Rsc8AnimationPositionCandidateLinks { get; set; }
        public int Rsc8AnimationPositionUniqueAlternateLinks { get; set; }
        public int Rsc8AnimationPositionCollisionTargets { get; set; }
        public int Rsc8AnimationPositionRemainingAlternateIds { get; set; }
        public int Rsc8AnimationPositionRemainingSeedBones { get; set; }
        public bool Rsc8AnimationPositionCalibrated { get; set; }
        public int Rsc8AnimationPositionErrors { get; set; }
        public string Rsc8AnimationPositionError { get; set; }
        public string Rsc8AnimationGlobalPositionProbePath { get; set; }
        public bool Rsc8AnimationGlobalPositionProbeWritten { get; set; }
        public int Rsc8AnimationGlobalPositionAnchorRows { get; set; }
        public int Rsc8AnimationGlobalPositionAnchorMatches { get; set; }
        public float Rsc8AnimationGlobalPositionAnchorMaxDistance { get; set; }
        public bool Rsc8AnimationGlobalPositionCalibrated { get; set; }
        public int Rsc8AnimationGlobalPositionAlternateRows { get; set; }
        public int Rsc8AnimationGlobalPositionSeedBones { get; set; }
        public int Rsc8AnimationGlobalPositionAssignedRows { get; set; }
        public int Rsc8AnimationGlobalPositionAssignedNearest { get; set; }
        public int Rsc8AnimationGlobalPositionAmbiguousRows { get; set; }
        public int Rsc8AnimationGlobalPositionWithin0025 { get; set; }
        public int Rsc8AnimationGlobalPositionWithin0050 { get; set; }
        public int Rsc8AnimationGlobalPositionWithin0100 { get; set; }
        public int Rsc8AnimationGlobalPositionMissingAlternateIds { get; set; }
        public int Rsc8AnimationGlobalPositionUnmatchedSeedBones { get; set; }
        public float Rsc8AnimationGlobalPositionMeanDistance { get; set; }
        public float Rsc8AnimationGlobalPositionMedianDistance { get; set; }
        public float Rsc8AnimationGlobalPositionMaxDistance { get; set; }
        public int Rsc8AnimationGlobalPositionErrors { get; set; }
        public string Rsc8AnimationGlobalPositionError { get; set; }
        public string Rsc8AnimationTemporalRotationFingerprintPath { get; set; }
        public bool Rsc8AnimationTemporalRotationFingerprintWritten { get; set; }
        public int Rsc8AnimationTemporalRotationFingerprintBins { get; set; }
        public int Rsc8AnimationTemporalRotationFingerprintAnimations { get; set; }
        public int Rsc8AnimationTemporalRotationFingerprintRotationTracks { get; set; }
        public int Rsc8AnimationTemporalRotationFingerprintUniqueRotationIds { get; set; }
        public int Rsc8AnimationTemporalRotationFingerprintDirectAnchorIds { get; set; }
        public int Rsc8AnimationTemporalRotationFingerprintAlternateIds { get; set; }
        public int Rsc8AnimationTemporalRotationFingerprintValidQuaternionSamples { get; set; }
        public int Rsc8AnimationTemporalRotationFingerprintInvalidQuaternionSamples { get; set; }
        public int Rsc8AnimationTemporalRotationFingerprintUnitLikeQuaternionSamples { get; set; }
        public int Rsc8AnimationTemporalRotationFingerprintTracksWithMotion { get; set; }
        public int Rsc8AnimationTemporalRotationFingerprintSignFlipsCorrected { get; set; }
        public int Rsc8AnimationTemporalRotationFingerprintErrors { get; set; }
        public string Rsc8AnimationTemporalRotationFingerprintError { get; set; }

        public string Rsc8StaticRotationBindProbePath { get; set; }
        public bool Rsc8StaticRotationBindProbeWritten { get; set; }
        public int Rsc8StaticRotationBindStaticAnchorRows { get; set; }
        public int Rsc8StaticRotationBindAnchorTop1 { get; set; }
        public int Rsc8StaticRotationBindAnchorTop3 { get; set; }
        public float Rsc8StaticRotationBindAnchorMedianAngleDeg { get; set; }
        public float Rsc8StaticRotationBindAnchorMaxAngleDeg { get; set; }
        public string Rsc8StaticRotationBindConvention { get; set; }
        public int Rsc8StaticRotationBindAlternateRows { get; set; }
        public int Rsc8StaticRotationBindAssignedRows { get; set; }
        public int Rsc8StaticRotationBindAssignedNearest { get; set; }
        public int Rsc8StaticRotationBindAmbiguousRows { get; set; }
        public int Rsc8StaticRotationBindMissingAlternateIds { get; set; }
        public int Rsc8StaticRotationBindErrors { get; set; }
        public string Rsc8StaticRotationBindError { get; set; }

        public string Rsc8CombinedStaticTransformProbePath { get; set; }
        public bool Rsc8CombinedStaticTransformProbeWritten { get; set; }
        public int Rsc8CombinedStaticTransformCalibrationRows { get; set; }
        public int Rsc8CombinedStaticTransformAnchorTop1 { get; set; }
        public int Rsc8CombinedStaticTransformAnchorTop3 { get; set; }
        public float Rsc8CombinedStaticTransformPositionWeight { get; set; }
        public int Rsc8CombinedStaticTransformAlternateRows { get; set; }
        public int Rsc8CombinedStaticTransformAssignedRows { get; set; }
        public int Rsc8CombinedStaticTransformAssignedBest { get; set; }
        public int Rsc8CombinedStaticTransformAmbiguousRows { get; set; }
        public int Rsc8CombinedStaticTransformWithinCalibratedBoth { get; set; }
        public int Rsc8CombinedStaticTransformHighConfidenceRows { get; set; }
        public int Rsc8CombinedStaticTransformMissingPositionRows { get; set; }
        public int Rsc8CombinedStaticTransformErrors { get; set; }
        public string Rsc8CombinedStaticTransformError { get; set; }
        public bool LocomotionDiscoveryUsed { get; set; }
        public int LocomotionYcdsScanned { get; set; }
        public int LocomotionYcdsLoaded { get; set; }
        public int LocomotionScanErrors { get; set; }
        public List<Rdr2LocomotionYcdCandidate> LocomotionYcdCandidates { get; set; } = new();
        public string MovementClipSetName { get; set; }
        public bool MovementClipSetHashParsed { get; set; }
        public uint MovementClipSetHash { get; set; }
        public bool MovementClipSetAuthoritativeYcd { get; set; }
        public int MovementClipSetProbeErrors { get; set; }
        public List<Rdr2MovementClipSetMatch> MovementClipSetDirectMatches { get; set; } = new();
        public List<Rdr2MovementClipSetMatch> MovementClipSetYcdMatches { get; set; } = new();
        public List<string> MovementClipSetDataFileMatches { get; set; } = new();
        public string MotionTaskDataSetName { get; set; }
        public uint MotionTaskDataSetHash { get; set; }
        public List<string> MovementMetadataDataFileTypes { get; set; } = new();
        public List<string> MovementMetadataEntries { get; set; } = new();
        public List<string> MovementMetadataParserTypes { get; set; } = new();
        public List<string> MovementMetadataManagerMethods { get; set; } = new();
        public int MovementMetadataXmlFilesProbed { get; set; }
        public int MovementMetadataXmlFilesLoaded { get; set; }
        public int MovementMetadataXmlErrors { get; set; }
        public bool MovementClipSetExactMetadataHit { get; set; }
        public bool MotionTaskDataSetExactMetadataHit { get; set; }
        public List<Rdr2MovementMetadataXmlFile> MovementMetadataXmlFiles { get; set; } = new();
        public List<Rdr2MovementMetadataXmlHit> MovementMetadataXmlHits { get; set; } = new();
        public bool MotionTaskDatasetResolved { get; set; }
        public string MotionTaskDatasetResolveError { get; set; }
        public Rdr2MotionTaskDatasetInfo MotionTaskDataset { get; set; }
        public bool PedTaskDatasetResolved { get; set; }
        public string PedTaskDatasetResolveError { get; set; }
        public Rdr2PedTaskDatasetInfo PedTaskDataset { get; set; }
        public int MovementMetadataObjectSourcesProbed { get; set; }
        public int MovementMetadataObjectRootsLoaded { get; set; }
        public int MovementMetadataObjectErrors { get; set; }
        public bool MovementClipSetExactObjectHit { get; set; }
        public bool MotionTaskChainObjectHit { get; set; }
        public List<Rdr2MovementMetadataObjectHit> MovementMetadataObjectHits { get; set; } = new();
        public int MovementMetadataEntryContextsProbed { get; set; }
        public int MovementMetadataHighSignalContexts { get; set; }
        public int MovementMetadataSemanticHighSignalContexts { get; set; }
        public bool MovementClipSetExactSemanticEntryHit { get; set; }
        public int MovementMetadataEntryContextErrors { get; set; }
        public List<Rdr2MovementMetadataEntryContext> MovementMetadataEntryContexts { get; set; } = new();
        public int MovementReferenceSeedCount { get; set; }
        public int MovementReferenceMotionSetIndexKeys { get; set; }
        public int MovementReferenceClipSetIndexKeys { get; set; }
        public int MovementReferenceCrossLinkErrors { get; set; }
        public int MovementReferenceSemanticTargetCount { get; set; }
        public int MovementReferenceTaskLocoLocalSelectorHits { get; set; }
        public int MovementReferenceDerivedSeedCount { get; set; }
        public int MovementReferenceDerivedTopLevelMotionHits { get; set; }
        public int MovementReferenceDerivedTopLevelClipHits { get; set; }
        public int MovementReferenceDerivedMotionSemanticHits { get; set; }
        public int MovementReferenceDerivedClipSemanticHits { get; set; }
        public int MovementReferenceMotionEntriesScanned { get; set; }
        public int MovementReferenceMotionSemanticSeedHits { get; set; }
        public int MovementReferenceClipEntriesScanned { get; set; }
        public int MovementReferenceClipSemanticSeedHits { get; set; }
        public bool MovementReferenceAuthoritativeYcd { get; set; }
        public List<Rdr2MovementReferenceSeed> MovementReferenceSeeds { get; set; } = new();
        public List<Rdr2MovementReferenceSeed> MovementReferenceDerivedSeeds { get; set; } = new();
        public List<Rdr2MovementSetProfile> MovementReferenceMotionProfiles { get; set; } = new();
        public int MovementNetworkProbeTokenCount { get; set; }
        public int MovementNetworkFilesProbed { get; set; }
        public int MovementNetworkEntriesScanned { get; set; }
        public int MovementNetworkDirectHits { get; set; }
        public int MovementNetworkExactHits { get; set; }
        public int MovementNetworkErrors { get; set; }
        public List<Rdr2MovementNetworkToken> MovementNetworkTokens { get; set; } = new();
        public List<string> MovementNetworkDataFileTypes { get; set; } = new();
        public List<string> MovementNetworkCandidateFiles { get; set; } = new();
        public List<Rdr2MovementNetworkReferenceHit> MovementNetworkHits { get; set; } = new();
        public int GlobalRawCandidateFiles { get; set; }
        public int GlobalRawFilesScanned { get; set; }
        public long GlobalRawBytesScanned { get; set; }
        public int GlobalRawFilesSkippedLarge { get; set; }
        public int GlobalRawDirectHits { get; set; }
        public int GlobalRawDownstreamHits { get; set; }
        public int GlobalRawSemanticFilesDecoded { get; set; }
        public int GlobalRawSemanticHits { get; set; }
        public int GlobalRawErrors { get; set; }
        public bool GlobalRawScanTruncated { get; set; }
        public List<Rdr2MovementNetworkToken> GlobalRawReferenceTokens { get; set; } = new();
        public List<Rdr2RawMetadataReferenceHit> GlobalRawReferenceHits { get; set; } = new();
        public int AuthoritativeClipSetAnchorCount { get; set; }
        public int AuthoritativeClipSetEntryBudget { get; set; }
        public int AuthoritativeClipSetExactEntries { get; set; }
        public int MovementClipSetExactEntryIndex { get; set; } = -1;
        public string MovementClipSetExactEntryKeyText { get; set; }
        public int MovementClipSetExpandedSemanticScalarCount { get; set; }
        public int LogicalYcdDictionaryEntryBudget { get; set; }
        public int LogicalYcdDictionaryFamilyEntryBudget { get; set; }
        public int LogicalYcdDictionaryFamilyEntriesTotal { get; set; }
        public int LogicalYcdDictionaryFamilyFilesLoaded { get; set; }
        public int LogicalYcdDictionaryFamilyExactMatches { get; set; }
        public bool LogicalYcdDictionaryFamilyScanTruncated { get; set; }
        public int LogicalYcdDictionaryFamilyErrors { get; set; }
        public bool LogicalYcdDictionaryResolvedByFamilyScan { get; set; }
        public int LogicalYcdDictionaryEntriesTotal { get; set; }
        public int LogicalYcdDictionaryFilesScanned { get; set; }
        public long LogicalYcdDictionaryBytesScanned { get; set; }
        public int LogicalYcdDictionaryRawHashHits { get; set; }
        public int LogicalYcdDictionaryFilesLoaded { get; set; }
        public int LogicalYcdDictionaryExactMatches { get; set; }
        public bool LogicalYcdDictionaryAmbiguous { get; set; }
        public bool LogicalYcdDictionaryScanTruncated { get; set; }
        public int LogicalYcdDictionaryErrors { get; set; }
        public List<Rdr2LogicalYcdDictionaryMatch> LogicalYcdDictionaryMatches { get; set; } = new();
        public int AuthoritativeMovementYcdGraphsLoaded { get; set; }
        public int AuthoritativeMovementYcdAnimationsAdded { get; set; }
        public int AuthoritativeMovementYcdHydrationErrors { get; set; }
        public int AuthoritativeClipSetDictionaryReferences { get; set; }
        public int AuthoritativeClipSetExactYcdLinks { get; set; }
        public int AuthoritativeClipSetErrors { get; set; }
        public List<Rdr2AuthoritativeClipSetLink> AuthoritativeClipSetLinks { get; set; } = new();
        public int AuthoritativeGaitClipSetReferences { get; set; }
        public int AuthoritativeGaitClipSetUniqueHashes { get; set; }
        public int AuthoritativeGaitClipSetExactEntries { get; set; }
        public int AuthoritativeGaitClipSetDictionaryReferences { get; set; }
        public int AuthoritativeGaitClipSetExactYcdLinks { get; set; }
        public int AuthoritativeGaitYcdsLoaded { get; set; }
        public int AuthoritativeGaitAnimationsAdded { get; set; }
        public int AuthoritativeGaitClipSetErrors { get; set; }
        public List<Rdr2AuthoritativeGaitClipSetLink> AuthoritativeGaitClipSetLinks { get; set; } = new();
        public int AuthoritativeGaitFallbackExactEntries { get; set; }
        public int AuthoritativeGaitFallbackDictionaryReferences { get; set; }
        public int AuthoritativeGaitFallbackExactYcdLinks { get; set; }
        public int AuthoritativeGaitFallbackYcdsLoaded { get; set; }
        public int AuthoritativeGaitFallbackAnimationsAdded { get; set; }
        public int AuthoritativeGaitFallbackErrors { get; set; }
        public List<Rdr2AuthoritativeGaitFallbackLink> AuthoritativeGaitFallbackLinks { get; set; } = new();
        public int AuthoritativeGaitDictionaryResourceTargets { get; set; }
        public int AuthoritativeGaitDictionaryYcdEntriesTotal { get; set; }
        public int AuthoritativeGaitDictionaryYcdFilesScanned { get; set; }
        public int AuthoritativeGaitDictionaryYcdMatches { get; set; }
        public bool AuthoritativeGaitDictionaryYcdScanTruncated { get; set; }
        public int AuthoritativeGaitDictionaryYadEntriesTotal { get; set; }
        public int AuthoritativeGaitDictionaryYadFilesScanned { get; set; }
        public int AuthoritativeGaitDictionaryYadMatches { get; set; }
        public bool AuthoritativeGaitDictionaryYadScanTruncated { get; set; }
        public int AuthoritativeGaitDictionaryUniqueTargets { get; set; }
        public int AuthoritativeGaitDictionaryResourcesLoaded { get; set; }
        public int AuthoritativeGaitDictionaryAnimationsAdded { get; set; }
        public int AuthoritativeGaitDictionaryResourceErrors { get; set; }
        public List<Rdr2AuthoritativeGaitDictionaryResourceMatch> AuthoritativeGaitDictionaryResourceMatches { get; set; } = new();
        public int AuthoritativeGaitClipEntryTargets { get; set; }
        public int AuthoritativeGaitClipEntryYcdEntriesTotal { get; set; }
        public int AuthoritativeGaitClipEntryYcdFilesScanned { get; set; }
        public int AuthoritativeGaitClipEntriesScanned { get; set; }
        public int AuthoritativeGaitClipEntryDictionaryMatches { get; set; }
        public int AuthoritativeGaitClipEntryMotionMatches { get; set; }
        public int AuthoritativeGaitClipEntryYcdsLoaded { get; set; }
        public int AuthoritativeGaitClipEntryAnimationsAdded { get; set; }
        public bool AuthoritativeGaitClipEntryScanTruncated { get; set; }
        public int AuthoritativeGaitClipEntryErrors { get; set; }
        public List<Rdr2AuthoritativeGaitClipEntryMatch> AuthoritativeGaitClipEntryMatches { get; set; } = new();
        public int AuthoritativeGaitGlobalClipEntryTargets { get; set; }
        public int AuthoritativeGaitGlobalClipEntryYcdBudget { get; set; }
        public long AuthoritativeGaitGlobalClipEntryByteBudget { get; set; }
        public int AuthoritativeGaitGlobalClipEntryYcdEntriesTotal { get; set; }
        public int AuthoritativeGaitGlobalClipEntryYcdFilesScanned { get; set; }
        public long AuthoritativeGaitGlobalClipEntryBytesScanned { get; set; }
        public int AuthoritativeGaitGlobalClipEntryRawHitFiles { get; set; }
        public int AuthoritativeGaitGlobalClipEntryRawTargetHits { get; set; }
        public int AuthoritativeGaitGlobalClipEntryRawHitYcdsLoaded { get; set; }
        public int AuthoritativeGaitGlobalClipEntriesScanned { get; set; }
        public int AuthoritativeGaitGlobalClipEntryDictionaryMatches { get; set; }
        public int AuthoritativeGaitGlobalClipEntryMotionMatches { get; set; }
        public int AuthoritativeGaitGlobalClipEntryYcdsLoaded { get; set; }
        public int AuthoritativeGaitGlobalClipEntryAnimationsAdded { get; set; }
        public bool AuthoritativeGaitGlobalClipEntryScanTruncated { get; set; }
        public int AuthoritativeGaitGlobalClipEntryErrors { get; set; }
        public List<Rdr2AuthoritativeGaitClipEntryMatch> AuthoritativeGaitGlobalClipEntryMatches { get; set; } = new();
        public List<Rdr2AuthoritativeGaitRawYcdHit> AuthoritativeGaitGlobalClipEntryRawYcdHits { get; set; } = new();
        public int AuthoritativeGaitMegaContainerCandidates { get; set; }
        public int AuthoritativeGaitMegaCompleteContainers { get; set; }
        public bool AuthoritativeGaitMegaAuthoritative { get; set; }
        public uint AuthoritativeGaitMegaFileHash { get; set; }
        public string AuthoritativeGaitMegaDictionaryName { get; set; }
        public List<string> AuthoritativeGaitMegaPaths { get; set; } = new();
        public int AuthoritativeGaitMegaCanonicalAnimationReferences { get; set; }
        public int AuthoritativeGaitMegaCanonicalAnimationResolved { get; set; }
        public int AuthoritativeGaitMegaUniqueCanonicalAnimations { get; set; }
        public int AuthoritativeGaitMegaDecodeAnimations { get; set; }
        public int AuthoritativeGaitMegaDecodePassed { get; set; }
        public int AuthoritativeGaitMegaDecodeSamples { get; set; }
        public int AuthoritativeGaitMegaDecodeFiniteSamples { get; set; }
        public int AuthoritativeGaitMegaErrors { get; set; }
        public List<Rdr2AuthoritativeGaitClipEntryMatch> AuthoritativeGaitMegaCanonicalMappings { get; set; } = new();
        public int AuthoritativeMotionSetProbeLinks { get; set; }
        public int AuthoritativeMotionSetEntries { get; set; }
        public int AuthoritativeMotionSetDictionaryReferences { get; set; }
        public int AuthoritativeMotionSetExactYadLinks { get; set; }
        public int AuthoritativeMotionSetYadsLoaded { get; set; }
        public int AuthoritativeMotionSetAnimationsAdded { get; set; }
        public int AuthoritativeMotionSetErrors { get; set; }
        public int AuthoritativeMotionYadEntriesTotal { get; set; }
        public int AuthoritativeMotionYadFilesScanned { get; set; }
        public int AuthoritativeMotionYadExactMatches { get; set; }
        public bool AuthoritativeMotionYadScanTruncated { get; set; }
        public int AuthoritativeMotionYadScanErrors { get; set; }
        public List<Rdr2AuthoritativeMotionYadMatch> AuthoritativeMotionYadMatches { get; set; } = new();
        public int AuthoritativeMotionDictionaryMetadataTargets { get; set; }
        public int AuthoritativeMotionDictionaryMetadataCandidateFiles { get; set; }
        public int AuthoritativeMotionDictionaryMetadataFilesScanned { get; set; }
        public long AuthoritativeMotionDictionaryMetadataBytesScanned { get; set; }
        public int AuthoritativeMotionDictionaryMetadataRawHits { get; set; }
        public int AuthoritativeMotionDictionaryMetadataDownstreamRawHits { get; set; }
        public int AuthoritativeMotionDictionaryMetadataSemanticFilesDecoded { get; set; }
        public int AuthoritativeMotionDictionaryMetadataSemanticHits { get; set; }
        public int AuthoritativeMotionDictionaryMetadataDownstreamSemanticHits { get; set; }
        public int AuthoritativeMotionDictionaryMetadataErrors { get; set; }
        public bool AuthoritativeMotionDictionaryMetadataScanTruncated { get; set; }
        public List<Rdr2RawMetadataReferenceHit> AuthoritativeMotionDictionaryMetadataHits { get; set; } = new();
        public List<Rdr2AuthoritativeMotionSetLink> AuthoritativeMotionSetLinks { get; set; } = new();
        public int LocoCollectionTaskEntries { get; set; }
        public int LocoCollectionTaskSeedCount { get; set; }
        public string LocoCollectionMotionsDataFileType { get; set; }
        public string LocoCollectionMotionsPath { get; set; }
        public int LocoCollectionMotionsIndexKeys { get; set; }
        public int LocoCollectionClipSetIndexKeys { get; set; }
        public int LocoCollectionMotionSetIndexKeys { get; set; }
        public int LocoCollectionExactMatches { get; set; }
        public int LocoCollectionMotionDefinitions { get; set; }
        public int LocoCollectionMovementClipSetUses { get; set; }
        public int LocoCollectionClipSetReferences { get; set; }
        public int LocoCollectionClipSetKeyLinks { get; set; }
        public int LocoCollectionMotionSetReferences { get; set; }
        public int LocoCollectionMotionSetKeyLinks { get; set; }
        public int LocoCollectionErrors { get; set; }
        public List<Rdr2LocoCollectionSeed> LocoCollectionSeeds { get; set; } = new();
        public List<Rdr2LocoCollectionGraphEntry> LocoCollectionGraphEntries { get; set; } = new();
        public List<Rdr2MovementReferenceCrossLink> MovementReferenceCrossLinks { get; set; } = new();
        public List<Rdr2MovementReferenceSemanticHit> MovementReferenceSemanticHits { get; set; } = new();
        public List<Rdr2MovementReferenceYcdMatch> MovementReferenceAuthoritativeYcdMatches { get; set; } = new();

        [System.Text.Json.Serialization.JsonIgnore]
        public HashSet<string> MovementMetadataObjectHitKeys { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        [System.Text.Json.Serialization.JsonIgnore]
        public HashSet<string> MovementMetadataEntryContextKeys { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        [System.Text.Json.Serialization.JsonIgnore]
        public HashSet<string> MovementReferenceCrossLinkKeys { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        [System.Text.Json.Serialization.JsonIgnore]
        public HashSet<string> MovementReferenceSemanticHitKeys { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        [System.Text.Json.Serialization.JsonIgnore]
        public HashSet<string> MovementReferenceAuthoritativeYcdKeys { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    public sealed class Rdr2MotionTaskDatasetInfo
    {
        public string SourcePath { get; set; }
        public string Name { get; set; }
        public string OnFootType { get; set; }
        public string FallClipSetHash { get; set; }
        public string QuadIdleNetworkName { get; set; }
        public List<string> IdleClipSets { get; set; } = new();
        public string EyeIdleClipSetHash { get; set; }
        public string SwimmingNetworkName { get; set; }
        public string DivingNetworkName { get; set; }
        public string SwimmingClipSetHash { get; set; }
        public string SwimmingClipSetBaseHash { get; set; }
        public double WalkTurnRate { get; set; }
        public double JogTurnRate { get; set; }
        public double RunTurnRate { get; set; }
        public double SprintTurnRate { get; set; }
        public List<string> LeafScalars { get; set; } = new();
    }

    public sealed class Rdr2PedTaskDatasetInfo
    {
        public string SourcePath { get; set; }
        public string Name { get; set; }
        public List<string> LeafScalars { get; set; } = new();
    }

    public sealed class Rdr2MovementMetadataObjectHit
    {
        public string Kind { get; set; }
        public string DataFileType { get; set; }
        public string Path { get; set; }
        public string SourceKind { get; set; }
        public string ObjectPath { get; set; }
        public string ClrType { get; set; }
        public string MatchedValue { get; set; }
    }

    public sealed class Rdr2MovementMetadataEntryContext
    {
        public string DataFileType { get; set; }
        public string Path { get; set; }
        public int EntryIndex { get; set; }
        public string TriggerKind { get; set; }
        public string TriggerValue { get; set; }
        public string ClrType { get; set; }
        public bool HighSignal { get; set; }
        public bool SemanticHighSignal { get; set; }
        public bool ExactMovementClipSetSemanticHit { get; set; }
        public string KnownLocomotionYcdName { get; set; }
        public List<string> Scalars { get; set; } = new();
        public List<string> SemanticScalars { get; set; } = new();
    }

    public sealed class Rdr2MovementReferenceSeed
    {
        public string Kind { get; set; }
        public uint Hash { get; set; }
        public string SourceDataFileType { get; set; }
        public string SourcePath { get; set; }
        public int SourceEntryIndex { get; set; }
        public string SourceFieldPath { get; set; }
        public uint ParentHash { get; set; }
        public string Evidence { get; set; }
    }

    public sealed class Rdr2MovementSetProfile
    {
        public string Path { get; set; }
        public int EntryIndex { get; set; } = -1;
        public uint KeyHash { get; set; }
        public string KeyText { get; set; }
        public int Score { get; set; }
        public int ClipSetKeyIntersections { get; set; }
        public int FirstOrderSeedHits { get; set; }
        public int DerivedSeedHits { get; set; }
        public List<string> Signals { get; set; } = new();
        public List<string> SignalScalars { get; set; } = new();
        public List<string> SemanticScalars { get; set; } = new();
    }

    public sealed class Rdr2MovementNetworkToken
    {
        public string Kind { get; set; }
        public string Name { get; set; }
        public uint Hash { get; set; }
    }

    public sealed class Rdr2MovementNetworkReferenceHit
    {
        public string DataFileType { get; set; }
        public string Path { get; set; }
        public int EntryIndex { get; set; } = -1;
        public uint EntryKeyHash { get; set; }
        public string EntryKeyText { get; set; }
        public string TokenKind { get; set; }
        public string TokenName { get; set; }
        public uint TokenHash { get; set; }
        public string Evidence { get; set; }
        public List<string> MatchingScalars { get; set; } = new();
        public List<string> SemanticScalars { get; set; } = new();
    }

    public sealed class Rdr2RawMetadataReferenceHit
    {
        public string DataFileType { get; set; }
        public string Path { get; set; }
        public int FileSize { get; set; }
        public string TokenKind { get; set; }
        public string TokenName { get; set; }
        public uint TokenHash { get; set; }
        public string Evidence { get; set; }
        public int ByteOffset { get; set; } = -1;
        public bool Downstream { get; set; }
        public int EntryIndex { get; set; } = -1;
        public uint EntryKeyHash { get; set; }
        public string EntryKeyText { get; set; }
        public List<string> MatchingScalars { get; set; } = new();
        public List<string> SemanticScalars { get; set; } = new();
    }

    public sealed class Rdr2LogicalYcdDictionaryMatch
    {
        public string DictionaryName { get; set; }
        public uint DictionaryHash { get; set; }
        public string YcdPath { get; set; }
        public uint YcdFileHash { get; set; }
        public string InternalDictionaryName { get; set; }
        public uint InternalDictionaryHash { get; set; }
        public string Evidence { get; set; }
    }

    public sealed class Rdr2AuthoritativeClipSetLink
    {
        public string AnchorKind { get; set; }
        public string AnchorName { get; set; }
        public uint AnchorHash { get; set; }
        public string ClipSetPath { get; set; }
        public int ClipSetEntryIndex { get; set; } = -1;
        public uint ClipSetKeyHash { get; set; }
        public string ClipSetKeyText { get; set; }
        public string DictionaryName { get; set; }
        public uint DictionaryHash { get; set; }
        public string YcdPath { get; set; }
        public string YcdName { get; set; }
        public uint YcdFileHash { get; set; }
        public string YcdResolutionKind { get; set; }
        public bool ExactYcd { get; set; }
        public string Evidence { get; set; }
        public List<string> ClipSetSemanticScalars { get; set; } = new();
    }


    public sealed class Rdr2AuthoritativeGaitClipSetLink
    {
        public uint SourceCollectionIdentifier { get; set; }
        public uint SelectorHash { get; set; }
        public string SelectorText { get; set; }
        public uint ClipSetHash { get; set; }
        public string ClipSetName { get; set; }
        public string ClipSetPath { get; set; }
        public int ClipSetEntryIndex { get; set; } = -1;
        public string ClipSetKeyText { get; set; }
        public bool ExactClipSetEntry { get; set; }
        public string DictionaryName { get; set; }
        public uint DictionaryHash { get; set; }
        public string FallbackName { get; set; }
        public uint FallbackHash { get; set; }
        public string YcdPath { get; set; }
        public string YcdName { get; set; }
        public uint YcdFileHash { get; set; }
        public string YcdResolutionKind { get; set; }
        public bool ExactYcd { get; set; }
        public string Evidence { get; set; }
        public List<string> SourceMotions { get; set; } = new();
        public List<string> GaitLabels { get; set; } = new();
        public List<string> ClipSetSemanticScalars { get; set; } = new();
    }


    public sealed class Rdr2AuthoritativeGaitFallbackLink
    {
        public uint SourceCollectionIdentifier { get; set; }
        public uint SelectorHash { get; set; }
        public string SelectorText { get; set; }
        public uint RootClipSetHash { get; set; }
        public string RootClipSetName { get; set; }
        public List<string> RootGaitLabels { get; set; } = new();
        public int Depth { get; set; }
        public uint FallbackClipSetHash { get; set; }
        public int FallbackClipSetEntryIndex { get; set; } = -1;
        public string FallbackClipSetKeyText { get; set; }
        public string DictionaryName { get; set; }
        public uint DictionaryHash { get; set; }
        public string NextFallbackName { get; set; }
        public uint NextFallbackHash { get; set; }
        public string YcdPath { get; set; }
        public string YcdName { get; set; }
        public uint YcdFileHash { get; set; }
        public string YcdResolutionKind { get; set; }
        public bool ExactYcd { get; set; }
        public string Evidence { get; set; }
        public List<string> SemanticScalars { get; set; } = new();
    }


    public sealed class Rdr2AuthoritativeGaitDictionaryResourceMatch
    {
        public string DictionaryName { get; set; }
        public uint DictionaryHash { get; set; }
        public List<string> SourceKinds { get; set; } = new();
        public List<uint> RootClipSetHashes { get; set; } = new();
        public List<string> GaitLabels { get; set; } = new();
        public string ResourceKind { get; set; }
        public string ResourcePath { get; set; }
        public uint ResourceFileHash { get; set; }
        public string InternalDictionaryName { get; set; }
        public uint InternalDictionaryHash { get; set; }
        public int ClipCount { get; set; }
        public int AnimationCount { get; set; }
        public string Evidence { get; set; }
    }


    public sealed class Rdr2AuthoritativeGaitClipEntryMatch
    {
        public string DictionaryName { get; set; }
        public uint DictionaryHash { get; set; }
        public List<string> SourceKinds { get; set; } = new();
        public List<uint> RootClipSetHashes { get; set; } = new();
        public List<string> GaitLabels { get; set; } = new();
        public string YcdPath { get; set; }
        public uint YcdFileHash { get; set; }
        public string YcdDictionaryName { get; set; }
        public string ClipName { get; set; }
        public uint ClipNameHash { get; set; }
        public string ClipType { get; set; }
        public bool MotionNameMatch { get; set; }
        public List<string> AnimationHashes { get; set; } = new();
        public string Evidence { get; set; }
    }


    public sealed class Rdr2AuthoritativeGaitRawYcdHit
    {
        public string YcdPath { get; set; }
        public uint YcdFileHash { get; set; }
        public string YcdDictionaryName { get; set; }
        public List<uint> TargetHashes { get; set; } = new();
        public int ClipCount { get; set; }
        public List<uint> ObservedClipDictionaryHashes { get; set; } = new();
        public List<uint> ObservedClipNameHashes { get; set; } = new();
        public int ExactClipDictionaryMatches { get; set; }
        public int ExactMotionMatches { get; set; }
        public string Evidence { get; set; }
    }


    public sealed class Rdr2AuthoritativeMotionYadMatch
    {
        public string DictionaryName { get; set; }
        public uint DictionaryHash { get; set; }
        public string YadPath { get; set; }
        public uint YadFileHash { get; set; }
        public string InternalDictionaryName { get; set; }
        public uint InternalDictionaryHash { get; set; }
        public int AnimationCount { get; set; }
        public string Evidence { get; set; }
    }

    public sealed class Rdr2AuthoritativeMotionSetLink
    {
        public uint SourceCollectionIdentifier { get; set; }
        public uint SelectorHash { get; set; }
        public string SelectorText { get; set; }
        public uint MotionSetHash { get; set; }
        public string MotionSetPath { get; set; }
        public int MotionSetEntryIndex { get; set; } = -1;
        public string MotionSetKeyText { get; set; }
        public int DictionaryIndex { get; set; } = -1;
        public string DictionaryName { get; set; }
        public uint DictionaryHash { get; set; }
        public string FallbackName { get; set; }
        public uint FallbackHash { get; set; }
        public string YadPath { get; set; }
        public uint YadFileHash { get; set; }
        public string YadDictionaryName { get; set; }
        public string YadDictionaryHash { get; set; }
        public int YadAnimationCount { get; set; }
        public bool ExactYad { get; set; }
        public string YadResolutionKind { get; set; }
        public string YcdPath { get; set; }
        public uint YcdFileHash { get; set; }
        public bool ExactYcd { get; set; }
        public string Evidence { get; set; }
        public string Error { get; set; }
        public List<string> MotionSetSemanticScalars { get; set; } = new();
    }

    public sealed class Rdr2LocoCollectionSeed
    {
        public string TaskLocoPath { get; set; }
        public int TaskLocoEntryIndex { get; set; } = -1;
        public uint DeerHash { get; set; }
        public string FilterSetId { get; set; }
        public uint CollectionIdentifier { get; set; }
        public string CollectionText { get; set; }
        public uint SelectorHash { get; set; }
        public string SelectorText { get; set; }
        public string SourceFieldPath { get; set; }
    }

    public sealed class Rdr2LocoMotionNode
    {
        public int VariantIndex { get; set; } = -1;
        public string Name { get; set; }
        public uint NameHash { get; set; }
        public string Motion { get; set; }
        public uint MotionHash { get; set; }
        public string MotionSet { get; set; }
        public uint MotionSetHash { get; set; }
        public string ClipSet { get; set; }
        public uint ClipSetHash { get; set; }
        public string MoveNetwork { get; set; }
        public uint MoveNetworkHash { get; set; }
        public int? MinGait { get; set; }
        public int? MaxGait { get; set; }
        public int? CurrentGait { get; set; }
        public int? MinCurrentGait { get; set; }
        public int? MaxCurrentGait { get; set; }
        public double? Score { get; set; }
    }

    public sealed class Rdr2LocoMotionDefinition
    {
        public int MotionIndex { get; set; } = -1;
        public string Key { get; set; }
        public uint KeyHash { get; set; }
        public Rdr2LocoMotionNode Item { get; set; }
        public Rdr2LocoMotionNode Base { get; set; }
        public List<Rdr2LocoMotionNode> Variants { get; set; } = new();
    }

    public sealed class Rdr2LocoResourceKeyLink
    {
        public string ResourceKind { get; set; }
        public uint Hash { get; set; }
        public string Path { get; set; }
        public int EntryIndex { get; set; } = -1;
        public string KeyText { get; set; }
        public uint SourceCollectionIdentifier { get; set; }
    }

    public sealed class Rdr2LocoCollectionGraphEntry
    {
        public string TaskLocoPath { get; set; }
        public int TaskLocoEntryIndex { get; set; } = -1;
        public uint CollectionIdentifier { get; set; }
        public string CollectionText { get; set; }
        public uint SelectorHash { get; set; }
        public string SelectorText { get; set; }
        public string MotionsDataFileType { get; set; }
        public string MotionsPath { get; set; }
        public int MotionsEntryIndex { get; set; } = -1;
        public string MotionsEntryKeyText { get; set; }
        public bool ExactCollectionMatch { get; set; }
        public bool UsesMovementClipSet { get; set; }
        public List<Rdr2LocoMotionDefinition> Motions { get; set; } = new();
        public List<uint> ReferencedClipSetHashes { get; set; } = new();
        public List<uint> ReferencedMotionSetHashes { get; set; } = new();
        public List<Rdr2LocoResourceKeyLink> ClipSetKeyLinks { get; set; } = new();
        public List<Rdr2LocoResourceKeyLink> MotionSetKeyLinks { get; set; } = new();
    }


    public sealed class Rdr2MovementReferenceCrossLink
    {
        public string SeedKind { get; set; }
        public uint SeedHash { get; set; }
        public string MotionSetPath { get; set; }
        public int MotionSetEntryIndex { get; set; } = -1;
        public uint MotionSetKeyHash { get; set; }
        public string MotionSetKeyText { get; set; }
        public string ClipSetPath { get; set; }
        public int ClipSetEntryIndex { get; set; } = -1;
        public uint ClipSetKeyHash { get; set; }
        public string ClipSetKeyText { get; set; }
        public string YcdName { get; set; }
        public string YcdPath { get; set; }
        public string Evidence { get; set; }
        public List<string> MotionSetSemanticScalars { get; set; } = new();
        public List<string> ClipSetSemanticScalars { get; set; } = new();
    }

    public sealed class Rdr2MovementReferenceSemanticHit
    {
        public string DataFileType { get; set; }
        public string Path { get; set; }
        public int EntryIndex { get; set; } = -1;
        public uint EntryKeyHash { get; set; }
        public string EntryKeyText { get; set; }
        public string SeedKind { get; set; }
        public uint SeedHash { get; set; }
        public List<string> MatchingScalars { get; set; } = new();
        public string KnownYcdName { get; set; }
        public string KnownYcdPath { get; set; }
    }

    public sealed class Rdr2MovementReferenceYcdMatch
    {
        public string YcdName { get; set; }
        public string YcdPath { get; set; }
        public string SeedKind { get; set; }
        public uint SeedHash { get; set; }
        public string MotionSetPath { get; set; }
        public int MotionSetEntryIndex { get; set; } = -1;
        public string ClipSetPath { get; set; }
        public int ClipSetEntryIndex { get; set; } = -1;
        public string Evidence { get; set; }
    }

    public sealed class Rdr2MovementMetadataXmlFile
    {
        public string DataFileType { get; set; }
        public string Path { get; set; }
        public string Name { get; set; }
        public uint FileHash { get; set; }
        public bool Loaded { get; set; }
        public bool TextFallbackLoaded { get; set; }
        public string RootName { get; set; }
        public int XmlLength { get; set; }
        public bool ContainsMovementClipSet { get; set; }
        public bool ContainsMotionTaskDataSet { get; set; }
        public bool ContainsTargetAnimal { get; set; }
        public bool ContainsTargetYcdName { get; set; }
        public string Error { get; set; }
    }

    public sealed class Rdr2MovementMetadataXmlHit
    {
        public string Kind { get; set; }
        public string DataFileType { get; set; }
        public string Path { get; set; }
        public string NodePath { get; set; }
        public string MatchedValue { get; set; }
        public string Evidence { get; set; }
        public string Context { get; set; }
    }

    public sealed class Rdr2ClipInfo
    {
        public string Name { get; set; }
        public string Type { get; set; }
        public string NameHash { get; set; }
        public string DictHash { get; set; }
        public string SourceYcdPath { get; set; }
        public float StartTime { get; set; }
        public float EndTime { get; set; }
        public float Speed { get; set; }
        public List<string> AnimationHashes { get; set; } = new();
    }

    public sealed class Rdr2AnimationDictionaryInfo
    {
        public string Kind { get; set; }
        public string Name { get; set; }
        public string Hash { get; set; }
        public string Path { get; set; }
        public int Animations { get; set; }
    }

    public sealed class Rdr2AnimationEntry
    {
        public string Key { get; set; }
        public string Name { get; set; }
        public string DictionaryName { get; set; }
        public string SourcePath { get; set; }
        public int FrameCount { get; set; }
        public float Duration { get; set; }
        public ushort SequenceSize { get; set; }
        public int Sequences { get; set; }
        public int Tracks { get; set; }
        public ushort Flags { get; set; }
        public uint Signature { get; set; }
        public int UniqueBoneIds { get; set; }
        public int MatchedSkeletonTags { get; set; }
        public int MissingSkeletonTags { get; set; }
        public int RootPositionTracks { get; set; }
        public int RootRotationTracks { get; set; }
        public int IncrementalFloatChannels { get; set; }
        public Dictionary<string, int> TypeIdCounts { get; set; } = new();
        public Dictionary<string, int> TrackIdCounts { get; set; } = new();
        public Dictionary<string, int> ChannelTypeCounts { get; set; } = new();

        [System.Text.Json.Serialization.JsonIgnore]
        public Rsc8Anim RuntimeAnimation { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        public Rsc8AnimDictionary RuntimeDictionary { get; set; }
    }

    public sealed class Rdr2AnimationCandidate
    {
        public string Key { get; set; }
        public int Score { get; set; }
        public string Name { get; set; }
        public string DictionaryName { get; set; }
        public string SourcePath { get; set; }
        public int FrameCount { get; set; }
        public float Duration { get; set; }
        public int Tracks { get; set; }
        public int UniqueBoneIds { get; set; }
        public int MatchedSkeletonTags { get; set; }
        public int MissingSkeletonTags { get; set; }
        public int IncrementalFloatChannels { get; set; }
        public double SkeletonCoverage { get; set; }
        public bool IsLocomotionLike { get; set; }
        public bool TargetAnimalMatch { get; set; }
    }

    public sealed class Rdr2MovementClipSetMatch
    {
        public string Kind { get; set; }
        public string Path { get; set; }
        public string Name { get; set; }
        public uint FileHash { get; set; }
        public string Evidence { get; set; }
    }

    public sealed class Rdr2LocomotionYcdCandidate
    {
        public string Path { get; set; }
        public string Name { get; set; }
        public int PathScore { get; set; }
        public int ContentScore { get; set; }
        public int TotalScore { get; set; }
        public bool TargetAnimalMatch { get; set; }
        public int Clips { get; set; }
        public int AnimMapEntries { get; set; }
    }
}
