using CodeX.Core.Engine;
using CodeX.Games.CreatureBridge.IR;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace CodeX.Games.CreatureBridge.Scanning
{
    /// <summary>
    /// First-stage dependency scanner. It combines CodeX's existing direct
    /// PiecePack dependency resolution with conservative name/path discovery.
    /// Later stages will add metadata-aware references and animation scene graphs.
    /// </summary>
    public class CreatureDependencyScanner
    {
        private static readonly HashSet<string> InterestingExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".yft", ".ydd", ".ydr", ".ytd", ".ycd", ".yed", ".yld", ".ybn",
            ".ypt", ".ymt", ".ysc", ".xml", ".meta", ".awc"
        };

        private static readonly string[] InteractionHints =
        {
            "skin", "skinning", "carcass", "carcassgore", "pelt", "pickup", "pick_up",
            "carry", "carried", "putdown", "put_down", "stow", "satchel", "field_dress",
            "butcher", "mech_skin", "horse", "mount", "remove"
        };

        public CreatureBundle Scan(FileManager fileManager, CreatureScanRequest request)
        {
            if (fileManager == null) throw new ArgumentNullException(nameof(fileManager));
            if (request == null) throw new ArgumentNullException(nameof(request));

            var bundle = new CreatureBundle
            {
                SourceGame = request.SourceGame ?? fileManager.Game?.ShortName,
                CreatureId = NormalizeId(request.CreatureId ?? request.SeedFile?.Name),
                SeedFile = request.SeedFile,
                SeedPiecePack = request.SeedPiecePack,
            };

            if (request.SeedFile != null)
            {
                bundle.AddOrUpgrade(new CreatureDependency
                {
                    File = request.SeedFile,
                    Kind = CreatureAssetClassifier.FromPath(request.SeedFile.Name),
                    Confidence = 100,
                    Evidence = "seed file",
                    IsDirectDependency = true,
                });
            }

            AddDirectPieceDependencies(fileManager, request, bundle);
            AddNameAndPathCandidates(fileManager, request, bundle);

            bundle.Dependencies.Sort((a, b) =>
            {
                var cmp = b.Confidence.CompareTo(a.Confidence);
                return cmp != 0 ? cmp : string.Compare(a.File?.Path, b.File?.Path, StringComparison.OrdinalIgnoreCase);
            });

            ValidateBasicCoverage(bundle);
            return bundle;
        }

        private static void AddDirectPieceDependencies(FileManager fileManager, CreatureScanRequest request, CreatureBundle bundle)
        {
            if (request.SeedPiecePack == null) return;

            IEnumerable<GameArchiveFileInfo> deps = null;
            try
            {
                deps = fileManager.GetDependencyList(request.SeedPiecePack);
            }
            catch (Exception ex)
            {
                // Some CodeX PiecePack graphs contain optional/null resources. Dependency
                // expansion is useful for discovery, but it must never block skeleton/geometry
                // conversion after a valid seed PiecePack has already loaded.
                bundle.Warnings.Add(
                    $"CodeX direct PiecePack dependency expansion failed and was skipped: " +
                    $"{ex.GetType().Name}: {ex.Message}");
                return;
            }

            if (deps == null) return;

            foreach (var dep in deps)
            {
                if (dep == null) continue;
                bundle.AddOrUpgrade(new CreatureDependency
                {
                    File = dep,
                    Kind = CreatureAssetClassifier.FromPath(dep.Name),
                    Confidence = 100,
                    Evidence = "CodeX direct PiecePack dependency",
                    IsDirectDependency = true,
                });
            }
        }

        private static void AddNameAndPathCandidates(FileManager fileManager, CreatureScanRequest request, CreatureBundle bundle)
        {
            if (fileManager.EntryDict == null || fileManager.EntryDict.Count == 0) return;

            var tokens = BuildTokens(request, bundle.CreatureId);
            if (tokens.Count == 0)
            {
                bundle.Warnings.Add("No creature search tokens could be generated.");
                return;
            }

            var candidates = new List<CreatureDependency>();
            foreach (var pair in fileManager.EntryDict)
            {
                if (pair.Value is not GameArchiveFileInfo file) continue;
                var path = file.PathLower ?? file.Path?.ToLowerInvariant();
                if (string.IsNullOrEmpty(path)) continue;

                var ext = Path.GetExtension(path);
                if (!InterestingExtensions.Contains(ext)) continue;

                var score = Score(path, file.NameLower, tokens, out var evidence);
                if (score < request.MinimumConfidence) continue;

                candidates.Add(new CreatureDependency
                {
                    File = file,
                    Kind = CreatureAssetClassifier.FromPath(path),
                    Confidence = Math.Min(score, 99), // 100 is reserved for direct dependencies
                    Evidence = evidence,
                    IsDirectDependency = false,
                });
            }

            foreach (var candidate in candidates
                .OrderByDescending(x => x.Confidence)
                .ThenBy(x => x.File?.Path)
                .Take(Math.Max(1, request.MaxCandidates)))
            {
                bundle.AddOrUpgrade(candidate);
            }
        }

        private static List<string> BuildTokens(CreatureScanRequest request, string normalizedId)
        {
            var tokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            AddToken(tokens, normalizedId);
            AddToken(tokens, Path.GetFileNameWithoutExtension(request.SeedFile?.Name));

            if (!string.IsNullOrEmpty(normalizedId))
            {
                foreach (var part in normalizedId.Split(new[] { '_', '-', '@', '.', ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (part.Length >= 3 && !IsGenericToken(part)) AddToken(tokens, part);
                }
            }

            if (request.AdditionalTokens != null)
            {
                foreach (var token in request.AdditionalTokens) AddToken(tokens, token);
            }

            return tokens.OrderByDescending(x => x.Length).ToList();
        }

        private static void AddToken(HashSet<string> tokens, string token)
        {
            token = NormalizeId(token);
            if (string.IsNullOrWhiteSpace(token) || token.Length < 3) return;
            tokens.Add(token);
        }

        private static bool IsGenericToken(string token)
        {
            return token.Equals("a", StringComparison.OrdinalIgnoreCase) ||
                   token.Equals("ac", StringComparison.OrdinalIgnoreCase) ||
                   token.Equals("animal", StringComparison.OrdinalIgnoreCase) ||
                   token.Equals("male", StringComparison.OrdinalIgnoreCase) ||
                   token.Equals("female", StringComparison.OrdinalIgnoreCase);
        }

        private static int Score(string path, string fileName, List<string> tokens, out string evidence)
        {
            var best = 0;
            evidence = null;
            var stem = Path.GetFileNameWithoutExtension(fileName ?? path)?.ToLowerInvariant() ?? "";

            foreach (var token in tokens)
            {
                var t = token.ToLowerInvariant();
                int score = 0;
                string why = null;

                if (stem == t)
                {
                    score = 92; why = $"exact filename token '{token}'";
                }
                else if (stem.StartsWith(t + "_", StringComparison.OrdinalIgnoreCase) ||
                         stem.StartsWith(t + "@", StringComparison.OrdinalIgnoreCase))
                {
                    score = 86; why = $"filename prefix '{token}'";
                }
                else if (stem.Contains(t, StringComparison.OrdinalIgnoreCase))
                {
                    score = 72; why = $"filename contains '{token}'";
                }
                else if (path.Contains(t, StringComparison.OrdinalIgnoreCase))
                {
                    score = 52; why = $"path contains '{token}'";
                }

                if (score == 0) continue;

                if (InteractionHints.Any(h => stem.Contains(h, StringComparison.OrdinalIgnoreCase)))
                {
                    score += 8;
                    why += "; interaction hint";
                }

                var kind = CreatureAssetClassifier.FromPath(path);
                if (kind == CreatureAssetKind.ClipDictionary ||
                    kind == CreatureAssetKind.ExpressionDictionary ||
                    kind == CreatureAssetKind.ClothDictionary ||
                    kind == CreatureAssetKind.TextureDictionary)
                {
                    score += 4;
                }

                if (score > best)
                {
                    best = score;
                    evidence = why;
                }
            }

            return best;
        }

        private static void ValidateBasicCoverage(CreatureBundle bundle)
        {
            bool hasModel = bundle.Dependencies.Any(x =>
                x.Kind == CreatureAssetKind.Fragment ||
                x.Kind == CreatureAssetKind.DrawableDictionary ||
                x.Kind == CreatureAssetKind.Drawable);

            if (!hasModel) bundle.Warnings.Add("No model/fragment candidate was discovered.");
            if (!bundle.Dependencies.Any(x => x.Kind == CreatureAssetKind.TextureDictionary))
                bundle.Warnings.Add("No texture dictionary candidate was discovered.");
            if (!bundle.Dependencies.Any(x => x.Kind == CreatureAssetKind.ClipDictionary))
                bundle.Warnings.Add("No animation clip dictionary candidate was discovered.");
        }

        private static string NormalizeId(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            value = Path.GetFileNameWithoutExtension(value).Trim().ToLowerInvariant();
            return value;
        }
    }
}
