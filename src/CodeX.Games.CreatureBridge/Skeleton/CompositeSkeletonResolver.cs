using CodeX.Games.CreatureBridge.IR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace CodeX.Games.CreatureBridge.Skeleton
{
    /// <summary>
    /// Flattens RDR2-style base + drawable + extra skeletons into one canonical skeleton.
    /// Bone tags are treated as stable identities. ParentBoneTag attaches component roots
    /// to an already-resolved parent bone, mirroring the composition used by CodeX RDR2 peds.
    /// Source objects are never mutated.
    /// </summary>
    public class CompositeSkeletonResolver
    {
        public CompositeSkeletonResult Resolve(IEnumerable<SkeletonIR> components, string name = null)
        {
            if (components == null) throw new ArgumentNullException(nameof(components));

            var componentList = components.Where(x => x != null).ToList();
            var result = new CompositeSkeletonResult
            {
                Skeleton = new SkeletonIR
                {
                    Name = name ?? "Composite Creature Skeleton",
                    IsComposite = true,
                }
            };

            var output = result.Skeleton;
            var outputByTag = new Dictionary<ushort, BoneIR>();

            foreach (var component in componentList)
            {
                component.RebuildDerivedData();
                AppendComponent(component, output, outputByTag, result);
            }

            output.RebuildDerivedData();
            return result;
        }

        private static void AppendComponent(
            SkeletonIR component,
            SkeletonIR output,
            Dictionary<ushort, BoneIR> outputByTag,
            CompositeSkeletonResult result)
        {
            var localToComposite = new Dictionary<int, int>();
            var newlyAdded = new HashSet<int>();

            BoneIR attachmentParent = null;
            if (component.ParentBoneTag != 0)
            {
                if (outputByTag.TryGetValue(component.ParentBoneTag, out attachmentParent))
                {
                    result.AttachedSkeletons++;
                }
                else
                {
                    result.Warnings.Add(
                        $"Skeleton '{component.Name}' requests ParentBoneTag 0x{component.ParentBoneTag:X4}, " +
                        "but that parent has not been resolved yet. Roots will remain unattached.");
                }
            }

            // Pass 1: establish stable source-index -> composite-index remapping.
            foreach (var sourceBone in component.Bones.OrderBy(x => x.Index))
            {
                BoneIR destination = null;
                var reused = false;

                if (sourceBone.Tag != 0 && outputByTag.TryGetValue(sourceBone.Tag, out var existing))
                {
                    destination = existing;
                    reused = true;
                    result.ReusedBones++;
                }
                else
                {
                    destination = sourceBone.Clone();
                    destination.OriginalIndex = sourceBone.OriginalIndex >= 0 ? sourceBone.OriginalIndex : sourceBone.Index;
                    destination.Index = output.Bones.Count;
                    destination.ParentIndex = -1; // fixed in pass 2
                    destination.SourceSkeletonName = component.Name;
                    destination.AttachmentParentTag = component.ParentBoneTag;
                    output.Bones.Add(destination);
                    newlyAdded.Add(destination.Index);
                    result.AddedBones++;

                    if (destination.Tag != 0)
                    {
                        outputByTag[destination.Tag] = destination;
                    }
                }

                localToComposite[sourceBone.Index] = destination.Index;
                result.Sources.Add(new CompositeBoneSource
                {
                    SkeletonName = component.Name,
                    SourceBoneIndex = sourceBone.Index,
                    CompositeBoneIndex = destination.Index,
                    BoneTag = sourceBone.Tag,
                    ReusedExistingBone = reused,
                });
            }

            // Pass 2: fix parent indices only for newly-added bones. Existing/tag-reused bones
            // keep the hierarchy from the component that introduced them first.
            foreach (var sourceBone in component.Bones)
            {
                if (!localToComposite.TryGetValue(sourceBone.Index, out var compositeIndex)) continue;
                if (!newlyAdded.Contains(compositeIndex)) continue;

                var destination = output.Bones[compositeIndex];
                if (sourceBone.ParentIndex >= 0 && localToComposite.TryGetValue(sourceBone.ParentIndex, out var parentIndex))
                {
                    destination.ParentIndex = parentIndex;
                }
                else if (attachmentParent != null)
                {
                    destination.ParentIndex = attachmentParent.Index;
                }
                else
                {
                    destination.ParentIndex = -1;
                }

                // CodeX's RDR2 prefab composer rebases inverse bind poses when a component
                // is attached through ParentBoneTag. Preserve the same semantic in the IR.
                if (attachmentParent != null && destination.HasInverseBindTransform &&
                    attachmentParent.HasInverseBindTransform)
                {
                    destination.InverseBindTransform = attachmentParent.InverseBindTransform * destination.InverseBindTransform;
                    if (Matrix4x4.Invert(destination.InverseBindTransform, out var bind))
                    {
                        destination.BindTransform = bind;
                        destination.HasBindTransform = true;
                    }
                }
            }
        }
    }
}
