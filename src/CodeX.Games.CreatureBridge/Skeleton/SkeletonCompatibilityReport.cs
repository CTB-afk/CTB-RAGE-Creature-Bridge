using CodeX.Games.CreatureBridge.IR;
using System.Collections.Generic;

namespace CodeX.Games.CreatureBridge.Skeleton
{
    public enum BoneMatchMethod
    {
        None = 0,
        ExactTag,
        ExactName,
        NormalizedName,
        TopologyRestPose,
    }

    public class BoneMatch
    {
        public BoneIR Source { get; set; }
        public BoneIR Target { get; set; }
        public BoneMatchMethod Method { get; set; }
        public int Confidence { get; set; }
        public string Evidence { get; set; }
        public float RestPositionError { get; set; }
    }

    public class SkeletonCompatibilityReport
    {
        public SkeletonIR Source { get; set; }
        public SkeletonIR Target { get; set; }
        public List<BoneMatch> Matches { get; } = new();
        public List<BoneIR> UnmatchedSource { get; } = new();
        public List<BoneIR> UnmatchedTarget { get; } = new();
        public List<string> Warnings { get; } = new();

        public int ExactTagMatches { get; set; }
        public int ExactNameMatches { get; set; }
        public int NormalizedNameMatches { get; set; }
        public int TopologyRestPoseMatches { get; set; }
        public float SourceCoverage { get; set; }
        public float TargetCoverage { get; set; }
        public float AverageConfidence { get; set; }
    }
}
