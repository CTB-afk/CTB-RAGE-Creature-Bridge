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
            if (bones == null) return result;
            for (int i = 0; i < bones.Length; i++)
            {
                var bone = bones[i];
                if (bone == null) continue;
                result.Bones.Add(new BoneIR
                {
                    Index = i,
                    ParentIndex = bone.ParentIndex,
                    Tag = bone.Tag,
                    Name = bone.Name,
                    Position = bone.Position,
                    Rotation = bone.Rotation,
                    Scale = bone.Scale,
                });
            }
            return result;
        }
    }
}
