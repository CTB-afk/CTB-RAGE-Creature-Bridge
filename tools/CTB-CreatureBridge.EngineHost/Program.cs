using CodeX.Games.CreatureBridge.ArchiveScanning;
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

            var scanner = new CodeXGameInstallCreatureScanner();
            var options = new GameInstallCreatureScanOptions
            {
                CreatureId = command.Creature,
                MinimumConfidence = command.MinimumConfidence,
                MaxCandidates = command.MaxCandidates,
                LoadSeedPieceDependencies = !command.NoDependencies,
            };

            foreach (var token in command.AdditionalTokens)
                options.AdditionalTokens.Add(token);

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
            var json = manifest.ToJson(indented: true);

            if (!string.IsNullOrWhiteSpace(command.Output))
            {
                var output = Path.GetFullPath(command.Output);
                Directory.CreateDirectory(Path.GetDirectoryName(output)!);
                File.WriteAllText(output, json, new UTF8Encoding(false));
                if (!command.Quiet) Console.Error.WriteLine($"Manifest written: {output}");
            }
            else
            {
                Console.WriteLine(json);
            }

            return result.SeedFile == null ? 3 : 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"ERROR: {ex.Message}");
            if (Environment.GetEnvironmentVariable("CTB_DEBUG") == "1")
                Console.Error.WriteLine(ex);
            return 1;
        }
    }

    private static EngineHostCommand Parse(string[] args)
    {
        if (args.Length == 0) return null;

        var result = new EngineHostCommand();
        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            switch (arg.ToLowerInvariant())
            {
                case "scan":
                    break;
                case "--game":
                    result.Game = Next(args, ref i).ToLowerInvariant();
                    break;
                case "--folder":
                    result.GameFolder = Next(args, ref i);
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

        if (string.IsNullOrWhiteSpace(result.Game) ||
            string.IsNullOrWhiteSpace(result.GameFolder) ||
            string.IsNullOrWhiteSpace(result.Creature))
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
        Console.Error.WriteLine();
        Console.Error.WriteLine("Options:");
        Console.Error.WriteLine("  --token <text>             Add a discovery token (repeatable)");
        Console.Error.WriteLine("  --min-confidence <n>       Minimum dependency confidence (default 45)");
        Console.Error.WriteLine("  --max-candidates <n>       Maximum ranked candidates (default 2000)");
        Console.Error.WriteLine("  --no-dependencies          Do not load the seed PiecePack dependency graph");
        Console.Error.WriteLine("  --quiet                    Suppress progress logs");
    }

    private sealed class EngineHostCommand
    {
        public string Game { get; set; }
        public string GameFolder { get; set; }
        public string Creature { get; set; }
        public string Output { get; set; }
        public int MinimumConfidence { get; set; } = 45;
        public int MaxCandidates { get; set; } = 2000;
        public bool NoDependencies { get; set; }
        public bool Quiet { get; set; }
        public List<string> AdditionalTokens { get; } = new();
    }
}
