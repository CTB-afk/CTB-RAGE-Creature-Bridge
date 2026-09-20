using CodeX.Games.CreatureBridge.IR;
using CodeX.Games.GTA5.RSC7;

namespace CodeX.Games.CreatureBridge.Adapters
{
    public static class Gta5SkeletonAdapter
    {
        public static SkeletonIR ToIR(Rsc7Skeleton source, string name = null)
        {
            if (source == null) return null;
            var result = new SkeletonIR { Name = name ?? "GTA5 Skeleton" };
            var bones = source.BonesRef.Item?.Items;
            var bindPose = source.Transformations.Items;
            var bindPoseInv = source.TransformationsInverted.Items;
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
