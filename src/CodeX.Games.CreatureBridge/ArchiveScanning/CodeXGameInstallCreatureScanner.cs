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
    public sealed class CodeXGameInstallCreatureScanner
    {
        public GameInstallCreatureScanResult ScanRdr2(string gameFolder, GameInstallCreatureScanOptions options, Action<string> log = null)
        {
            options ??= new GameInstallCreatureScanOptions();
            var game = new RDR2Game { GameFolder = NormalizeFolder(gameFolder) };
            if (!game.CheckGameFolder(game.GameFolder)) throw new DirectoryNotFoundException($"RDR2 installation was not valid: {game.GameFolder}");
            var manager = (Rpf8FileManager)game.CreateFileManager();
            return ScanInstall(manager, options, "RDR2", new Rdr2CreatureScanner().Scan, log);
        }

        public GameInstallCreatureScanResult ScanGta5(string gameFolder, GameInstallCreatureScanOptions options, Action<string> log = null)
        {
            options ??= new GameInstallCreatureScanOptions();
            var game = new GTA5Game { GameFolder = NormalizeFolder(gameFolder) };
            if (!game.CheckGameFolder(game.GameFolder)) throw new DirectoryNotFoundException($"GTA V installation was not valid: {game.GameFolder}");
            var manager = (Rpf7FileManager)game.CreateFileManager();
            return ScanInstall(manager, options, "GTA5", new Gta5CreatureScanner().Scan, log);
        }

        private static GameInstallCreatureScanResult ScanInstall<TManager>(TManager manager, GameInstallCreatureScanOptions options, string sourceGame, Func<TManager, CreatureScanRequest, CreatureBundle> scan, Action<string> log) where TManager : FileManager
        {
            if (manager == null) throw new ArgumentNullException(nameof(manager));
            if (string.IsNullOrWhiteSpace(options.CreatureId)) throw new ArgumentException("CreatureId is required.", nameof(options));

            var result = new GameInstallCreatureScanResult { Game = sourceGame, GameFolder = manager.Folder };
            var profile = CreatureSearchProfileCatalog.Resolve(options.CreatureId);
            if (profile != null)
            {
                result.Diagnostics.Add($"Search profile: {profile.Id}");
                if (!string.IsNullOrWhiteSpace(profile.SuggestedGtaHost)) result.Diagnostics.Add($"Suggested GTA host: {profile.SuggestedGtaHost}");
            }

            log?.Invoke($"[{sourceGame}] Initialising CodeX archive crypto/compression...");
            if (!manager.Init()) throw new InvalidOperationException($"CodeX could not initialise {sourceGame} archive support. Verify the game executable and installation folder.");

            var rootArchives = Directory.EnumerateFiles(manager.Folder, "*.rpf", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray();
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

            // Prefer a direct archive-index lookup for the live creature YFT. The
            // dependency scanner intentionally sees carcasses, pelts and interaction
            // assets too, so it is a poor place to decide the primary skeleton seed.
            var seed = ChooseSeedFromArchiveIndex(manager, profile, sourceGame, options.CreatureId, out var seedReason, out var directCandidates);
            if (seed != null)
            {
                log?.Invoke($"[{sourceGame}] Direct live-seed lookup matched {directCandidates.Count:N0} YFT candidate(s).");
            }
            else
            {
                // Fallback for species/profiles whose naming is not yet curated.
                seed = ChooseSeed(firstPass, profile, sourceGame, out seedReason);
            }

            if (seed == null)
            {
                result.Diagnostics.Add("No likely live creature model seed was found inside the indexed RPFs.");
                log?.Invoke($"[{sourceGame}] No live creature model seed found for '{options.CreatureId}'.");
                if (directCandidates.Count > 0)
                {
                    log?.Invoke($"[{sourceGame}] Top direct candidates (rejected/low confidence):");
                    foreach (var candidate in directCandidates.Take(5)) log?.Invoke($"[{sourceGame}]   {candidate}");
                }
                return result;
            }

            result.SeedFile = seed;
            result.Diagnostics.Add($"Seed selection: {seedReason}");
            log?.Invoke($"[{sourceGame}] Seed candidate: {seed.Path}");
            log?.Invoke($"[{sourceGame}] Seed ranking: {seedReason}");
            if (!options.LoadSeedPieceDependencies) return result;

            PiecePack piece = null;
            try { piece = manager.LoadPiecePack(seed, null, true); }
            catch (Exception ex) { result.Diagnostics.Add($"Seed PiecePack load failed: {ex.Message}"); }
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

        private static void CaptureSkeleton(GameInstallCreatureScanResult result, PiecePack piece, string sourceGame, Action<string> log)
        {
            var skeleton = piece?.Piece?.Skeleton;
            if (skeleton == null)
            {
                result.Diagnostics.Add("Loaded seed PiecePack has no root skeleton.");
                log?.Invoke($"[{sourceGame}] Seed loaded, but no root skeleton was exposed by CodeX.");
                return;
            }

            if (skeleton is Rsc8Skeleton rdrSkeleton) result.Skeleton = Rdr2SkeletonAdapter.ToIR(rdrSkeleton, $"{result.SeedFile?.Name ?? "RDR2 creature"} skeleton");
            else if (skeleton is Rsc7Skeleton gtaSkeleton) result.Skeleton = Gta5SkeletonAdapter.ToIR(gtaSkeleton, $"{result.SeedFile?.Name ?? "GTA5 creature"} skeleton");
            else
            {
                result.Diagnostics.Add($"Unsupported seed skeleton runtime type: {skeleton.GetType().FullName}");
                log?.Invoke($"[{sourceGame}] Unsupported skeleton type: {skeleton.GetType().FullName}");
                return;
            }
            result.Diagnostics.Add($"Captured root skeleton with {result.Skeleton?.Bones.Count ?? 0} bones.");
            log?.Invoke($"[{sourceGame}] Captured root skeleton: {result.Skeleton?.Bones.Count ?? 0:N0} bones.");
        }

        private static CreatureScanRequest BuildRequest(GameInstallCreatureScanOptions options, string sourceGame, CreatureSearchProfile profile)
        {
            var request = new CreatureScanRequest { SourceGame = sourceGame, CreatureId = options.CreatureId, MinimumConfidence = options.MinimumConfidence, MaxCandidates = options.MaxCandidates };
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (profile != null) foreach (var token in profile.GetTokens(sourceGame)) if (seen.Add(token)) request.AdditionalTokens.Add(token);
            foreach (var token in options.AdditionalTokens) if (!string.IsNullOrWhiteSpace(token) && seen.Add(token)) request.AdditionalTokens.Add(token);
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

        private static GameArchiveFileInfo ChooseSeedFromArchiveIndex(FileManager manager, CreatureSearchProfile profile, string sourceGame, string creatureId, out string reason, out List<string> diagnostics)
        {
            reason = "No direct archive candidate.";
            diagnostics = new List<string>();
            if (manager?.EntryDict == null || manager.EntryDict.Count == 0) return null;

            var seedTokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (profile != null)
            {
                foreach (var token in profile.GetSeedTokens(sourceGame)) if (!string.IsNullOrWhiteSpace(token)) seedTokens.Add(token.Trim().ToLowerInvariant());
            }
            if (!string.IsNullOrWhiteSpace(creatureId)) seedTokens.Add(creatureId.Trim().ToLowerInvariant());

            var rejectTokens = profile?.SeedRejectTokens?.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim().ToLowerInvariant()).ToArray() ?? Array.Empty<string>();
            var gtaHost = profile?.SuggestedGtaHost?.Trim().ToLowerInvariant();

            var ranked = manager.EntryDict.Values
                .OfType<GameArchiveFileInfo>()
                .Where(file =>
                {
                    var name = file.Name ?? Path.GetFileName(file.Path ?? string.Empty);
                    return !string.IsNullOrWhiteSpace(name) && name.EndsWith(".yft", StringComparison.OrdinalIgnoreCase);
                })
                .Select(file =>
                {
                    var path = file.PathLower ?? file.Path?.ToLowerInvariant() ?? string.Empty;
                    var name = (file.Name ?? Path.GetFileName(path) ?? string.Empty).ToLowerInvariant();
                    var stem = Path.GetFileNameWithoutExtension(name);
                    var rejected = rejectTokens.Any(t => path.Contains(t, StringComparison.OrdinalIgnoreCase));
                    var tokenHits = seedTokens.Count(t => path.Contains(t, StringComparison.OrdinalIgnoreCase));
                    var exactSeedStem = seedTokens.Any(t => stem.Equals(Path.GetFileNameWithoutExtension(t), StringComparison.OrdinalIgnoreCase));
                    var livePedPrefix = stem.StartsWith("a_c_", StringComparison.OrdinalIgnoreCase);
                    var exactGtaHost = !string.IsNullOrWhiteSpace(gtaHost) && stem.Equals(gtaHost, StringComparison.OrdinalIgnoreCase);
                    var gtaHostVariant = !string.IsNullOrWhiteSpace(gtaHost) && stem.StartsWith(gtaHost + "_", StringComparison.OrdinalIgnoreCase);
                    var creatureFolderHint = path.Contains("animal", StringComparison.OrdinalIgnoreCase) || path.Contains("ped", StringComparison.OrdinalIgnoreCase) || path.Contains("character", StringComparison.OrdinalIgnoreCase);
                    return new { File = file, Path = path, Stem = stem, Rejected = rejected, TokenHits = tokenHits, ExactSeedStem = exactSeedStem, LivePedPrefix = livePedPrefix, ExactGtaHost = exactGtaHost, GtaHostVariant = gtaHostVariant, CreatureFolderHint = creatureFolderHint };
                })
                .Where(x => x.TokenHits > 0 || x.ExactGtaHost || x.GtaHostVariant || x.ExactSeedStem)
                .OrderBy(x => x.Rejected ? 1 : 0)
                .ThenByDescending(x => x.ExactSeedStem)
                .ThenByDescending(x => sourceGame.Equals("GTA5", StringComparison.OrdinalIgnoreCase) && x.ExactGtaHost)
                .ThenByDescending(x => sourceGame.Equals("GTA5", StringComparison.OrdinalIgnoreCase) && x.GtaHostVariant)
                .ThenByDescending(x => x.LivePedPrefix)
                .ThenByDescending(x => x.TokenHits)
                .ThenByDescending(x => x.CreatureFolderHint)
                .ThenBy(x => x.Path.Length)
                .ThenBy(x => x.Path, StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (var x in ranked.Take(10)) diagnostics.Add($"{x.File.Path} | rejected={x.Rejected} exact={x.ExactSeedStem} live={x.LivePedPrefix} tokenHits={x.TokenHits}");
            var winner = ranked.FirstOrDefault(x => !x.Rejected);
            if (winner == null) return null;

            reason = $"direct-index, live={(winner.LivePedPrefix ? "yes" : "no")}, exact-seed={(winner.ExactSeedStem ? "yes" : "no")}, seed-token-hits={winner.TokenHits}, exact-gta-host={(winner.ExactGtaHost ? "yes" : "no")}, host-variant={(winner.GtaHostVariant ? "yes" : "no")}";
            return winner.File;
        }

        private static GameArchiveFileInfo ChooseSeed(CreatureBundle bundle, CreatureSearchProfile profile, string sourceGame, out string reason)
        {
            reason = "No candidate.";
            if (bundle?.Dependencies == null) return null;
            var preferredTokens = profile?.GetSeedTokens(sourceGame).Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.ToLowerInvariant()).ToArray() ?? Array.Empty<string>();
            var rejectTokens = profile?.SeedRejectTokens?.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.ToLowerInvariant()).ToArray() ?? Array.Empty<string>();
            var gtaHost = profile?.SuggestedGtaHost?.ToLowerInvariant();

            var ranked = bundle.Dependencies
                .Where(x => x.File != null && (x.Kind == CreatureAssetKind.Fragment || x.Kind == CreatureAssetKind.DrawableDictionary || x.Kind == CreatureAssetKind.Drawable))
                .Select(x =>
                {
                    var path = x.File.PathLower ?? x.File.Path?.ToLowerInvariant() ?? string.Empty;
                    var name = (x.File.Name ?? Path.GetFileName(path) ?? string.Empty).ToLowerInvariant();
                    var stem = Path.GetFileNameWithoutExtension(name);
                    return new
                    {
                        Dependency = x,
                        Rejected = rejectTokens.Any(t => path.Contains(t, StringComparison.OrdinalIgnoreCase)),
                        PreferredTokenHits = preferredTokens.Count(t => path.Contains(t, StringComparison.OrdinalIgnoreCase)),
                        LivePedPrefix = stem.StartsWith("a_c_", StringComparison.OrdinalIgnoreCase),
                        ExactGtaHost = !string.IsNullOrWhiteSpace(gtaHost) && stem.Equals(gtaHost, StringComparison.OrdinalIgnoreCase),
                        GtaHostVariant = !string.IsNullOrWhiteSpace(gtaHost) && stem.StartsWith(gtaHost + "_", StringComparison.OrdinalIgnoreCase),
                    };
                })
                .OrderBy(x => x.Rejected ? 1 : 0)
                .ThenByDescending(x => sourceGame.Equals("GTA5", StringComparison.OrdinalIgnoreCase) && x.ExactGtaHost)
                .ThenByDescending(x => sourceGame.Equals("GTA5", StringComparison.OrdinalIgnoreCase) && x.GtaHostVariant)
                .ThenByDescending(x => x.LivePedPrefix)
                .ThenByDescending(x => x.PreferredTokenHits)
                .ThenBy(x => x.Dependency.Kind == CreatureAssetKind.Fragment ? 0 : x.Dependency.Kind == CreatureAssetKind.DrawableDictionary ? 1 : 2)
                .ThenByDescending(x => x.Dependency.Confidence)
                .ThenBy(x => x.Dependency.File.Path, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var winner = ranked.FirstOrDefault();
            if (winner == null) return null;
            reason = $"live={(winner.LivePedPrefix ? "yes" : "no")}, rejected={(winner.Rejected ? "yes" : "no")}, seed-token-hits={winner.PreferredTokenHits}, exact-gta-host={(winner.ExactGtaHost ? "yes" : "no")}, host-variant={(winner.GtaHostVariant ? "yes" : "no")}, kind={winner.Dependency.Kind}, confidence={winner.Dependency.Confidence}";
            return winner.Dependency.File;
        }

        private static string NormalizeFolder(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return value;
            return Path.GetFullPath(value.Trim().TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        }
    }
}
