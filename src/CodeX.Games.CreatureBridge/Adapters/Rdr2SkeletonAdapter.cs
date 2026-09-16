using CodeX.Games.CreatureBridge.IR;
using CodeX.Games.RDR2.RSC8;

namespace CodeX.Games.CreatureBridge.Adapters
{
    public static class Rdr2SkeletonAdapter
    {
        public static SkeletonIR ToIR(Rsc8Skeleton source, string name = null)
        {
            if (source == null) return null;
            var result = new SkeletonIR
            {
                Name = name ?? "RDR2 Skeleton",
                ParentBoneTag = source.ParentBoneTag,
            };

            var bones = source.BoneData.Items;
            var bindPose = source.BindPose.Items;
            var bindPoseInv = source.BindPoseInv.Items;
            if (bones == null) return result;

            for (int i = 0; i < bones.Length; i++)
            {
                var bone = bones[i];
                if (bone == null) continue;
                result.Bones.Add(new BoneIR
                {
                    Index = i,
                    OriginalIndex = bone.Index,
                    ParentIndex = bone.ParentIndex,
                    Tag = bone.Tag,
                    Name = bone.Name,
                    SourceSkeletonName = result.Name,
                    Position = bone.Position,
                    Rotation = bone.Rotation,
                    Scale = bone.Scale,
                    BindTransform = i < (bindPose?.Length ?? 0) ? bindPose[i] : System.Numerics.Matrix4x4.Identity,
                    InverseBindTransform = i < (bindPoseInv?.Length ?? 0) ? bindPoseInv[i] : bone.BindTransformInv,
                    HasBindTransform = i < (bindPose?.Length ?? 0),
                    HasInverseBindTransform = i < (bindPoseInv?.Length ?? 0),
                });
            }

            result.RebuildDerivedData();
            return result;
        }
    }
}
