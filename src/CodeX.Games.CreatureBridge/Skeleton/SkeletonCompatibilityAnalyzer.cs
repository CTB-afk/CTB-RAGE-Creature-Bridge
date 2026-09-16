using CodeX.Games.CreatureBridge.IR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;

namespace CodeX.Games.CreatureBridge.Skeleton
{
    /// <summary>
    /// Conservative automatic mapper.
    /// Priority: exact bone tag -> exact name -> normalized name -> topology/rest pose.
    /// Ambiguous topology matches are rejected rather than guessed.
    /// </summary>
    public class SkeletonCompatibilityAnalyzer
    {
        private const int TopologyMinimumScore = 56;
        private const int TopologyMinimumMargin = 8;

        public SkeletonCompatibilityReport Analyze(SkeletonIR source, SkeletonIR target)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (target == null) throw new ArgumentNullException(nameof(target));

            source.RebuildDerivedData();
            target.RebuildDerivedData();

            var report = new SkeletonCompatibilityReport { Source = source, Target = target };
            var usedTargets = new HashSet<int>();
            var matchedSourceToTarget = new Dictionary<int, int>();
            var targetByTag = target.Bones
                .Where(x => x.Tag != 0)
                .GroupBy(x => x.Tag)
                .ToDictionary(x => x.Key, x => x.First());

            // Strong identity passes first.
            foreach (var sourceBone in source.Bones.OrderBy(x => x.Depth).ThenBy(x => x.Index))
            {
                BoneIR targetBone = null;
                BoneMatchMethod method = BoneMatchMethod.None;
                int confidence = 0;
                string evidence = null;

                if (sourceBone.Tag != 0 && targetByTag.TryGetValue(sourceBone.Tag, out var byTag) &&
                    !usedTargets.Contains(byTag.Index))
                {
                    targetBone = byTag;
                    method = BoneMatchMethod.ExactTag;
                    confidence = 100;
                    evidence = $"exact bone tag 0x{sourceBone.Tag:X4}";
                    report.ExactTagMatches++;
                }
                else
                {
                    targetBone = FindByExactName(sourceBone, target.Bones, usedTargets);
                    if (targetBone != null)
                    {
                        method = BoneMatchMethod.ExactName;
                        confidence = 92;
                        evidence = "exact bone name";
                        report.ExactNameMatches++;
                    }
                    else
                    {
                        targetBone = FindByNormalizedName(sourceBone, target.Bones, usedTargets);
                        if (targetBone != null)
                        {
                            method = BoneMatchMethod.NormalizedName;
                            confidence = 78;
                            evidence = "unique normalized bone name";
                            report.NormalizedNameMatches++;
                        }
                    }
                }

                if (targetBone == null) continue;
                AddMatch(report, matchedSourceToTarget, usedTargets, sourceBone, targetBone, method, confidence, evidence);
            }

            // Semantic fallback. Parent mappings and hierarchy are most useful after strong matches exist.
            var remaining = source.Bones
                .Where(x => !matchedSourceToTarget.ContainsKey(x.Index))
                .OrderBy(x => x.Depth)
                .ThenBy(x => x.Index)
                .ToList();

            foreach (var sourceBone in remaining)
            {
                var scored = target.Bones
                    .Where(x => !usedTargets.Contains(x.Index))
                    .Select(x => ScoreTopologyMatch(sourceBone, x, source, target, matchedSourceToTarget))
                    .OrderByDescending(x => x.Score)
                    .ThenBy(x => x.Target.Index)
                    .Take(2)
                    .ToArray();

                if (scored.Length == 0 || scored[0].Score < TopologyMinimumScore) continue;
                var margin = scored.Length == 1 ? scored[0].Score : scored[0].Score - scored[1].Score;
                if (margin < TopologyMinimumMargin)
                {
                    report.Warnings.Add(
                        $"Ambiguous topology match for '{sourceBone.Name}' (0x{sourceBone.Tag:X4}); " +
                        $"best score {scored[0].Score}, margin {margin}. Left unmatched.");
                    continue;
                }

                var best = scored[0];
                AddMatch(
                    report,
                    matchedSourceToTarget,
                    usedTargets,
                    sourceBone,
                    best.Target,
                    BoneMatchMethod.TopologyRestPose,
                    Math.Min(89, Math.Max(55, best.Score)),
                    best.Evidence,
                    best.RestError);
                report.TopologyRestPoseMatches++;
            }

            report.UnmatchedSource.AddRange(source.Bones.Where(x => !matchedSourceToTarget.ContainsKey(x.Index)));
            report.UnmatchedTarget.AddRange(target.Bones.Where(x => !usedTargets.Contains(x.Index)));
            report.SourceCoverage = source.Bones.Count == 0 ? 0 : (float)report.Matches.Count / source.Bones.Count;
            report.TargetCoverage = target.Bones.Count == 0 ? 0 : (float)report.Matches.Count / target.Bones.Count;
            report.AverageConfidence = report.Matches.Count == 0 ? 0 : (float)report.Matches.Average(x => x.Confidence);
            return report;
        }

        private static void AddMatch(
            SkeletonCompatibilityReport report,
            Dictionary<int, int> sourceToTarget,
            HashSet<int> usedTargets,
            BoneIR source,
            BoneIR target,
            BoneMatchMethod method,
            int confidence,
            string evidence,
            float restError = 0)
        {
            usedTargets.Add(target.Index);
            sourceToTarget[source.Index] = target.Index;
            report.Matches.Add(new BoneMatch
            {
                Source = source,
                Target = target,
                Method = method,
                Confidence = confidence,
                Evidence = evidence,
                RestPositionError = restError,
            });
        }

        private static BoneIR FindByExactName(BoneIR source, IEnumerable<BoneIR> targets, HashSet<int> used)
        {
            if (string.IsNullOrWhiteSpace(source.Name)) return null;
            var matches = targets.Where(x => !used.Contains(x.Index) &&
                string.Equals(x.Name, source.Name, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
            return matches.Length == 1 ? matches[0] : null;
        }

        private static BoneIR FindByNormalizedName(BoneIR source, IEnumerable<BoneIR> targets, HashSet<int> used)
        {
            var sourceName = NormalizeBoneName(source.Name);
            if (string.IsNullOrEmpty(sourceName)) return null;
            var matches = targets.Where(x => !used.Contains(x.Index) && NormalizeBoneName(x.Name) == sourceName).Take(2).ToArray();
            return matches.Length == 1 ? matches[0] : null;
        }

        private static ScoredBone ScoreTopologyMatch(
            BoneIR sourceBone,
            BoneIR targetBone,
            SkeletonIR source,
            SkeletonIR target,
            Dictionary<int, int> sourceToTarget)
        {
            int score = 0;
            var evidence = new List<string>();

            // A previously matched parent is the strongest semantic signal after bone tags.
            if (sourceBone.ParentIndex >= 0 && sourceToTarget.TryGetValue(sourceBone.ParentIndex, out var expectedTargetParent))
            {
                if (targetBone.ParentIndex == expectedTargetParent)
                {
                    score += 38;
                    evidence.Add("mapped parent agrees");
                }
                else
                {
                    score -= 22;
                }
            }
            else if (sourceBone.ParentIndex < 0 && targetBone.ParentIndex < 0)
            {
                score += 16;
                evidence.Add("both roots");
            }

            var depthDiff = Math.Abs(sourceBone.Depth - targetBone.Depth);
            if (depthDiff == 0) { score += 14; evidence.Add("same depth"); }
            else if (depthDiff == 1) score += 7;
            else if (depthDiff >= 3) score -= 8;

            var childDiff = Math.Abs(sourceBone.ChildCount - targetBone.ChildCount);
            if (childDiff == 0) { score += 12; evidence.Add("same child count"); }
            else if (childDiff == 1) score += 6;
            else if (childDiff >= 3) score -= 5;

            var sourceLen = sourceBone.Position.Length();
            var targetLen = targetBone.Position.Length();
            if (sourceLen > 1e-5f && targetLen > 1e-5f)
            {
                var directionDot = Vector3.Dot(Vector3.Normalize(sourceBone.Position), Vector3.Normalize(targetBone.Position));
                if (directionDot > 0.96f) { score += 14; evidence.Add("rest direction aligned"); }
                else if (directionDot > 0.80f) score += 7;
                else if (directionDot < 0.0f) score -= 8;

                var ratio = Math.Min(sourceLen, targetLen) / Math.Max(sourceLen, targetLen);
                if (ratio > 0.82f) { score += 10; evidence.Add("similar local length"); }
                else if (ratio > 0.60f) score += 5;
            }

            // Absolute positions are normalized by each skeleton's rough radius so differently sized
            // species can still be compared without making scale itself the identity signal.
            var sourceRadius = GetSkeletonRadius(source);
            var targetRadius = GetSkeletonRadius(target);
            var sp = GetTranslation(sourceBone.AbsoluteRestTransform) / sourceRadius;
            var tp = GetTranslation(targetBone.AbsoluteRestTransform) / targetRadius;
            var restError = Vector3.Distance(sp, tp);
            if (restError < 0.035f) { score += 16; evidence.Add("very close normalized rest position"); }
            else if (restError < 0.08f) score += 10;
            else if (restError < 0.16f) score += 4;
            else if (restError > 0.35f) score -= 10;

            // Side consistency helps prevent left/right swaps even when names are unavailable.
            var sourceSide = Math.Sign(sp.X);
            var targetSide = Math.Sign(tp.X);
            if (sourceSide != 0 && targetSide != 0)
            {
                if (sourceSide == targetSide) score += 5;
                else score -= 12;
            }

            return new ScoredBone
            {
                Target = targetBone,
                Score = score,
                RestError = restError,
                Evidence = string.Join("; ", evidence),
            };
        }

        private static float GetSkeletonRadius(SkeletonIR skeleton)
        {
            float max = 0;
            foreach (var bone in skeleton.Bones)
            {
                var p = GetTranslation(bone.AbsoluteRestTransform);
                max = Math.Max(max, p.Length());
            }
            return Math.Max(max, 0.0001f);
        }

        private static Vector3 GetTranslation(Matrix4x4 matrix)
        {
            return new Vector3(matrix.M41, matrix.M42, matrix.M43);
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

        private class ScoredBone
        {
            public BoneIR Target { get; set; }
            public int Score { get; set; }
            public float RestError { get; set; }
            public string Evidence { get; set; }
        }
    }
}
