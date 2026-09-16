using CodeX.Games.CreatureBridge.IR;
using System.Collections.Generic;

namespace CodeX.Games.CreatureBridge.Skeleton
{
    public class WeightRemapPlan
    {
        public Dictionary<int, BoneWeightRemap> SourceToTarget { get; } = new();
        public List<BoneIR> UnresolvedBones { get; } = new();
        public int DirectMappings { get; set; }
        public int AncestorFallbackMappings { get; set; }
    }

    public class BoneWeightRemap
    {
        public int SourceBoneIndex { get; set; }
        public int TargetBoneIndex { get; set; }
        public int Confidence { get; set; }
        public bool UsesAncestorFallback { get; set; }
        public int FallbackSourceBoneIndex { get; set; } = -1;
    }
}
