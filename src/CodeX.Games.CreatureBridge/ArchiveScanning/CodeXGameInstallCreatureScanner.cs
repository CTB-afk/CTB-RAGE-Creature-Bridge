using CodeX.Core.Engine;
using CodeX.Games.CreatureBridge.Adapters;
using CodeX.Games.CreatureBridge.IR;
using CodeX.Games.CreatureBridge.Scanning;
using CodeX.Games.GTA5;
using CodeX.Games.GTA5.RPF7;
using CodeX.Games.GTA5.RSC7;
using CodeX.Games.RDR2;
using CodeX.Games.RDR2.RPF8;
using CodeX.Games.RDR2.RSC8;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CodeX.Games.CreatureBridge.ArchiveScanning
{
    /// <summary>
    /// Opens a real installed game with CodeX's native RPF7/RPF8 readers, builds a
    /// lightweight archive entry index, then runs the creature dependency scanner.
    /// This is the bridge used by the Windows tester once the CodeX engine is hosted.
    /// </summary>
    public sealed class CodeXGameInstallCreatureScanner
    {
        public GameInstallCreatureScanResult ScanRdr2(
            string gameFolder,
            GameInstallCreatureScanOptions options,
            Action<string> log = null)
        {
            options ??= new GameInstallCreatureScanOptions();
            var game = new RDR2Game { GameFolder = NormalizeFolder(gameFolder) };
            if (!game.CheckGameFolder(game.GameFolder))
                throw new DirectoryNotFoundException($"RDR2 installation was not valid: {game.GameFolder}");

            var manager = (Rpf8FileManager)game.CreateFileManager();
            return ScanInstall(manager, options, "RDR2", new Rdr2CreatureScanner().Scan, log);
        }

        public GameInstallCreatureScanResult ScanGta5(
            string gameFolder,
            GameInstallCreatureScanOptions options,
            Action<string> log = null)
        {
            options ??= new GameInstallCreatureScanOptions();
            var game = new GTA5Game { GameFolder = NormalizeFolder(gameFolder) };
            if (!game.CheckGameFolder(game.GameFolder))
                throw new DirectoryNotFoundException($"GTA V installation was not valid: {game.GameFolder}");

            var manager = (Rpf7FileManager)game.CreateFileManager();
            return ScanInstall(manager, options, "GTA5", new Gta5CreatureScanner().Scan, log);
        }

        private static GameInstallCreatureScanResult ScanInstall<TManager>(
            TManager manager,
            GameInstallCreatureScanOptions options,
            string sourceGame,
            Func<TManager, CreatureScanRequest, CreatureBundle> scan,
            Action<string> log)
            where TManager : FileManager
        {
            if (manager == null) throw new ArgumentNullException(nameof(manager));
            if (string.IsNullOrWhiteSpace(options.CreatureId))
                throw new ArgumentException("CreatureId is required.", nameof(options));

            var result = new GameInstallCreatureScanResult
            {
                Game = sourceGame,
                GameFolder = manager.Folder,
            };

            var profile = CreatureSearchProfileCatalog.Resolve(options.CreatureId);
            if (profile != null)
            {
                result.Diagnostics.Add($"Search profile: {profile.Id}");
                if (!string.IsNullOrWhiteSpace(profile.SuggestedGtaHost))
                    result.Diagnostics.Add($"Suggested GTA host: {profile.SuggestedGtaHost}");
            }

            log?.Invoke($"[{sourceGame}] Initialising CodeX archive crypto/compression...");
            if (!manager.Init())
                throw new InvalidOperationException($"CodeX could not initialise {sourceGame} archive support. Verify the game executable and installation folder.");

            var rootArchives = Directory
                .EnumerateFiles(manager.Folder, "*.rpf", SearchOption.AllDirectories)
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            result.RootArchiveCount = rootArchives.Length;
            log?.Invoke($"[{sourceGame}] Found {rootArchives.Length:N0} physical RPF archives. Indexing...");

            manager.Clear();
            manager.InitArchives(rootArchives);
            BuildEntryIndex(manager);

            result.ArchiveCount = manager.AllArchives?.Count ?? 0;
            result.IndexedEntryCount = manager.EntryDict?.Count ?? 0;
            log?.Invoke($"[{sourceGame}] Indexed {result.IndexedEntryCount:N0} files across {result.ArchiveCount:N0} archives.");

            var request = BuildRequest(options, sourceGame, profile);
            var firstPass = scan(manager, request);
            result.Bundle = firstPass;

            var seed = ChooseSeed(firstPass, profile, sourceGame, out var seedReason);
            if (seed == null)
            {
                result.Diagnostics.Add("No likely creature model seed was found inside the indexed RPFs.");
                log?.Invoke($"[{sourceGame}] No creature model seed found for '{options.CreatureId}'.");
                return result;
            }

            result.SeedFile = seed;
            result.Diagnostics.Add($"Seed selection: {seedReason}");
            log?.Invoke($"[{sourceGame}] Seed candidate: {seed.Path}");
            log?.Invoke($"[{sourceGame}] Seed ranking: {seedReason}");

            if (!options.LoadSeedPieceDependencies)
                return result;

            PiecePack piece = null;
            try
            {
                piece = manager.LoadPiecePack(seed, null, true);
            }
            catch (Exception ex)
            {
                result.Diagnostics.Add($"Seed PiecePack load failed: {ex.Message}");
            }

            if (piece == null)
            {
                result.Diagnostics.Add("Seed was found but CodeX could not load it as a PiecePack; keeping first-pass dependency results.");
                return result;
            }

            CaptureSkeleton(result, piece, sourceGame, log);

            request = BuildRequest(options, sourceGame, profile);
            request.SeedFile = seed;
            request.SeedPiecePack = piece;
            result.Bundle = scan(manager, request);
            log?.Invoke($"[{sourceGame}] Creature bundle contains {result.Bundle?.Dependencies?.Count ?? 0:N0} ranked dependencies.");
            return result;
        }

        private static void CaptureSkeleton(
            GameInstallCreatureScanResult result,
            PiecePack piece,
            string sourceGame,
            Action<string> log)
        {
            var skeleton = piece?.Piece?.Skeleton;
            if (skeleton == null)
            {
                result.Diagnostics.Add("Loaded seed PiecePack has no root skeleton.");
                log?.Invoke($"[{sourceGame}] Seed loaded, but no root skeleton was exposed by CodeX.");
                return;
            }

            if (skeleton is Rsc8Skeleton rdrSkeleton)
            {
                result.Skeleton = Rdr2SkeletonAdapter.ToIR(rdrSkeleton, $"{result.SeedFile?.Name ?? "RDR2 creature"} skeleton");
            }
            else if (skeleton is Rsc7Skeleton gtaSkeleton)
            {
                result.Skeleton = Gta5SkeletonAdapter.ToIR(gtaSkeleton, $"{result.SeedFile?.Name ?? "GTA5 creature"} skeleton");
            }
            else
            {
                result.Diagnostics.Add($"Unsupported seed skeleton runtime type: {skeleton.GetType().FullName}");
                log?.Invoke($"[{sourceGame}] Unsupported skeleton type: {skeleton.GetType().FullName}");
                return;
            }

            result.Diagnostics.Add($"Captured root skeleton with {result.Skeleton?.Bones.Count ?? 0} bones.");
            log?.Invoke($"[{sourceGame}] Captured root skeleton: {result.Skeleton?.Bones.Count ?? 0:N0} bones.");
        }

        private static CreatureScanRequest BuildRequest(
            GameInstallCreatureScanOptions options,
            string sourceGame,
            CreatureSearchProfile profile)
        {
            var request = new CreatureScanRequest
            {
                SourceGame = sourceGame,
                CreatureId = options.CreatureId,
                MinimumConfidence = options.MinimumConfidence,
                MaxCandidates = options.MaxCandidates,
            };

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (profile != null)
            {
                foreach (var token in profile.GetTokens(sourceGame))
                {
                    if (seen.Add(token)) request.AdditionalTokens.Add(token);
                }
            }

            foreach (var token in options.AdditionalTokens)
            {
                if (!string.IsNullOrWhiteSpace(token) && seen.Add(token))
                    request.AdditionalTokens.Add(token);
            }

            return request;
        }

        private static void BuildEntryIndex(FileManager manager)
        {
            manager.EntryDict.Clear();
            if (manager.AllArchives == null) return;

            foreach (var archive in manager.AllArchives)
            {
                if (archive?.AllEntries == null) continue;
                foreach (var entry in archive.AllEntries)
                {
                    if (entry is not GameArchiveFileInfo file) continue;
                    if (string.IsNullOrWhiteSpace(file.PathLower)) continue;
                    manager.EntryDict[file.PathLower] = file;
                }
            }
        }

        private static GameArchiveFileInfo ChooseSeed(
            CreatureBundle bundle,
            CreatureSearchProfile profile,
            string sourceGame,
            out string reason)
        {
            reason = "No candidate.";
            if (bundle?.Dependencies == null) return null;

            var preferredTokens = profile?.GetSeedTokens(sourceGame)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.ToLowerInvariant())
                .ToArray() ?? Array.Empty<string>();

            var rejectTokens = profile?.SeedRejectTokens
                ?.Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.ToLowerInvariant())
                .ToArray() ?? Array.Empty<string>();

            var gtaHost = profile?.SuggestedGtaHost?.ToLowerInvariant();

            var ranked = bundle.Dependencies
                .Where(x => x.File != null &&
                    (x.Kind == CreatureAssetKind.Fragment ||
                     x.Kind == CreatureAssetKind.DrawableDictionary ||
                     x.Kind == CreatureAssetKind.Drawable))
                .Select(x =>
                {
                    var path = x.File.PathLower ?? x.File.Path?.ToLowerInvariant() ?? string.Empty;
                    var name = (x.File.Name ?? Path.GetFileName(path) ?? string.Empty).ToLowerInvariant();
                    var stem = Path.GetFileNameWithoutExtension(name);
                    var rejected = rejectTokens.Any(t => path.Contains(t, StringComparison.OrdinalIgnoreCase));
                    var tokenHits = preferredTokens.Count(t => path.Contains(t, StringComparison.OrdinalIgnoreCase));
                    var livePedPrefix = stem.StartsWith("a_c_", StringComparison.OrdinalIgnoreCase);
                    var exactGtaHost = !string.IsNullOrWhiteSpace(gtaHost) && stem.Equals(gtaHost, StringComparison.OrdinalIgnoreCase);
                    var gtaHostVariant = !string.IsNullOrWhiteSpace(gtaHost) && stem.StartsWith(gtaHost + "_", StringComparison.OrdinalIgnoreCase);

                    return new
                    {
                        Dependency = x,
                        Rejected = rejected,
                        PreferredTokenHits = tokenHits,
                        LivePedPrefix = livePedPrefix,
                        ExactGtaHost = exactGtaHost,
                        GtaHostVariant = gtaHostVariant,
                    };
                })
                // A carcass/pelt/skin model is useful as a dependency but must never
                // beat an available live creature model as the primary skeleton seed.
                .OrderBy(x => x.Rejected ? 1 : 0)
                // GTA gets the canonical requested host first, then named variants.
                .ThenByDescending(x => sourceGame.Equals("GTA5", StringComparison.OrdinalIgnoreCase) && x.ExactGtaHost)
                .ThenByDescending(x => sourceGame.Equals("GTA5", StringComparison.OrdinalIgnoreCase) && x.GtaHostVariant)
                // RDR/GTA live peds conventionally use the a_c_* stem; this cleanly
                // separates them from p_* carcass/prop fragments when both match deer.
                .ThenByDescending(x => x.LivePedPrefix)
                .ThenByDescending(x => x.PreferredTokenHits)
                .ThenBy(x => x.Dependency.Kind == CreatureAssetKind.Fragment ? 0 : x.Dependency.Kind == CreatureAssetKind.DrawableDictionary ? 1 : 2)
                .ThenByDescending(x => x.Dependency.Confidence)
                .ThenBy(x => x.Dependency.File.Path, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var winner = ranked.FirstOrDefault();
            if (winner == null) return null;

            reason = $"live={(winner.LivePedPrefix ? "yes" : "no")}, rejected={(winner.Rejected ? "yes" : "no")}, " +
                     $"seed-token-hits={winner.PreferredTokenHits}, exact-gta-host={(winner.ExactGtaHost ? "yes" : "no")}, " +
                     $"host-variant={(winner.GtaHostVariant ? "yes" : "no")}, kind={winner.Dependency.Kind}, confidence={winner.Dependency.Confidence}";
            return winner.Dependency.File;
        }

        private static string NormalizeFolder(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return value;
            return Path.GetFullPath(value.Trim().TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        }
    }
}
