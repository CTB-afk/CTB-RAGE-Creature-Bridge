using CodeX.Games.CreatureBridge.IR;
using CodeX.Games.RDR2.RSC8;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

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

            var rawBones = source.BoneData.Items;
            var runtimeBones = source.Bones?
                .OfType<Rsc8SkeletonBone>()
                .ToArray();

            var useRuntimeComposite =
                (rawBones == null || rawBones.Length == 0) &&
                runtimeBones != null &&
                runtimeBones.Length > 0;

            var bones = useRuntimeComposite ? runtimeBones : rawBones;
            if (bones == null || bones.Length == 0)
                return result;

            result.IsComposite = useRuntimeComposite;

            var bindPose = source.BindPose.Items;
            var bindPoseInv = source.BindPoseInv.Items;

            // Runtime-composed MetaPed skeletons are assembled by CodeX into source.Bones.
            // Their Parent references and Bone.Index values are authoritative after component
            // attachment; the serialized ParentIndex values are only local to the original
            // component skeletons and are not safe after composition.
            var finalByTag = new Dictionary<ushort, Rsc8SkeletonBone>();
            foreach (var b in bones)
            {
                if (b == null || b.Tag == 0) continue;
                if (!finalByTag.ContainsKey(b.Tag))
                    finalByTag[b.Tag] = b;
            }

            for (var i = 0; i < bones.Length; i++)
            {
                var bone = bones[i];
                if (bone == null) continue;

                var index = useRuntimeComposite ? bone.Index : i;
                if (index < 0) index = i;

                var parentIndex = ResolveParentIndex(
                    bone,
                    useRuntimeComposite,
                    finalByTag);

                var inverseBind = Matrix4x4.Identity;
                var hasInverseBind = false;

                if (!useRuntimeComposite && i < (bindPoseInv?.Length ?? 0))
                {
                    inverseBind = bindPoseInv[i];
                    hasInverseBind = true;
                }
                else
                {
                    inverseBind = bone.BindTransformInv;
                    hasInverseBind = true;
                }

                var bind = Matrix4x4.Identity;
                var hasBind = false;

                if (!useRuntimeComposite && i < (bindPose?.Length ?? 0))
                {
                    bind = bindPose[i];
                    hasBind = true;
                }
                else if (hasInverseBind && Matrix4x4.Invert(inverseBind, out var computedBind))
                {
                    bind = computedBind;
                    hasBind = true;
                }

                result.Bones.Add(new BoneIR
                {
                    Index = index,
                    OriginalIndex = bone.Index,
                    ParentIndex = parentIndex,
                    Tag = bone.Tag,
                    Name = bone.Name,
                    SourceSkeletonName = result.Name,
                    Position = bone.Position,
                    Rotation = bone.Rotation,
                    Scale = bone.Scale,
                    BindTransform = bind,
                    InverseBindTransform = inverseBind,
                    HasBindTransform = hasBind,
                    HasInverseBindTransform = hasInverseBind,
                });
            }

            // Keep IR indexes dense/stable even if a source component left a sparse runtime index.
            // Preserve the relationship through a remap so weight palette references stay valid.
            NormalizeRuntimeIndexes(result);

            result.RebuildDerivedData();
            return result;
        }

        private static int ResolveParentIndex(
            Rsc8SkeletonBone bone,
            bool useRuntimeComposite,
            Dictionary<ushort, Rsc8SkeletonBone> finalByTag)
        {
            if (!useRuntimeComposite)
                return bone.ParentIndex;

            if (bone.Parent is Rsc8SkeletonBone parent)
            {
                if (parent.Tag != 0 && finalByTag.TryGetValue(parent.Tag, out var finalParent))
                    return finalParent.Index;
                return parent.Index;
            }

            return -1;
        }

        private static void NormalizeRuntimeIndexes(SkeletonIR skeleton)
        {
            if (skeleton?.Bones == null || skeleton.Bones.Count == 0) return;

            var ordered = skeleton.Bones
                .OrderBy(x => x.Index)
                .ToArray();

            var oldToNew = new Dictionary<int, int>();
            for (var i = 0; i < ordered.Length; i++)
                oldToNew[ordered[i].Index] = i;

            foreach (var bone in ordered)
            {
                var oldIndex = bone.Index;
                bone.Index = oldToNew[oldIndex];

                if (bone.ParentIndex >= 0 &&
                    oldToNew.TryGetValue(bone.ParentIndex, out var newParent))
                {
                    bone.ParentIndex = newParent;
                }
                else if (bone.ParentIndex >= 0)
                {
                    bone.ParentIndex = -1;
                }
            }

            skeleton.Bones.Clear();
            skeleton.Bones.AddRange(ordered.OrderBy(x => x.Index));
        }
    }
}
