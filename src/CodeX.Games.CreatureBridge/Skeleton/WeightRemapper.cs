using CodeX.Games.CreatureBridge.IR;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CodeX.Games.CreatureBridge.Skeleton
{
    /// <summary>
    /// Builds a deterministic source-bone -> target-bone plan for skin weights.
    /// It does not edit geometry yet. Unmatched secondary bones may optionally collapse
    /// to the nearest confidently mapped ancestor instead of silently losing weight.
    /// </summary>
    public class WeightRemapper
    {
        public WeightRemapPlan BuildPlan(
            SkeletonCompatibilityReport compatibility,
            int minimumConfidence = 70,
            bool allowAncestorFallback = true)
        {
            if (compatibility == null) throw new ArgumentNullException(nameof(compatibility));
            var result = new WeightRemapPlan();

            var strongMatches = compatibility.Matches
                .Where(x => x.Confidence >= minimumConfidence)
                .ToDictionary(x => x.Source.Index, x => x);

            foreach (var sourceBone in compatibility.Source.Bones)
            {
                if (strongMatches.TryGetValue(sourceBone.Index, out var direct))
                {
                    result.SourceToTarget[sourceBone.Index] = new BoneWeightRemap
                    {
                        SourceBoneIndex = sourceBone.Index,
                        TargetBoneIndex = direct.Target.Index,
                        Confidence = direct.Confidence,
                    };
                    result.DirectMappings++;
                    continue;
                }

                if (allowAncestorFallback)
                {
                    var fallback = FindMappedAncestor(sourceBone, compatibility.Source, strongMatches);
                    if (fallback != null)
                    {
                        result.SourceToTarget[sourceBone.Index] = new BoneWeightRemap
                        {
                            SourceBoneIndex = sourceBone.Index,
                            TargetBoneIndex = fallback.Target.Index,
                            Confidence = Math.Max(35, fallback.Confidence - 25),
                            UsesAncestorFallback = true,
                            FallbackSourceBoneIndex = fallback.Source.Index,
                        };
                        result.AncestorFallbackMappings++;
                        continue;
                    }
                }

                result.UnresolvedBones.Add(sourceBone);
            }

            return result;
        }

        private static BoneMatch FindMappedAncestor(
            BoneIR sourceBone,
            SkeletonIR sourceSkeleton,
            Dictionary<int, BoneMatch> matches)
        {
            var byIndex = sourceSkeleton.BuildIndexMap();
            var parentIndex = sourceBone.ParentIndex;
            var guard = 0;
            while (parentIndex >= 0 && guard++ < sourceSkeleton.Bones.Count)
            {
                if (matches.TryGetValue(parentIndex, out var match)) return match;
                if (!byIndex.TryGetValue(parentIndex, out var parent)) break;
                parentIndex = parent.ParentIndex;
            }
            return null;
        }
    }
}
