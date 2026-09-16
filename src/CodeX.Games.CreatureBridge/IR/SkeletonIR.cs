using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace CodeX.Games.CreatureBridge.IR
{
    public class SkeletonIR
    {
        public string Name { get; set; }
        public ushort ParentBoneTag { get; set; }
        public bool IsComposite { get; set; }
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

        public Dictionary<int, BoneIR> BuildIndexMap()
        {
            return Bones
                .GroupBy(x => x.Index)
                .ToDictionary(x => x.Key, x => x.First());
        }

        /// <summary>
        /// Recomputes topology information and rest-pose absolute matrices.
        /// CodeX composes local transforms as local * parent, so the same order is used here.
        /// Existing bind matrices from the game are preserved when available.
        /// </summary>
        public void RebuildDerivedData()
        {
            var byIndex = BuildIndexMap();
            foreach (var bone in Bones)
            {
                bone.ChildCount = 0;
                bone.Depth = 0;
            }

            foreach (var bone in Bones)
            {
                if (bone.ParentIndex >= 0 && byIndex.TryGetValue(bone.ParentIndex, out var parent))
                {
                    parent.ChildCount++;
                }
            }

            var visiting = new HashSet<int>();
            var visited = new HashSet<int>();
            foreach (var bone in Bones)
            {
                ComputeDerived(bone, byIndex, visiting, visited);
            }
        }

        private static void ComputeDerived(
            BoneIR bone,
            Dictionary<int, BoneIR> byIndex,
            HashSet<int> visiting,
            HashSet<int> visited)
        {
            if (bone == null || visited.Contains(bone.Index)) return;
            if (!visiting.Add(bone.Index))
            {
                // Invalid/cyclic hierarchy. Keep the bone usable and treat it as a root.
                bone.ParentIndex = -1;
                bone.Depth = 0;
                bone.AbsoluteRestTransform = bone.LocalRestTransform;
                visited.Add(bone.Index);
                return;
            }

            bone.LocalRestTransform = CreateTransform(bone.Scale, bone.Rotation, bone.Position);

            if (bone.ParentIndex >= 0 && byIndex.TryGetValue(bone.ParentIndex, out var parent) && parent != bone)
            {
                ComputeDerived(parent, byIndex, visiting, visited);
                bone.Depth = parent.Depth + 1;
                bone.AbsoluteRestTransform = bone.LocalRestTransform * parent.AbsoluteRestTransform;
            }
            else
            {
                bone.Depth = 0;
                bone.AbsoluteRestTransform = bone.LocalRestTransform;
            }

            if (!bone.HasInverseBindTransform && Matrix4x4.Invert(bone.AbsoluteRestTransform, out var inverse))
            {
                bone.InverseBindTransform = inverse;
            }

            visiting.Remove(bone.Index);
            visited.Add(bone.Index);
        }

        private static Matrix4x4 CreateTransform(Vector3 scale, Quaternion rotation, Vector3 translation)
        {
            return Matrix4x4.CreateScale(scale) *
                   Matrix4x4.CreateFromQuaternion(rotation) *
                   Matrix4x4.CreateTranslation(translation);
        }
    }

    public class BoneIR
    {
        public int Index { get; set; }
        public int OriginalIndex { get; set; } = -1;
        public int ParentIndex { get; set; } = -1;
        public ushort Tag { get; set; }
        public string Name { get; set; }
        public string SourceSkeletonName { get; set; }
        public Vector3 Position { get; set; }
        public Quaternion Rotation { get; set; } = Quaternion.Identity;
        public Vector3 Scale { get; set; } = Vector3.One;

        public Matrix4x4 LocalRestTransform { get; set; } = Matrix4x4.Identity;
        public Matrix4x4 AbsoluteRestTransform { get; set; } = Matrix4x4.Identity;
        public Matrix4x4 BindTransform { get; set; } = Matrix4x4.Identity;
        public Matrix4x4 InverseBindTransform { get; set; } = Matrix4x4.Identity;
        public bool HasBindTransform { get; set; }
        public bool HasInverseBindTransform { get; set; }

        public int Depth { get; set; }
        public int ChildCount { get; set; }
        public ushort AttachmentParentTag { get; set; }

        public BoneIR Clone()
        {
            return (BoneIR)MemberwiseClone();
        }

        public override string ToString() => $"{Index}: {Name} (tag 0x{Tag:X4}, parent {ParentIndex})";
    }
}
