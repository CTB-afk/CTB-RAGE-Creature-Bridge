using CodeX.Games.CreatureBridge.ArchiveScanning;
using CodeX.Games.CreatureBridge.Diagnostics;
using CodeX.Games.CreatureBridge.Geometry;
using CodeX.Games.CreatureBridge.Skeleton;
using System.Text;
using System.IO.Compression;

namespace CTB.CreatureBridge.EngineHost;

internal static class Program
{
    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        try
        {
            var command = Parse(args);
            if (command == null) { PrintUsage(); return 2; }
            return command.Command switch
            {
                "scan" => RunScan(command),
                "compare" => RunCompare(command),
                "weight-preflight" => RunWeightPreflight(command),
                _ => throw new ArgumentException($"Unsupported command '{command.Command}'.")
            };
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"ERROR: {ex.GetType().Name}: {ex.Message}");
            Console.Error.WriteLine("[CTB] Full exception trace:");
            Console.Error.WriteLine(ex);
            return 1;
        }
    }

    private static int RunScan(EngineHostCommand command)
    {
        var scanner = new CodeXGameInstallCreatureScanner();
        var options = CreateOptions(command);
        void Log(string text) { if (!command.Quiet) Console.Error.WriteLine(text); }
        GameInstallCreatureScanResult result = command.Game switch
        {
            "rdr2" => scanner.ScanRdr2(command.GameFolder, options, Log),
            "gta5" => scanner.ScanGta5(command.GameFolder, options, Log),
            _ => throw new ArgumentException($"Unsupported game '{command.Game}'.")
        };
        var manifest = GameInstallCreatureManifest.FromResult(result, command.Creature);
        WriteOutput(command.Output, manifest.ToJson(true), command.Quiet, "Manifest");
        return result.SeedFile == null ? 3 : 0;
    }

    private static int RunCompare(EngineHostCommand command)
    {
        var (rdr2, gta5) = ScanComparisonPair(command);
        var report = new SkeletonCompatibilityAnalyzer().Analyze(rdr2.Skeleton, gta5.Skeleton);
        var remap = new WeightRemapper().BuildPlan(report, minimumConfidence: 70, allowAncestorFallback: true);
        var manifest = SkeletonComparisonManifest.FromReport(command.Creature, rdr2, gta5, report);

        if (!command.Quiet)
        {
            Console.Error.WriteLine();
            Console.Error.WriteLine("[COMPARE] Skeleton compatibility");
            Console.Error.WriteLine(SkeletonCompatibilityReportText.Build(report));

            var totalSourceBones = report.Source?.Bones.Count ?? 0;
            var remappedBones = remap.SourceToTarget.Count;
            var effectiveCoverage = totalSourceBones == 0 ? 0.0 : 100.0 * remappedBones / totalSourceBones;
            Console.Error.WriteLine();
            Console.Error.WriteLine("[WEIGHTS] Transfer readiness");
            Console.Error.WriteLine($"Direct source-bone mappings:      {remap.DirectMappings}");
            Console.Error.WriteLine($"Ancestor-collapse mappings:       {remap.AncestorFallbackMappings}");
            Console.Error.WriteLine($"Unresolved source bones:          {remap.UnresolvedBones.Count}");
            Console.Error.WriteLine($"Effective source-bone coverage:   {effectiveCoverage:0.0}%");
            Console.Error.WriteLine("[WEIGHTS] Note: ancestor-collapse coverage means weights can be preserved, not that the two rigs are anatomically identical.");

            if (remap.UnresolvedBones.Count > 0)
            {
                Console.Error.WriteLine("[WEIGHTS] Unresolved bones (first 30):");
                foreach (var bone in remap.UnresolvedBones.Take(30))
                    Console.Error.WriteLine($"  - #{bone.Index} {bone.Name} tag=0x{bone.Tag:X4} parent={bone.ParentIndex} depth={bone.Depth}");
            }
            if (report.UnmatchedTarget.Count > 0)
            {
                Console.Error.WriteLine("[WEIGHTS] Unused GTA target bones (first 20):");
                foreach (var bone in report.UnmatchedTarget.Take(20))
                    Console.Error.WriteLine($"  - #{bone.Index} {bone.Name} tag=0x{bone.Tag:X4} parent={bone.ParentIndex} depth={bone.Depth}");
            }
        }

        WriteOutput(command.Output, manifest.ToJson(true), command.Quiet, "Skeleton comparison");
        return report.Matches.Count == 0 ? 4 : 0;
    }

    private static int RunWeightPreflight(EngineHostCommand command)
    {
        var (rdr2, gta5) = ScanComparisonPair(command);
        var compatibility = new SkeletonCompatibilityAnalyzer().Analyze(rdr2.Skeleton, gta5.Skeleton);
        var sourceYft = rdr2.Bundle?.SeedPiecePack as CodeX.Games.RDR2.Files.YftFile;
        if (sourceYft == null)
            throw new InvalidOperationException("RDR2 scan did not retain the loaded seed YFT required for geometry weight preflight.");

        Console.Error.WriteLine();
        Console.Error.WriteLine("[PREFLIGHT] Reading real RDR2 deer skinned geometries...");
        var report = new GoldenDeerWeightPreflight().Run(sourceYft, rdr2.Skeleton, gta5.Skeleton, compatibility);

        if (!command.Quiet)
        {
            Console.Error.WriteLine();
            Console.Error.WriteLine("[PREFLIGHT] Deer mesh weight transfer");
            Console.Error.WriteLine($"LODs present:                    {report.LodsPresent}");
            Console.Error.WriteLine($"Models scanned:                  {report.ModelsScanned}");
            Console.Error.WriteLine($"Skinned models:                  {report.SkinnedModels}");
            Console.Error.WriteLine($"Geometries scanned:              {report.GeometriesScanned}");
            Console.Error.WriteLine($"Successful geometries:           {report.SuccessfulGeometries}");
            Console.Error.WriteLine($"Total vertices:                  {report.TotalVertices:N0}");
            Console.Error.WriteLine($"Input influences:                {report.InputInfluences:N0}");
            Console.Error.WriteLine($"Output influences:               {report.OutputInfluences:N0}");
            Console.Error.WriteLine($"Collapsed influences:            {report.CollapsedInfluences:N0}");
            Console.Error.WriteLine($"Dropped influences (>4 limit):   {report.DroppedInfluences:N0}");
            Console.Error.WriteLine($"Unresolved influences:           {report.UnresolvedInfluences:N0}");
            Console.Error.WriteLine($"Unresolved weight:               {report.UnresolvedWeight:0.000000}");
            Console.Error.WriteLine($"Source zero-weight vertices:     {report.SourceVerticesWithNoInfluences:N0}");
            Console.Error.WriteLine($"Target zero-weight vertices:     {report.TargetVerticesWithNoInfluences:N0}");
            Console.Error.WriteLine($"Ready for geometry conversion:   {(report.IsReadyForGeometryConversion ? "YES" : "NO")}");

            foreach (var geometry in report.Geometries.Take(40))
                Console.Error.WriteLine($"[PREFLIGHT] {geometry.Lod} M{geometry.ModelIndex} G{geometry.GeometryIndex}: vertices={geometry.VertexCount:N0}, palette={geometry.BonePaletteCount}, collapsed={geometry.CollapsedInfluences:N0}, dropped={geometry.DroppedInfluences:N0}, unresolved={geometry.UnresolvedInfluences:N0}, errors={geometry.Errors.Count}");

            if (report.Errors.Count > 0)
            {
                Console.Error.WriteLine("[PREFLIGHT] Errors (first 30):");
                foreach (var error in report.Errors.Take(30)) Console.Error.WriteLine("  - " + error);
            }

            if (report.TotalVertices < 1000)
            {
                Console.Error.WriteLine();
                Console.Error.WriteLine("[METAPED] Base fragment is tiny; resolving logical ped and real visual assembly...");
                try
                {
                    var assembly = new Rdr2MetaPedAssemblyResolver().ResolveFromGameFolder(
                        command.Rdr2Folder,
                        rdr2.SeedFile.Path,
                        command.Creature,
                        text => Console.Error.WriteLine(text));

                    if (assembly.Vertices > report.TotalVertices)
                    {
                        Console.Error.WriteLine(
                            $"[METAPED] SUCCESS: assembled MetaPed has {assembly.Vertices:N0} vertices " +
                            $"vs base fragment {report.TotalVertices:N0}.");

                        Console.Error.WriteLine();
                        Console.Error.WriteLine(
                            "[ASSEMBLED] Probing all assembled MetaPed meshes for GTA GTAV1 compatibility...");
                        var assembledProbe = new Rdr2AssembledPiecePreflight().Run(
                            assembly.Piece,
                            text => Console.Error.WriteLine(text));

                        if (assembledProbe.Success)
                        {
                            Console.Error.WriteLine(
                                "[ASSEMBLED] SUCCESS: every visible assembled mesh can be normalized to GTA GTAV1 layout.");

                            Console.Error.WriteLine();
                            Console.Error.WriteLine(
                                "[FULL-SKIN] Transferring assembled RDR2 deer weights to GTA skeleton and validating round-trip...");

                            var assembledSourceSkeleton = assembly.CompositeSkeleton;
                            if (assembledSourceSkeleton == null || assembledSourceSkeleton.Bones.Count == 0)
                                throw new InvalidOperationException(
                                    "Assembled MetaPed did not expose a usable runtime-composed skeleton.");

                            var assembledCompatibility = new SkeletonCompatibilityAnalyzer().Analyze(
                                assembledSourceSkeleton,
                                gta5.Skeleton);

                            Console.Error.WriteLine(
                                $"[FULL-SKIN] Composite source skeleton: {assembledSourceSkeleton.Bones.Count:N0} bones " +
                                $"(base fragment was {rdr2.Skeleton.Bones.Count:N0}).");
                            Console.Error.WriteLine(
                                $"[FULL-SKIN] Composite mapping: exactTag={assembledCompatibility.ExactTagMatches:N0}, " +
                                $"exactName={assembledCompatibility.ExactNameMatches:N0}, " +
                                $"normalized={assembledCompatibility.NormalizedNameMatches:N0}, " +
                                $"topology={assembledCompatibility.TopologyRestPoseMatches:N0}, " +
                                $"unmatchedSource={assembledCompatibility.UnmatchedSource.Count:N0}.");

                            var fullSkin = new Rdr2AssembledSkinTransferPreflight().Run(
                                assembly.Piece,
                                assembledSourceSkeleton,
                                gta5.Skeleton,
                                assembledCompatibility,
                                text => Console.Error.WriteLine(text));

                            if (fullSkin.Success)
                            {
                                Console.Error.WriteLine(
                                    $"[FULL-SKIN] SUCCESS: all {fullSkin.Vertices:N0} assembled deer vertices passed GTA skin transfer/round-trip.");

                                var gtaHostYft = gta5.Bundle?.SeedPiecePack as CodeX.Games.GTA5.Files.YftFile;
                                if (gtaHostYft == null)
                                    throw new InvalidOperationException(
                                        "GTA5 scan did not retain the host YFT required for candidate drawable generation.");

                                var candidateOutput = string.IsNullOrWhiteSpace(command.Output)
                                    ? Path.GetFullPath("CTB-rdr2-deer-gta-candidate.ydr")
                                    : Path.Combine(
                                        Path.GetDirectoryName(Path.GetFullPath(command.Output)) ?? ".",
                                        Path.GetFileNameWithoutExtension(command.Output) + ".candidate.ydr");

                                Console.Error.WriteLine();
                                Console.Error.WriteLine(
                                    "[HOST-YDR] Building first serializable GTA V drawable from the converted RDR2 deer...");

                                var hostCandidate = new GtaHostDrawableCandidateBuilder().BuildAndSave(
                                    assembly.Piece,
                                    assembledSourceSkeleton,
                                    gta5.Skeleton,
                                    assembledCompatibility,
                                    gtaHostYft,
                                    candidateOutput,
                                    text => Console.Error.WriteLine(text));

                                if (hostCandidate.Success)
                                {
                                    Console.Error.WriteLine(
                                        $"[HOST-YDR] SUCCESS: GTA drawable candidate written ({hostCandidate.SerializedBytes:N0} bytes)." );

                                    var hybridOutput = Path.Combine(
                                        Path.GetDirectoryName(candidateOutput) ?? ".",
                                        Path.GetFileNameWithoutExtension(candidateOutput) + ".hybrid.ydr");

                                    Console.Error.WriteLine();
                                    Console.Error.WriteLine(
                                        "[HYBRID] Building GTA75 + weighted RDR extra-bone comparison candidate...");

                                    var hybridReport = new HybridSkeletonExperimentBuilder().BuildAndSave(
                                        assembly.Piece,
                                        assembledSourceSkeleton,
                                        gta5.Skeleton,
                                        assembledCompatibility,
                                        gtaHostYft,
                                        hybridOutput,
                                        fullSkin.CollapsedInfluences,
                                        text => Console.Error.WriteLine(text));

                                    if (hybridReport.Success)
                                    {
                                        Console.Error.WriteLine(
                                            $"[HYBRID] SUCCESS: comparison YDR written with {hybridReport.HybridBones:N0} bones; " +
                                            $"collapsed influences {hybridReport.Gta75CollapsedInfluences:N0} -> " +
                                            $"{hybridReport.CollapsedInfluences:N0}.");
                                    }
                                    else
                                    {
                                        Console.Error.WriteLine("[HYBRID] Candidate generation did not pass validation.");
                                    }

                                    var rdrFullOutput = Path.Combine(
                                        Path.GetDirectoryName(candidateOutput) ?? ".",
                                        Path.GetFileNameWithoutExtension(candidateOutput) + ".rdrfull.ydr");

                                    Console.Error.WriteLine();
                                    Console.Error.WriteLine(
                                        "[RDR-FULL] Building full RDR2 runtime skeleton RSC7 candidate (no GTA75 retarget)...");

                                    var rdrFullReport = new FullRdrSkeletonCandidateBuilder().BuildAndSave(
                                        assembly.Piece,
                                        assembledSourceSkeleton,
                                        gtaHostYft,
                                        rdrFullOutput,
                                        text => Console.Error.WriteLine(text));

                                    if (rdrFullReport.Success)
                                    {
                                        Console.Error.WriteLine(
                                            $"[RDR-FULL] SUCCESS: {rdrFullReport.ExportedBones:N0}-bone RDR skeleton candidate " +
                                            $"written with {rdrFullReport.Vertices:N0} vertices.");

                                        var animReportPath = Path.Combine(
                                            Path.GetDirectoryName(rdrFullOutput) ?? ".",
                                            Path.GetFileNameWithoutExtension(rdrFullOutput) + ".animations.json");

                                        Console.Error.WriteLine();
                                        Console.Error.WriteLine(
                                            "[RDR-ANIM] Discovering RDR2 YCD/YAD animation graph for the same 311-bone creature...");

                                        var animReport = new Rdr2AnimationDiscoveryProbe().Run(
                                            command.Rdr2Folder,
                                            assembly.PedName,
                                            assembly.ClipDictionaryName,
                                            assembledSourceSkeleton,
                                            animReportPath,
                                            text => Console.Error.WriteLine(text),
                                            assembly.AnimationMetadata,
                                            assembly.Piece.Skeleton as CodeX.Games.RDR2.RSC8.Rsc8Skeleton,
                                            assembly.Piece,
                                            rdr2.Skeleton,
                                            sourceYft.Piece?.Skeleton as CodeX.Games.RDR2.RSC8.Rsc8Skeleton);

                                        if (animReport.ReadyForRsc7Bake)
                                        {
                                            Console.Error.WriteLine(
                                                "[RDR-ANIM] SUCCESS: authoritative gait source and animation track-to-skeleton mapping " +
                                                "are ready for the first production RSC7 encoder checkpoint.");
                                        }
                                        else if (animReport.AuthoritativeGaitMegaAuthoritative && animReport.Rsc7TrackMapWritten)
                                        {
                                            Console.Error.WriteLine(
                                                $"[RDR-ANIM] TRACK MAP PENDING: authoritative gait source + bake-input manifest are proven, " +
                                                $"but {animReport.Rsc7TrackMapUnresolvedBoneIds:N0} non-zero animation BoneId(s) remain unresolved; " +
                                                $"semanticProbe={(animReport.Rsc8BoneIdSemanticProbeWritten ? "YES" : "NO")}; " +
                                                $"seedBonesMap={(animReport.Rsc8SeedBoneMapProbeWritten ? "YES" : "NO")}; " +
                                                $"seedNativeHits={animReport.Rsc8SeedBoneMapPriorUnresolvedHits:N0}; " +
                                                $"seedRemaining={animReport.Rsc8SeedBoneMapRemainingUnresolvedIds:N0}; " +
                                                $"mappingNamespace={(animReport.Rsc8MappingNamespaceProbeWritten ? "YES" : "NO")}; " +
                                                $"rotationIds={animReport.Rsc8MappingNamespaceRotationIds:N0}; " +
                                                $"mappingStructHits={animReport.Rsc8MappingNamespaceUnresolvedValueHits:N0}; " +
                                                $"mappingStructure={(animReport.Rsc8MappingStructureProbeWritten ? "YES" : "NO")}; " +
                                                $"permutations={animReport.Rsc8MappingStructurePermutationCandidates:N0}; " +
                                                $"bestAnchors={animReport.Rsc8MappingStructureBestAnchorMatches:N0}/{animReport.Rsc8MappingStructureAnchorTotal:N0}; " +
                                                $"rigCensus={(animReport.Rsc8AnimationRigCensusWritten ? "YES" : "NO")}; " +
                                                $"rigBest={animReport.Rsc8AnimationRigBestRotationMatches:N0}/{animReport.Rsc8MappingNamespaceRotationIds:N0}; " +
                                                $"rigPerfect={animReport.Rsc8AnimationRigPerfectCandidates:N0}; " +
                                                $"nameCensus={(animReport.Rsc8AnimationBoneNameCensusWritten ? "YES" : "NO")}; " +
                                                $"nameAnchors={animReport.Rsc8AnimationBoneNameAnchorExactMatches:N0}/{animReport.Rsc8AnimationBoneNameAnchorTotal:N0}; " +
                                                $"nameAltLinks={animReport.Rsc8AnimationBoneNameUniqueAlternateLinks:N0}/{animReport.Rsc8AnimationBoneNameAlternateTotal:N0}; " +
                                                $"nameCollisions={animReport.Rsc8AnimationBoneNameCollisionTargets:N0}; " +
                                                $"runtimeBoneProbePackage={(animReport.Rdr2RuntimeBoneIndexProbePackageWritten ? "YES" : "NO")}; " +
                                                $"runtimeBoneProbeIds={animReport.Rdr2RuntimeBoneIndexProbeRotationIds:N0}; " +
                                                $"positionSig={(animReport.Rsc8AnimationPositionSignatureProbeWritten ? "YES" : "NO")}; " +
                                                $"positionAnchors={animReport.Rsc8AnimationPositionAnchorMatches:N0}/{animReport.Rsc8AnimationPositionAnchorRows:N0}; " +
                                                $"positionAltLinks={animReport.Rsc8AnimationPositionUniqueAlternateLinks:N0}/{animReport.Rsc8AnimationPositionAlternateRows:N0}; " +
                                                $"positionCollisions={animReport.Rsc8AnimationPositionCollisionTargets:N0}; " +
                                                $"globalPosition={(animReport.Rsc8AnimationGlobalPositionProbeWritten ? "YES" : "NO")}; " +
                                                $"globalAnchors={animReport.Rsc8AnimationGlobalPositionAnchorMatches:N0}/{animReport.Rsc8AnimationGlobalPositionAnchorRows:N0}; " +
                                                $"globalAssigned={animReport.Rsc8AnimationGlobalPositionAssignedRows:N0}; " +
                                                $"globalWithin2p5mm={animReport.Rsc8AnimationGlobalPositionWithin0025:N0}; " +
                                                $"globalNearest={animReport.Rsc8AnimationGlobalPositionAssignedNearest:N0}; " +
                                                $"globalAmbiguous={animReport.Rsc8AnimationGlobalPositionAmbiguousRows:N0}; " +
                                                $"temporalRotation={(animReport.Rsc8AnimationTemporalRotationFingerprintWritten ? "YES" : "NO")}; " +
                                                $"temporalAnimations={animReport.Rsc8AnimationTemporalRotationFingerprintAnimations:N0}; " +
                                                $"temporalIds={animReport.Rsc8AnimationTemporalRotationFingerprintUniqueRotationIds:N0}; " +
                                                $"temporalAnchors={animReport.Rsc8AnimationTemporalRotationFingerprintDirectAnchorIds:N0}; " +
                                                $"temporalAlternates={animReport.Rsc8AnimationTemporalRotationFingerprintAlternateIds:N0}; " +
                                                "production RSC7 bake stays blocked.");
                                        }
                                        else if (animReport.LocomotionCandidateReady)
                                        {
                                            Console.Error.WriteLine(
                                                $"[RDR-ANIM] LOCOMOTION FOUND: '{animReport.SelectedCandidate?.Name}' decoded successfully. " +
                                                "Authoritative metadata/track mapping is the remaining gate before production RSC7 bake.");
                                        }
                                        else if (animReport.DecoderReady)
                                        {
                                            Console.Error.WriteLine(
                                                "[RDR-ANIM] Decoder works, but the selected animation is diagnostic rather than a clean locomotion candidate.");
                                        }
                                        else
                                        {
                                            Console.Error.WriteLine(
                                                "[RDR-ANIM] Discovery completed, but no clean locomotion candidate is ready yet.");
                                        }

                                        CompactResearchArtifacts(animReportPath, command.Quiet);
                                    }
                                    else
                                    {
                                        Console.Error.WriteLine(
                                            "[RDR-FULL] Candidate generation did not pass validation.");
                                    }
                                }
                                else
                                {
                                    Console.Error.WriteLine("[HOST-YDR] Candidate generation did not pass validation.");
                                }
                            }
                            else
                            {
                                Console.Error.WriteLine(
                                    $"[FULL-SKIN] PARTIAL/FAILED: {fullSkin.SuccessfulMeshes}/{fullSkin.Meshes} meshes passed.");
                            }
                        }
                        else
                        {
                            Console.Error.WriteLine(
                                $"[ASSEMBLED] PARTIAL: {assembledProbe.TranscodeSuccesses}/{assembledProbe.Meshes} meshes passed.");
                        }
                    }
                    else
                    {
                        Console.Error.WriteLine(
                            $"[METAPED] WARNING: assembled MetaPed is still only {assembly.Vertices:N0} vertices.");
                    }
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"[METAPED] Assembly failed: {ex.Message}");
                    if (Environment.GetEnvironmentVariable("CTB_DEBUG") == "1")
                        Console.Error.WriteLine(ex);
                }
            }
        }

        WriteOutput(command.Output, report.ToJson(true), command.Quiet, "Weight preflight");
        return report.IsReadyForGeometryConversion ? 0 : 5;
    }

    private static (GameInstallCreatureScanResult Rdr2, GameInstallCreatureScanResult Gta5) ScanComparisonPair(EngineHostCommand command)
    {
        var scanner = new CodeXGameInstallCreatureScanner();
        var options = CreateOptions(command);
        options.LoadSeedPieceDependencies = true;
        void Log(string text) { if (!command.Quiet) Console.Error.WriteLine(text); }

        Log($"[COMPARE] Scanning RDR2 live '{command.Creature}' seed...");
        var rdr2 = scanner.ScanRdr2(command.Rdr2Folder, options, Log);
        if (rdr2.SeedFile == null) throw new InvalidOperationException("RDR2 live creature seed was not found.");
        if (rdr2.Skeleton == null || rdr2.Skeleton.Bones.Count == 0) throw new InvalidOperationException($"RDR2 seed '{rdr2.SeedFile.Path}' did not expose a usable skeleton.");

        GC.Collect();
        GC.WaitForPendingFinalizers();

        Log($"[COMPARE] Scanning GTA5 host for '{command.Creature}'...");
        var gta5 = scanner.ScanGta5(command.Gta5Folder, options, Log);
        if (gta5.SeedFile == null) throw new InvalidOperationException("GTA5 host creature seed was not found.");
        if (gta5.Skeleton == null || gta5.Skeleton.Bones.Count == 0) throw new InvalidOperationException($"GTA5 seed '{gta5.SeedFile.Path}' did not expose a usable skeleton.");

        Log($"[COMPARE] RDR2 skeleton: {rdr2.Skeleton.Bones.Count:N0} bones.");
        Log($"[COMPARE] GTA5 skeleton: {gta5.Skeleton.Bones.Count:N0} bones.");
        return (rdr2, gta5);
    }

    private static GameInstallCreatureScanOptions CreateOptions(EngineHostCommand command)
    {
        var options = new GameInstallCreatureScanOptions
        {
            CreatureId = command.Creature,
            MinimumConfidence = command.MinimumConfidence,
            MaxCandidates = command.MaxCandidates,
            LoadSeedPieceDependencies = !command.NoDependencies,
        };
        foreach (var token in command.AdditionalTokens) options.AdditionalTokens.Add(token);
        return options;
    }


    private static string CompactResearchArtifacts(string animationReportPath, bool quiet)
    {
        if (string.IsNullOrWhiteSpace(animationReportPath)) return null;

        var fullAnimationReportPath = Path.GetFullPath(animationReportPath);
        var directory = Path.GetDirectoryName(fullAnimationReportPath) ?? ".";
        const string animationsSuffix = ".animations.json";
        var prefix = fullAnimationReportPath.EndsWith(animationsSuffix, StringComparison.OrdinalIgnoreCase)
            ? fullAnimationReportPath.Substring(0, fullAnimationReportPath.Length - animationsSuffix.Length)
            : Path.Combine(directory, Path.GetFileNameWithoutExtension(fullAnimationReportPath));

        var diagnosticSuffixes = new[]
        {
            ".animations.json",
            ".rsc7-trackmap-preflight.json",
            ".rsc8-boneid-semantic-probe.json",
            ".rsc8-seed-bonesmap-probe.json",
            ".rsc8-mapping-namespace-probe.json",
            ".rsc8-mapping-structure-probe.json",
            ".rsc8-animation-rig-skeleton-census.json",
            ".rsc8-animation-bone-name-census.json",
            ".rdr2-runtime-bone-index-input.json",
            ".CTB_RDR2_RuntimeBoneIndexProbe.cs",
            ".RDR2_RUNTIME_BONE_INDEX_PROBE_README.txt",
            ".rsc8-animation-position-signature-probe.json",
            ".rsc8-animation-global-position-assignment-probe.json",
            ".rsc8-animation-temporal-rotation-fingerprints.json",
            ".rsc8-animation-static-rotation-bind-probe.json",
            ".rsc8-animation-combined-static-transform-probe.json",
            ".rsc7-bake-manifest.json",
        };

        var files = diagnosticSuffixes
            .Select(suffix => prefix + suffix)
            .Where(File.Exists)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (files.Count == 0) return null;

        var bundlePath = prefix + ".research-bundle.zip";
        if (File.Exists(bundlePath)) File.Delete(bundlePath);

        using (var archive = ZipFile.Open(bundlePath, ZipArchiveMode.Create))
        {
            foreach (var file in files)
                archive.CreateEntryFromFile(file, Path.GetFileName(file), CompressionLevel.Optimal);

            var manifest = archive.CreateEntry("CTB_RESEARCH_BUNDLE_README.txt", CompressionLevel.Optimal);
            using var writer = new StreamWriter(manifest.Open(), new UTF8Encoding(false));
            writer.WriteLine("CTB Creature Bridge compact research bundle");
            writer.WriteLine($"CreatedUtc: {DateTime.UtcNow:O}");
            writer.WriteLine($"LooseDiagnostics: {files.Count}");
            writer.WriteLine("The main weight-preflight JSON and actual YDR candidates intentionally remain outside this bundle.");
            writer.WriteLine("Set CTB_KEEP_LOOSE_DIAGNOSTICS=1 before running to retain loose diagnostic files too.");
            writer.WriteLine();
            foreach (var file in files) writer.WriteLine(Path.GetFileName(file));
        }

        var keepLoose = string.Equals(
            Environment.GetEnvironmentVariable("CTB_KEEP_LOOSE_DIAGNOSTICS"),
            "1",
            StringComparison.OrdinalIgnoreCase);

        if (!keepLoose)
        {
            foreach (var file in files)
            {
                try { File.Delete(file); }
                catch (Exception ex)
                {
                    if (!quiet) Console.Error.WriteLine($"[CTB] Compact-output warning: could not delete '{file}': {ex.Message}");
                }
            }
        }

        if (!quiet)
        {
            var bytes = new FileInfo(bundlePath).Length;
            Console.Error.WriteLine();
            Console.Error.WriteLine($"[CTB] COMPACT OUTPUT: bundled {files.Count:N0} research diagnostic file(s) -> {bundlePath}");
            Console.Error.WriteLine($"[CTB] Research bundle size: {bytes / (1024.0 * 1024.0):0.00} MiB");
            Console.Error.WriteLine(keepLoose
                ? "[CTB] Loose diagnostics kept because CTB_KEEP_LOOSE_DIAGNOSTICS=1."
                : "[CTB] Loose research diagnostics removed; main preflight JSON + YDR candidates remain.");
        }

        return bundlePath;
    }

    private static void WriteOutput(string outputPath, string content, bool quiet, string label)
    {
        if (!string.IsNullOrWhiteSpace(outputPath))
        {
            var output = Path.GetFullPath(outputPath);
            var directory = Path.GetDirectoryName(output);
            if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);
            File.WriteAllText(output, content, new UTF8Encoding(false));
            if (!quiet) Console.Error.WriteLine($"{label} written: {output}");
        }
        else Console.WriteLine(content);
    }

    private static EngineHostCommand Parse(string[] args)
    {
        if (args.Length == 0) return null;
        var result = new EngineHostCommand { Command = args[0].ToLowerInvariant() };
        if (result.Command != "scan" && result.Command != "compare" && result.Command != "weight-preflight") return null;
        for (var i = 1; i < args.Length; i++)
        {
            switch (args[i].ToLowerInvariant())
            {
                case "--game": result.Game = Next(args, ref i).ToLowerInvariant(); break;
                case "--folder": result.GameFolder = Next(args, ref i); break;
                case "--rdr2-folder": result.Rdr2Folder = Next(args, ref i); break;
                case "--gta5-folder": result.Gta5Folder = Next(args, ref i); break;
                case "--creature": result.Creature = Next(args, ref i); break;
                case "--output": result.Output = Next(args, ref i); break;
                case "--token": result.AdditionalTokens.Add(Next(args, ref i)); break;
                case "--min-confidence": result.MinimumConfidence = int.Parse(Next(args, ref i)); break;
                case "--max-candidates": result.MaxCandidates = int.Parse(Next(args, ref i)); break;
                case "--no-dependencies": result.NoDependencies = true; break;
                case "--quiet": result.Quiet = true; break;
                case "-h": case "--help": case "help": return null;
                default: throw new ArgumentException($"Unknown argument: {args[i]}");
            }
        }
        if (string.IsNullOrWhiteSpace(result.Creature)) return null;
        if (result.Command == "scan" && (string.IsNullOrWhiteSpace(result.Game) || string.IsNullOrWhiteSpace(result.GameFolder))) return null;
        if ((result.Command == "compare" || result.Command == "weight-preflight") && (string.IsNullOrWhiteSpace(result.Rdr2Folder) || string.IsNullOrWhiteSpace(result.Gta5Folder))) return null;
        return result;
    }

    private static string Next(string[] args, ref int index)
    {
        index++;
        if (index >= args.Length) throw new ArgumentException("Missing value for command-line option.");
        return args[index];
    }

    private static void PrintUsage()
    {
        Console.Error.WriteLine("CTB Creature Bridge Engine Host");
        Console.Error.WriteLine("Usage:");
        Console.Error.WriteLine("  CTB-CreatureBridge.EngineHost scan --game rdr2 --folder <path> --creature deer --output rdr-deer.json");
        Console.Error.WriteLine("  CTB-CreatureBridge.EngineHost scan --game gta5 --folder <path> --creature deer --output gta-deer.json");
        Console.Error.WriteLine("  CTB-CreatureBridge.EngineHost compare --rdr2-folder <path> --gta5-folder <path> --creature deer --output deer-skeleton.json");
        Console.Error.WriteLine("  CTB-CreatureBridge.EngineHost weight-preflight --rdr2-folder <path> --gta5-folder <path> --creature deer --output deer-weights.json");
    }

    private sealed class EngineHostCommand
    {
        public string Command { get; set; }
        public string Game { get; set; }
        public string GameFolder { get; set; }
        public string Rdr2Folder { get; set; }
        public string Gta5Folder { get; set; }
        public string Creature { get; set; }
        public string Output { get; set; }
        public int MinimumConfidence { get; set; } = 45;
        public int MaxCandidates { get; set; } = 2000;
        public bool NoDependencies { get; set; }
        public bool Quiet { get; set; }
        public List<string> AdditionalTokens { get; } = new();
    }
}
