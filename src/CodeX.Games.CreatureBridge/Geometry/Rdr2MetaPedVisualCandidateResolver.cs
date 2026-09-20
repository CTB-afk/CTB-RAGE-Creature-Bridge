using CodeX.Games.CreatureBridge.IR;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CodeX.Games.CreatureBridge.Geometry
{
    /// <summary>
    /// Ranks likely visual MetaPed component assets from the creature dependency graph.
    /// This is intentionally path/evidence based first; loading/composing the selected
    /// component drawables is the next gate after we identify the real body assets.
    /// </summary>
    public sealed class Rdr2MetaPedVisualCandidateResolver
    {
        private static readonly string[] VisualExtensions = { ".ydd", ".ydr", ".yft" };
        private static readonly string[] StrongTokens =
        {
            "deer", "buck", "body", "coat", "skin", "fur", "pelt", "hair", "animal"
        };
        private static readonly string[] ContextTokens =
        {
            "metaped", "ped", "component", "drawable", "base", "wildlife", "creature"
        };
        private static readonly string[] RejectTokens =
        {
            "carcass", "dead", "gore", "skinning", "pickup", "carry", "flag", "lodproxy"
        };

        public IReadOnlyList<Rdr2MetaPedVisualCandidate> Resolve(CreatureBundle bundle, int maxResults = 80)
        {
            if (bundle == null) throw new ArgumentNullException(nameof(bundle));
            if (bundle.Dependencies == null) return Array.Empty<Rdr2MetaPedVisualCandidate>();

            return bundle.Dependencies
                .Where(x => x?.File != null)
                .Select(x => Score(x))
                .Where(x => x != null && x.Score > 0)
                .OrderByDescending(x => x.Score)
                .ThenByDescending(x => x.IsDirectDependency)
                .ThenBy(x => x.Path.Length)
                .ThenBy(x => x.Path, StringComparer.OrdinalIgnoreCase)
                .Take(Math.Max(1, maxResults))
                .ToArray();
        }

        private static Rdr2MetaPedVisualCandidate Score(CreatureDependency dependency)
        {
            var path = dependency.File.Path ?? dependency.File.Name ?? string.Empty;
            var lower = path.ToLowerInvariant();
            var ext = Path.GetExtension(lower);
            if (!VisualExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase)) return null;

            var score = Math.Max(0, dependency.Confidence / 2);
            var evidence = new List<string>();

            foreach (var token in StrongTokens)
            {
                if (!lower.Contains(token, StringComparison.OrdinalIgnoreCase)) continue;
                score += token is "deer" or "buck" ? 30 : 14;
                evidence.Add(token);
            }

            foreach (var token in ContextTokens)
            {
                if (!lower.Contains(token, StringComparison.OrdinalIgnoreCase)) continue;
                score += 7;
                evidence.Add(token);
            }

            foreach (var token in RejectTokens)
            {
                if (!lower.Contains(token, StringComparison.OrdinalIgnoreCase)) continue;
                score -= 35;
                evidence.Add("reject:" + token);
            }

            if (dependency.IsDirectDependency)
            {
                score += 18;
                evidence.Add("direct");
            }

            if (ext == ".ydd") { score += 18; evidence.Add("ydd"); }
            else if (ext == ".ydr") { score += 15; evidence.Add("ydr"); }
            else if (ext == ".yft") { score += 8; evidence.Add("yft"); }

            return new Rdr2MetaPedVisualCandidate
            {
                Path = path,
                Extension = ext,
                Score = score,
                DependencyConfidence = dependency.Confidence,
                IsDirectDependency = dependency.IsDirectDependency,
                Evidence = string.Join(", ", evidence.Distinct(StringComparer.OrdinalIgnoreCase)),
            };
        }
    }

    public sealed class Rdr2MetaPedVisualCandidate
    {
        public string Path { get; set; }
        public string Extension { get; set; }
        public int Score { get; set; }
        public int DependencyConfidence { get; set; }
        public bool IsDirectDependency { get; set; }
        public string Evidence { get; set; }
    }
}
