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
