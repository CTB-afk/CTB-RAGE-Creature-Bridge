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
            if (!game.CheckGameFolder(game.GameFolder))
                throw new DirectoryNotFoundException($"RDR2 installation was not valid: {game.GameFolder}");

            var manager = (Rpf8FileManager)game.CreateFileManager();
            return ScanInstall(manager, options, "RDR2", new Rdr2CreatureScanner().Scan, log);
        }

        public GameInstallCreatureScanResult ScanGta5(string gameFolder, GameInstallCreatureScanOptions options, Action<string> log = null)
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

            var rankedSeeds = RankSeedsFromArchiveIndex(manager, profile, sourceGame, options.CreatureId, out var directDiagnostics);
            log?.Invoke($"[{sourceGame}] Direct seed lookup matched {rankedSeeds.Count:N0} YFT candidate(s).");
            foreach (var line in directDiagnostics.Take(8))
                log?.Invoke($"[{sourceGame}] Candidate rank: {line}");

            GameArchiveFileInfo seed = null;
            PiecePack piece = null;
            SkeletonIR skeleton = null;
            string seedReason = null;

            if (options.LoadSeedPieceDependencies)
            {
                foreach (var candidate in rankedSeeds.Take(30))
                {
                    PiecePack candidatePiece;
                    try
                    {
                        candidatePiece = manager.LoadPiecePack(candidate.File, null, true);
                    }
                    catch (Exception ex)
                    {
                        log?.Invoke($"[{sourceGame}] Candidate load failed: {candidate.File.Path} | {ex.Message}");
                        continue;
                    }

                    if (candidatePiece == null)
                    {
                        log?.Invoke($"[{sourceGame}] Candidate load returned null: {candidate.File.Path}");
                        continue;
                    }

                    if (!TryExtractSkeleton(candidatePiece, sourceGame, candidate.File, out var candidateSkeleton, out var skeletonReason))
                    {
                        log?.Invoke($"[{sourceGame}] Candidate has no usable skeleton: {candidate.File.Path} | {skeletonReason}");
                        continue;
                    }

                    seed = candidate.File;
                    piece = candidatePiece;
                    skeleton = candidateSkeleton;
                    seedReason = candidate.Reason + ", skeleton=yes";
                    break;
                }
            }
            else if (rankedSeeds.Count > 0)
            {
                seed = rankedSeeds[0].File;
                seedReason = rankedSeeds[0].Reason;
            }

            // Generic dependency fallback for creatures not yet represented by a curated profile.
            if (seed == null)
            {
                var fallback = ChooseSeed(firstPass, profile, sourceGame, out var fallbackReason);
                if (fallback != null)
                {
                    if (!options.LoadSeedPieceDependencies)
                    {
                        seed = fallback;
                        seedReason = fallbackReason;
                    }
                    else
                    {
                        try
                        {
                            var fallbackPiece = manager.LoadPiecePack(fallback, null, true);
                            if (fallbackPiece != null &&
                                TryExtractSkeleton(fallbackPiece, sourceGame, fallback, out var fallbackSkeleton, out var fallbackSkeletonReason))
                            {
                                seed = fallback;
                                piece = fallbackPiece;
                                skeleton = fallbackSkeleton;
                                seedReason = fallbackReason + ", fallback-skeleton=yes";
                            }
                            else
                            {
                                log?.Invoke($"[{sourceGame}] Fallback candidate had no usable skeleton: {fallback.Path} | {fallbackSkeletonReason}");
                            }
                        }
                        catch (Exception ex)
                        {
                            log?.Invoke($"[{sourceGame}] Fallback candidate load failed: {fallback.Path} | {ex.Message}");
                        }
                    }
                }
            }

            if (seed == null)
            {
                result.Diagnostics.Add("No likely creature YFT with a usable skeleton was found inside the indexed RPFs.");
                log?.Invoke($"[{sourceGame}] No creature model with usable skeleton found for '{options.CreatureId}'.");
                return result;
            }

            result.SeedFile = seed;
            result.Diagnostics.Add($"Seed selection: {seedReason}");
            log?.Invoke($"[{sourceGame}] Seed candidate: {seed.Path}");
            log?.Invoke($"[{sourceGame}] Seed ranking: {seedReason}");

            if (!options.LoadSeedPieceDependencies)
                return result;

            result.Skeleton = skeleton;
            if (skeleton != null)
            {
                result.Diagnostics.Add($"Captured root skeleton with {skeleton.Bones.Count} bones.");
                log?.Invoke($"[{sourceGame}] Captured root skeleton: {skeleton.Bones.Count:N0} bones.");
            }

            request = BuildRequest(options, sourceGame, profile);
            request.SeedFile = seed;
            request.SeedPiecePack = piece;
            result.Bundle = scan(manager, request);
            log?.Invoke($"[{sourceGame}] Creature bundle contains {result.Bundle?.Dependencies?.Count ?? 0:N0} ranked dependencies.");
            return result;
        }

        private static bool TryExtractSkeleton(
            PiecePack piece,
            string sourceGame,
            GameArchiveFileInfo seedFile,
            out SkeletonIR skeleton,
            out string reason)
        {
            skeleton = null;
            reason = "no skeleton object";

            Skeleton rawSkeleton = piece?.Piece?.Skeleton;

            // Explicit fragment fallbacks. CodeX normally propagates these to Piece.Skeleton,
            // but reading the fragment directly makes the probe resilient across game builds.
            if (rawSkeleton == null &&
                sourceGame.Equals("GTA5", StringComparison.OrdinalIgnoreCase) &&
                piece is CodeX.Games.GTA5.Files.YftFile gtaYft)
            {
                rawSkeleton = gtaYft.Fragment?.Drawable.Item?.Skeleton;

                if (rawSkeleton == null)
                {
                    var drawables = gtaYft.Fragment?.DrawableArray.Items;
                    if (drawables != null)
                    {
                        foreach (var drawable in drawables)
                        {
                            if (drawable?.Skeleton != null)
                            {
                                rawSkeleton = drawable.Skeleton;
                                break;
                            }
                        }
                    }
                }

                if (rawSkeleton == null)
                    rawSkeleton = gtaYft.Fragment?.DrawableCloth.Item?.Skeleton;
            }

            if (rawSkeleton == null &&
                sourceGame.Equals("RDR2", StringComparison.OrdinalIgnoreCase) &&
                piece is CodeX.Games.RDR2.Files.YftFile rdrYft)
            {
                rawSkeleton = rdrYft.Fragment?.Drawable.Item?.Skeleton;
            }

            if (rawSkeleton is Rsc8Skeleton rdrSkeleton)
            {
                skeleton = Rdr2SkeletonAdapter.ToIR(rdrSkeleton, $"{seedFile?.Name ?? "RDR2 creature"} skeleton");
                reason = $"RSC8 skeleton ({skeleton?.Bones.Count ?? 0} bones)";
                return skeleton != null && skeleton.Bones.Count > 0;
            }

            if (rawSkeleton is Rsc7Skeleton gtaSkeleton)
            {
                skeleton = Gta5SkeletonAdapter.ToIR(gtaSkeleton, $"{seedFile?.Name ?? "GTA5 creature"} skeleton");
                reason = $"RSC7 skeleton ({skeleton?.Bones.Count ?? 0} bones)";
                return skeleton != null && skeleton.Bones.Count > 0;
            }

            if (rawSkeleton != null)
                reason = $"unsupported skeleton runtime type {rawSkeleton.GetType().FullName}";

            return false;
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
                    if (seen.Add(token)) request.AdditionalTokens.Add(token);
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

        private static List<SeedCandidate> RankSeedsFromArchiveIndex(
            FileManager manager,
            CreatureSearchProfile profile,
            string sourceGame,
            string creatureId,
            out List<string> diagnostics)
        {
            diagnostics = new List<string>();
            if (manager?.EntryDict == null || manager.EntryDict.Count == 0)
                return new List<SeedCandidate>();

            var seedTokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (profile != null)
            {
                foreach (var token in profile.GetSeedTokens(sourceGame))
                    if (!string.IsNullOrWhiteSpace(token)) seedTokens.Add(token.Trim().ToLowerInvariant());
            }
            if (!string.IsNullOrWhiteSpace(creatureId))
                seedTokens.Add(creatureId.Trim().ToLowerInvariant());

            var preferredNames = profile?.GetPreferredSeedNames(sourceGame)
                ?.Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => Path.GetFileNameWithoutExtension(x.Trim().ToLowerInvariant()))
                .ToArray() ?? Array.Empty<string>();

            var preferredOrder = preferredNames
                .Select((name, index) => new { name, index })
                .ToDictionary(x => x.name, x => x.index, StringComparer.OrdinalIgnoreCase);

            var rejectTokens = profile?.SeedRejectTokens
                ?.Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim().ToLowerInvariant())
                .ToArray() ?? Array.Empty<string>();

            var gtaHost = profile?.SuggestedGtaHost?.Trim().ToLowerInvariant();

            var ranked = manager.EntryDict.Values
                .OfType<GameArchiveFileInfo>()
                .Where(file =>
                {
                    var name = file.Name ?? Path.GetFileName(file.Path ?? string.Empty);
                    return !string.IsNullOrWhiteSpace(name) &&
                           name.EndsWith(".yft", StringComparison.OrdinalIgnoreCase);
                })
                .Select(file =>
                {
                    var path = file.PathLower ?? file.Path?.ToLowerInvariant() ?? string.Empty;
                    var name = (file.Name ?? Path.GetFileName(path) ?? string.Empty).ToLowerInvariant();
                    var stem = Path.GetFileNameWithoutExtension(name);
                    var rejected = rejectTokens.Any(t => path.Contains(t, StringComparison.OrdinalIgnoreCase));
                    var tokenHits = seedTokens.Count(t => TokenMatches(path, stem, t));
                    var livePedPrefix = stem.StartsWith("a_c_", StringComparison.OrdinalIgnoreCase);
                    var exactGtaHost = !string.IsNullOrWhiteSpace(gtaHost) && stem.Equals(gtaHost, StringComparison.OrdinalIgnoreCase);
                    var gtaHostVariant = !string.IsNullOrWhiteSpace(gtaHost) && stem.StartsWith(gtaHost + "_", StringComparison.OrdinalIgnoreCase);
                    var preferredIndex = preferredOrder.TryGetValue(stem, out var pi) ? pi : int.MaxValue;
                    var creatureFolderHint = path.Contains("animal", StringComparison.OrdinalIgnoreCase) ||
                                             path.Contains("ped", StringComparison.OrdinalIgnoreCase) ||
                                             path.Contains("character", StringComparison.OrdinalIgnoreCase) ||
                                             path.Contains("metaped", StringComparison.OrdinalIgnoreCase);

                    return new SeedCandidate
                    {
                        File = file,
                        Path = path,
                        Stem = stem,
                        Rejected = rejected,
                        TokenHits = tokenHits,
                        LivePedPrefix = livePedPrefix,
                        ExactGtaHost = exactGtaHost,
                        GtaHostVariant = gtaHostVariant,
                        PreferredIndex = preferredIndex,
                        CreatureFolderHint = creatureFolderHint,
                    };
                })
                .Where(x => x.TokenHits > 0 || x.ExactGtaHost || x.GtaHostVariant || x.PreferredIndex != int.MaxValue)
                .Where(x => !x.Rejected)
                .OrderBy(x => x.PreferredIndex)
                .ThenByDescending(x => sourceGame.Equals("GTA5", StringComparison.OrdinalIgnoreCase) && x.GtaHostVariant)
                .ThenByDescending(x => sourceGame.Equals("GTA5", StringComparison.OrdinalIgnoreCase) && x.ExactGtaHost)
                .ThenByDescending(x => x.LivePedPrefix)
                .ThenByDescending(x => x.TokenHits)
                .ThenByDescending(x => x.CreatureFolderHint)
                .ThenBy(x => x.Path.Length)
                .ThenBy(x => x.Path, StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (var x in ranked)
            {
                x.Reason =
                    $"direct-index, preferred={(x.PreferredIndex == int.MaxValue ? "no" : x.PreferredIndex.ToString())}, " +
                    $"live-prefix={(x.LivePedPrefix ? "yes" : "no")}, seed-token-hits={x.TokenHits}, " +
                    $"exact-gta-host={(x.ExactGtaHost ? "yes" : "no")}, host-variant={(x.GtaHostVariant ? "yes" : "no")}";
            }

            foreach (var x in ranked.Take(12))
                diagnostics.Add($"{x.File.Path} | {x.Reason}");

            return ranked;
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
                    return new
                    {
                        Dependency = x,
                        Rejected = rejectTokens.Any(t => path.Contains(t, StringComparison.OrdinalIgnoreCase)),
                        PreferredTokenHits = preferredTokens.Count(t => TokenMatches(path, stem, t)),
                        LivePedPrefix = stem.StartsWith("a_c_", StringComparison.OrdinalIgnoreCase),
                        ExactGtaHost = !string.IsNullOrWhiteSpace(gtaHost) && stem.Equals(gtaHost, StringComparison.OrdinalIgnoreCase),
                        GtaHostVariant = !string.IsNullOrWhiteSpace(gtaHost) && stem.StartsWith(gtaHost + "_", StringComparison.OrdinalIgnoreCase),
                    };
                })
                .Where(x => !x.Rejected &&
                    (x.PreferredTokenHits > 0 || x.ExactGtaHost || x.GtaHostVariant))
                .OrderByDescending(x => sourceGame.Equals("GTA5", StringComparison.OrdinalIgnoreCase) && x.GtaHostVariant)
                .ThenByDescending(x => sourceGame.Equals("GTA5", StringComparison.OrdinalIgnoreCase) && x.ExactGtaHost)
                .ThenByDescending(x => x.LivePedPrefix)
                .ThenByDescending(x => x.PreferredTokenHits)
                .ThenBy(x => x.Dependency.Kind == CreatureAssetKind.Fragment ? 0 : x.Dependency.Kind == CreatureAssetKind.DrawableDictionary ? 1 : 2)
                .ThenByDescending(x => x.Dependency.Confidence)
                .ThenBy(x => x.Dependency.File.Path, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var winner = ranked.FirstOrDefault();
            if (winner == null) return null;

            reason =
                $"fallback, live-prefix={(winner.LivePedPrefix ? "yes" : "no")}, " +
                $"seed-token-hits={winner.PreferredTokenHits}, exact-gta-host={(winner.ExactGtaHost ? "yes" : "no")}, " +
                $"host-variant={(winner.GtaHostVariant ? "yes" : "no")}, kind={winner.Dependency.Kind}, confidence={winner.Dependency.Confidence}";

            return winner.Dependency.File;
        }

        /// <summary>
        /// Boundary-aware token match. This is deliberately not simple substring matching:
        /// "buck" must match "meta_base_buck_01" but must NOT match "bucket".
        /// </summary>
        private static bool TokenMatches(string path, string stem, string rawToken)
        {
            if (string.IsNullOrWhiteSpace(rawToken)) return false;
            var token = Path.GetFileNameWithoutExtension(rawToken.Trim().ToLowerInvariant());
            if (string.IsNullOrWhiteSpace(token)) return false;

            if (stem.Equals(token, StringComparison.OrdinalIgnoreCase)) return true;
            if (ContainsTokenBoundary(stem, token)) return true;
            return ContainsTokenBoundary(path, token);
        }

        private static bool ContainsTokenBoundary(string value, string token)
        {
            if (string.IsNullOrEmpty(value) || string.IsNullOrEmpty(token)) return false;

            var start = 0;
            while (start < value.Length)
            {
                var index = value.IndexOf(token, start, StringComparison.OrdinalIgnoreCase);
                if (index < 0) return false;

                var leftOk = index == 0 || !char.IsLetterOrDigit(value[index - 1]);
                var end = index + token.Length;
                var rightOk = end >= value.Length || !char.IsLetterOrDigit(value[end]);

                if (leftOk && rightOk) return true;
                start = index + 1;
            }

            return false;
        }

        private static string NormalizeFolder(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return value;
            return Path.GetFullPath(value.Trim().TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        }

        private sealed class SeedCandidate
        {
            public GameArchiveFileInfo File { get; set; }
            public string Path { get; set; }
            public string Stem { get; set; }
            public bool Rejected { get; set; }
            public int TokenHits { get; set; }
            public bool LivePedPrefix { get; set; }
            public bool ExactGtaHost { get; set; }
            public bool GtaHostVariant { get; set; }
            public int PreferredIndex { get; set; }
            public bool CreatureFolderHint { get; set; }
            public string Reason { get; set; }
        }
    }
}
