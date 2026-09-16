using CodeX.Games.CreatureBridge.IR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CodeX.Games.CreatureBridge.Skeleton
{
    /// <summary>
    /// Conservative first-pass mapper. Exact bone tags are authoritative.
    /// Name matching is only used when a tag cannot resolve the source bone.
    /// Topology/rest-pose semantic matching is the next milestone.
    /// </summary>
    public class SkeletonCompatibilityAnalyzer
    {
        public SkeletonCompatibilityReport Analyze(SkeletonIR source, SkeletonIR target)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (target == null) throw new ArgumentNullException(nameof(target));

            var report = new SkeletonCompatibilityReport { Source = source, Target = target };
            var usedTargets = new HashSet<int>();
            var targetByTag = target.Bones
                .Where(x => x.Tag != 0)
                .GroupBy(x => x.Tag)
                .ToDictionary(x => x.Key, x => x.First());

            foreach (var sourceBone in source.Bones)
            {
                BoneIR targetBone = null;
                BoneMatchMethod method = BoneMatchMethod.None;
                int confidence = 0;

                if (sourceBone.Tag != 0 && targetByTag.TryGetValue(sourceBone.Tag, out var byTag) &&
                    !usedTargets.Contains(byTag.Index))
                {
                    targetBone = byTag;
                    method = BoneMatchMethod.ExactTag;
                    confidence = 100;
                    report.ExactTagMatches++;
                }
                else
                {
                    targetBone = FindByExactName(sourceBone, target.Bones, usedTargets);
                    if (targetBone != null)
                    {
                        method = BoneMatchMethod.ExactName;
                        confidence = 92;
                        report.ExactNameMatches++;
                    }
                    else
                    {
                        targetBone = FindByNormalizedName(sourceBone, target.Bones, usedTargets);
                        if (targetBone != null)
                        {
                            method = BoneMatchMethod.NormalizedName;
                            confidence = 78;
                            report.NormalizedNameMatches++;
                        }
                    }
                }

                if (targetBone == null)
                {
                    report.UnmatchedSource.Add(sourceBone);
                    continue;
                }

                usedTargets.Add(targetBone.Index);
                report.Matches.Add(new BoneMatch
                {
                    Source = sourceBone,
                    Target = targetBone,
                    Method = method,
                    Confidence = confidence,
                });
            }

            foreach (var targetBone in target.Bones)
            {
                if (!usedTargets.Contains(targetBone.Index)) report.UnmatchedTarget.Add(targetBone);
            }

            report.SourceCoverage = source.Bones.Count == 0 ? 0 : (float)report.Matches.Count / source.Bones.Count;
            report.TargetCoverage = target.Bones.Count == 0 ? 0 : (float)report.Matches.Count / target.Bones.Count;
            return report;
        }

        private static BoneIR FindByExactName(BoneIR source, IEnumerable<BoneIR> targets, HashSet<int> used)
        {
            if (string.IsNullOrWhiteSpace(source.Name)) return null;
            return targets.FirstOrDefault(x => !used.Contains(x.Index) &&
                string.Equals(x.Name, source.Name, StringComparison.OrdinalIgnoreCase));
        }

        private static BoneIR FindByNormalizedName(BoneIR source, IEnumerable<BoneIR> targets, HashSet<int> used)
        {
            var sourceName = NormalizeBoneName(source.Name);
            if (string.IsNullOrEmpty(sourceName)) return null;
            var matches = targets.Where(x => !used.Contains(x.Index) && NormalizeBoneName(x.Name) == sourceName).Take(2).ToArray();
            return matches.Length == 1 ? matches[0] : null;
        }

        internal static string NormalizeBoneName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            var sb = new StringBuilder(name.Length);
            foreach (var c in name.ToLowerInvariant())
            {
                if (char.IsLetterOrDigit(c)) sb.Append(c);
            }

            var result = sb.ToString();
            string[] removable = { "rdr", "gta", "skel", "skeleton", "bone" };
            foreach (var prefix in removable)
            {
                if (result.StartsWith(prefix, StringComparison.Ordinal) && result.Length > prefix.Length + 2)
                    result = result.Substring(prefix.Length);
            }
            return result;
        }
    }
}
