using CodeX.Games.CreatureBridge.IR;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CodeX.Games.CreatureBridge.Validation
{
    public class SkeletonInvariantValidator
    {
        public List<string> Validate(SkeletonIR skeleton)
        {
            var errors = new List<string>();
            if (skeleton == null)
            {
                errors.Add("Skeleton is null.");
                return errors;
            }

            var duplicateIndices = skeleton.Bones.GroupBy(x => x.Index).Where(x => x.Count() > 1).ToArray();
            foreach (var group in duplicateIndices)
                errors.Add($"Duplicate bone index {group.Key}.");

            var duplicateTags = skeleton.Bones
                .Where(x => x.Tag != 0)
                .GroupBy(x => x.Tag)
                .Where(x => x.Count() > 1)
                .ToArray();
            foreach (var group in duplicateTags)
                errors.Add($"Duplicate non-zero bone tag 0x{group.Key:X4} ({group.Count()} bones).");

            var indices = new HashSet<int>(skeleton.Bones.Select(x => x.Index));
            foreach (var bone in skeleton.Bones)
            {
                if (bone.ParentIndex >= 0 && !indices.Contains(bone.ParentIndex))
                    errors.Add($"Bone {bone.Index} '{bone.Name}' references missing parent {bone.ParentIndex}.");

                if (!IsFinite(bone.Position.X) || !IsFinite(bone.Position.Y) || !IsFinite(bone.Position.Z))
                    errors.Add($"Bone {bone.Index} '{bone.Name}' has non-finite position.");

                if (!IsFinite(bone.Rotation.X) || !IsFinite(bone.Rotation.Y) ||
                    !IsFinite(bone.Rotation.Z) || !IsFinite(bone.Rotation.W))
                    errors.Add($"Bone {bone.Index} '{bone.Name}' has non-finite rotation.");
            }

            DetectCycles(skeleton, errors);
            return errors;
        }

        private static void DetectCycles(SkeletonIR skeleton, List<string> errors)
        {
            var byIndex = skeleton.BuildIndexMap();
            foreach (var bone in skeleton.Bones)
            {
                var seen = new HashSet<int>();
                var current = bone;
                while (current != null && current.ParentIndex >= 0)
                {
                    if (!seen.Add(current.Index))
                    {
                        errors.Add($"Hierarchy cycle detected from bone {bone.Index} '{bone.Name}'.");
                        break;
                    }
                    if (!byIndex.TryGetValue(current.ParentIndex, out current)) break;
                }
            }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
