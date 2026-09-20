using CodeX.Games.CreatureBridge.IR;
using System.Collections.Generic;

namespace CodeX.Games.CreatureBridge.Skeleton
{
    public class CompositeSkeletonResult
    {
        public SkeletonIR Skeleton { get; set; }
        public List<CompositeBoneSource> Sources { get; } = new();
        public List<string> Warnings { get; } = new();
        public int AddedBones { get; set; }
        public int ReusedBones { get; set; }
        public int AttachedSkeletons { get; set; }
    }

    public class CompositeBoneSource
    {
        public string SkeletonName { get; set; }
        public int SourceBoneIndex { get; set; }
        public int CompositeBoneIndex { get; set; }
        public ushort BoneTag { get; set; }
        public bool ReusedExistingBone { get; set; }
    }
}
