using CodeX.Games.CreatureBridge.ArchiveScanning;
using CodeX.Games.CreatureBridge.Diagnostics;
using CodeX.Games.CreatureBridge.Geometry;
using CodeX.Games.CreatureBridge.Skeleton;
using System.Text;

namespace CTB.CreatureBridge.EngineHost;

internal static class Program
{
    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        try
        {
            var command = Parse(args);
            if (command == null)
            {
                PrintUsage();
                return 2;
            }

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
            Console.Error.WriteLine($"ERROR: {ex.Message}");
            if (Environment.GetEnvironmentVariable("CTB_DEBUG") == "1")
                Console.Error.WriteLine(ex);
            return 1;
        }
    }

    private static int RunScan(EngineHostCommand command)
    {
        var scanner = new CodeXGameInstallCreatureScanner();
        var options = CreateOptions(command);

        void Log(string text)
        {
            if (!command.Quiet)
                Console.Error.WriteLine(text);
        }

        GameInstallCreatureScanResult result = command.Game switch
        {
            "rdr2" => scanner.ScanRdr2(command.GameFolder, options, Log),
            "gta5" => scanner.ScanGta5(command.GameFolder, options, Log),
            _ => throw new ArgumentException($"Unsupported game '{command.Game}'.")
        };

        var manifest = GameInstallCreatureManifest.FromResult(result, command.Creature);
        WriteOutput(command.Output, manifest.ToJson(indented: true), command.Quiet, "Manifest");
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

        WriteOutput(command.Output, manifest.ToJson(indented: true), command.Quiet, "Skeleton comparison");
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
        var report = new GoldenDeerWeightPreflight().Run(
            sourceYft,
            rdr2.Skeleton,
            gta5.Skeleton,
            compatibility);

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
            {
                Console.Error.WriteLine(
                    $"[PREFLIGHT] {geometry.Lod} M{geometry.ModelIndex} G{geometry.GeometryIndex}: " +
                    $"vertices={geometry.VertexCount:N0}, palette={geometry.BonePaletteCount}, " +
                    $"collapsed={geometry.CollapsedInfluences:N0}, dropped={geometry.DroppedInfluences:N0}, " +
                    $"unresolved={geometry.UnresolvedInfluences:N0}, errors={geometry.Errors.Count}");
            }

            if (report.Errors.Count > 0)
            {
                Console.Error.WriteLine("[PREFLIGHT] Errors (first 30):");
                foreach (var error in report.Errors.Take(30))
                    Console.Error.WriteLine("  - " + error);
            }
        }

        WriteOutput(command.Output, report.ToJson(indented: true), command.Quiet, "Weight preflight");
        return report.IsReadyForGeometryConversion ? 0 : 5;
    }

    private static (GameInstallCreatureScanResult Rdr2, GameInstallCreatureScanResult Gta5) ScanComparisonPair(EngineHostCommand command)
    {
        var scanner = new CodeXGameInstallCreatureScanner();
        var options = CreateOptions(command);
        options.LoadSeedPieceDependencies = true;

        void Log(string text)
        {
            if (!command.Quiet)
                Console.Error.WriteLine(text);
        }

        Log($"[COMPARE] Scanning RDR2 live '{command.Creature}' seed...");
        var rdr2 = scanner.ScanRdr2(command.Rdr2Folder, options, Log);
        if (rdr2.SeedFile == null)
            throw new InvalidOperationException("RDR2 live creature seed was not found.");
        if (rdr2.Skeleton == null || rdr2.Skeleton.Bones.Count == 0)
            throw new InvalidOperationException($"RDR2 seed '{rdr2.SeedFile.Path}' did not expose a usable skeleton.");

        GC.Collect();
        GC.WaitForPendingFinalizers();

        Log($"[COMPARE] Scanning GTA5 host for '{command.Creature}'...");
        var gta5 = scanner.ScanGta5(command.Gta5Folder, options, Log);
        if (gta5.SeedFile == null)
            throw new InvalidOperationException("GTA5 host creature seed was not found.");
        if (gta5.Skeleton == null || gta5.Skeleton.Bones.Count == 0)
            throw new InvalidOperationException($"GTA5 seed '{gta5.SeedFile.Path}' did not expose a usable skeleton.");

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

        foreach (var token in command.AdditionalTokens)
            options.AdditionalTokens.Add(token);
        return options;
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
        else
        {
            Console.WriteLine(content);
        }
    }

    private static EngineHostCommand Parse(string[] args)
    {
        if (args.Length == 0) return null;

        var result = new EngineHostCommand
        {
            Command = args[0].ToLowerInvariant()
        };
        if (result.Command != "scan" && result.Command != "compare" && result.Command != "weight-preflight")
            return null;

        for (var i = 1; i < args.Length; i++)
        {
            var arg = args[i];
            switch (arg.ToLowerInvariant())
            {
                case "--game":
                    result.Game = Next(args, ref i).ToLowerInvariant();
                    break;
                case "--folder":
                    result.GameFolder = Next(args, ref i);
                    break;
                case "--rdr2-folder":
                    result.Rdr2Folder = Next(args, ref i);
                    break;
                case "--gta5-folder":
                    result.Gta5Folder = Next(args, ref i);
                    break;
                case "--creature":
                    result.Creature = Next(args, ref i);
                    break;
                case "--output":
                    result.Output = Next(args, ref i);
                    break;
                case "--token":
                    result.AdditionalTokens.Add(Next(args, ref i));
                    break;
                case "--min-confidence":
                    result.MinimumConfidence = int.Parse(Next(args, ref i));
                    break;
                case "--max-candidates":
                    result.MaxCandidates = int.Parse(Next(args, ref i));
                    break;
                case "--no-dependencies":
                    result.NoDependencies = true;
                    break;
                case "--quiet":
                    result.Quiet = true;
                    break;
                case "-h":
                case "--help":
                case "help":
                    return null;
                default:
                    throw new ArgumentException($"Unknown argument: {arg}");
            }
        }

        if (string.IsNullOrWhiteSpace(result.Creature))
            return null;

        if (result.Command == "scan" &&
            (string.IsNullOrWhiteSpace(result.Game) || string.IsNullOrWhiteSpace(result.GameFolder)))
            return null;

        if ((result.Command == "compare" || result.Command == "weight-preflight") &&
            (string.IsNullOrWhiteSpace(result.Rdr2Folder) || string.IsNullOrWhiteSpace(result.Gta5Folder)))
            return null;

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
        Console.Error.WriteLine();
        Console.Error.WriteLine("Usage:");
        Console.Error.WriteLine("  CTB-CreatureBridge.EngineHost scan --game rdr2 --folder <path> --creature deer --output rdr-deer.json");
        Console.Error.WriteLine("  CTB-CreatureBridge.EngineHost scan --game gta5 --folder <path> --creature deer --output gta-deer.json");
        Console.Error.WriteLine("  CTB-CreatureBridge.EngineHost compare --rdr2-folder <path> --gta5-folder <path> --creature deer --output deer-skeleton.json");
        Console.Error.WriteLine("  CTB-CreatureBridge.EngineHost weight-preflight --rdr2-folder <path> --gta5-folder <path> --creature deer --output deer-weights.json");
        Console.Error.WriteLine();
        Console.Error.WriteLine("Options:");
        Console.Error.WriteLine("  --token <text>             Add a discovery token (repeatable)");
        Console.Error.WriteLine("  --min-confidence <n>       Minimum dependency confidence (default 45)");
        Console.Error.WriteLine("  --max-candidates <n>       Maximum ranked candidates (default 2000)");
        Console.Error.WriteLine("  --no-dependencies          Scan command only: skip seed PiecePack dependency graph");
        Console.Error.WriteLine("  --quiet                    Suppress progress logs");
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
