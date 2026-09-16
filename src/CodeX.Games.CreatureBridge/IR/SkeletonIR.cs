using System.Collections.Generic;
using System.Numerics;

namespace CodeX.Games.CreatureBridge.IR
{
    public class SkeletonIR
    {
        public string Name { get; set; }
        public ushort ParentBoneTag { get; set; }
        public List<BoneIR> Bones { get; } = new();

        public Dictionary<ushort, BoneIR> BuildTagMap()
        {
            var map = new Dictionary<ushort, BoneIR>();
            foreach (var bone in Bones)
            {
                if (bone.Tag != 0 && !map.ContainsKey(bone.Tag)) map[bone.Tag] = bone;
            }
            return map;
        }
    }

    public class BoneIR
    {
        public int Index { get; set; }
        public int ParentIndex { get; set; } = -1;
        public ushort Tag { get; set; }
        public string Name { get; set; }
        public Vector3 Position { get; set; }
        public Quaternion Rotation { get; set; } = Quaternion.Identity;
        public Vector3 Scale { get; set; } = Vector3.One;

        public override string ToString() => $"{Index}: {Name} (tag 0x{Tag:X4}, parent {ParentIndex})";
    }
}
