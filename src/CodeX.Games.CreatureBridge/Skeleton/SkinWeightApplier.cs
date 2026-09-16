using CodeX.Games.CreatureBridge.IR;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CodeX.Games.CreatureBridge.Skeleton
{
    /// <summary>
    /// Applies a WeightRemapPlan to canonical vertex influences.
    /// Multiple source bones that collapse to one target are accumulated before
    /// influence limiting and normalization, avoiding silent weight loss.
    /// </summary>
    public class SkinWeightApplier
    {
        public WeightRemapResult Apply(
            IEnumerable<SkinVertexIR> sourceVertices,
            WeightRemapPlan plan,
            WeightRemapSettings settings = null)
        {
            if (sourceVertices == null) throw new ArgumentNullException(nameof(sourceVertices));
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            settings ??= new WeightRemapSettings();
            if (settings.MaxInfluencesPerVertex < 1) throw new ArgumentOutOfRangeException(nameof(settings.MaxInfluencesPerVertex));

            var result = new WeightRemapResult();
            foreach (var sourceVertex in sourceVertices)
            {
                if (sourceVertex == null) continue;
                var outputVertex = new SkinVertexIR { VertexIndex = sourceVertex.VertexIndex };
                var weightsByTarget = new Dictionary<int, float>();

                foreach (var influence in sourceVertex.Influences)
                {
                    if (influence == null || influence.Weight <= 0) continue;
                    result.InputInfluences++;

                    if (!plan.SourceToTarget.TryGetValue(influence.BoneIndex, out var remap))
                    {
                        result.UnresolvedInfluences++;
                        result.UnresolvedWeight += influence.Weight;
                        if (settings.KeepUnresolvedAsError)
                        {
                            result.Errors.Add(
                                $"Vertex {sourceVertex.VertexIndex}: source bone {influence.BoneIndex} has no target mapping " +
                                $"for weight {influence.Weight:F6}.");
                        }
                        continue;
                    }

                    if (weightsByTarget.TryGetValue(remap.TargetBoneIndex, out var existing))
                    {
                        weightsByTarget[remap.TargetBoneIndex] = existing + influence.Weight;
                        result.CollapsedInfluences++;
                    }
                    else
                    {
                        weightsByTarget[remap.TargetBoneIndex] = influence.Weight;
                    }
                }

                var selected = weightsByTarget
                    .Where(x => x.Value >= settings.MinimumWeight)
                    .OrderByDescending(x => x.Value)
                    .ThenBy(x => x.Key)
                    .ToList();

                if (selected.Count > settings.MaxInfluencesPerVertex)
                {
                    result.DroppedInfluences += selected.Count - settings.MaxInfluencesPerVertex;
                    selected = selected.Take(settings.MaxInfluencesPerVertex).ToList();
                }

                var total = selected.Sum(x => x.Value);
                foreach (var pair in selected)
                {
                    var weight = pair.Value;
                    if (settings.Renormalize && total > 1e-8f) weight /= total;
                    outputVertex.Influences.Add(new SkinInfluenceIR
                    {
                        BoneIndex = pair.Key,
                        Weight = weight,
                    });
                    result.OutputInfluences++;
                }

                if (sourceVertex.Influences.Count > 0 && outputVertex.Influences.Count == 0)
                {
                    result.Errors.Add($"Vertex {sourceVertex.VertexIndex}: all skin influences were lost during remap.");
                }

                result.Vertices.Add(outputVertex);
            }

            return result;
        }
    }
}
