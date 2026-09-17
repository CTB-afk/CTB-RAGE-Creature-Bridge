using CodeX.Games.CreatureBridge.IR;
using CodeX.Games.RDR2.RSC8;
using System;
using System.Collections.Generic;

namespace CodeX.Games.CreatureBridge.Geometry
{
    public class Rdr2SkinWeightExtractor
    {
        public List<SkinVertexIR> Extract(Rsc8DrawableModel model, Rsc8DrawableGeometry geometry, SkeletonIR sourceSkeleton)
        {
            if (model == null) throw new ArgumentNullException(nameof(model));
            if (geometry == null) throw new ArgumentNullException(nameof(geometry));
            if (sourceSkeleton == null) throw new ArgumentNullException(nameof(sourceSkeleton));
            if (model.HasSkin != 1) throw new InvalidOperationException("RDR2 model is not marked as skinned.");

            var paletteTags = model.BoneMapping.Items;
            if (paletteTags == null || paletteTags.Length == 0)
                throw new InvalidOperationException("RDR2 skinned model has no BoneMapping palette.");
            if (sourceSkeleton.Bones.Count == 0)
                throw new InvalidOperationException("RDR2 source skeleton has no bones.");

            var skeletonByTag = sourceSkeleton.BuildTagMap();
            var paletteToSkeleton = new int[paletteTags.Length];
            for (var i = 0; i < paletteTags.Length; i++)
            {
                var tag = paletteTags[i];
                if (tag == 0)
                {
                    paletteToSkeleton[i] = 0;
                    continue;
                }

                if (!skeletonByTag.TryGetValue(tag, out var bone))
                    throw new InvalidOperationException($"RDR2 BoneMapping tag 0x{tag:X4} is absent from composed source skeleton.");
                paletteToSkeleton[i] = bone.Index;
            }

            var weightSets = VertexSkinAccessor.CountSemanticOccurrences(geometry, VertexSkinAccessor.BlendWeightsSemantic);
            var indexSets = VertexSkinAccessor.CountSemanticOccurrences(geometry, VertexSkinAccessor.BlendIndicesSemantic);
            if (weightSets == 0)
                throw new InvalidOperationException("RDR2 skinned geometry has no BLENDWEIGHTS semantic.");
            if (indexSets == 0)
                throw new InvalidOperationException("RDR2 skinned geometry has no BLENDINDICES semantic.");
            if (weightSets != indexSets)
                throw new InvalidOperationException(
                    $"RDR2 skin set mismatch: {weightSets} BLENDWEIGHTS set(s), {indexSets} BLENDINDICES set(s).");
            if (weightSets > 4)
                throw new NotSupportedException($"RDR2 geometry exposes {weightSets} skin sets; expected at most 4.");

            var result = new List<SkinVertexIR>(geometry.VertexCount);
            for (var v = 0; v < geometry.VertexCount; v++)
            {
                var vertex = new SkinVertexIR { VertexIndex = v };
                for (var set = 0; set < weightSets; set++)
                {
                    var weights = VertexSkinAccessor.ReadWeights(geometry, v, set);
                    var indices = VertexSkinAccessor.ReadIndices(geometry, v, set);
                    AddInfluence(vertex, indices.X, weights.X, paletteToSkeleton);
                    AddInfluence(vertex, indices.Y, weights.Y, paletteToSkeleton);
                    AddInfluence(vertex, indices.Z, weights.Z, paletteToSkeleton);
                    AddInfluence(vertex, indices.W, weights.W, paletteToSkeleton);
                }
                result.Add(vertex);
            }
            return result;
        }

        private static void AddInfluence(SkinVertexIR vertex, int paletteIndex, float weight, int[] paletteToSkeleton)
        {
            if (weight <= 0.000001f) return;
            if ((uint)paletteIndex >= (uint)paletteToSkeleton.Length)
                throw new InvalidOperationException($"Vertex {vertex.VertexIndex}: blend index {paletteIndex} exceeds RDR2 BoneMapping palette ({paletteToSkeleton.Length}).");
            vertex.Influences.Add(new SkinInfluenceIR
            {
                BoneIndex = paletteToSkeleton[paletteIndex],
                Weight = weight,
            });
        }
    }
}
