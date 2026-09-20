using CodeX.Games.CreatureBridge.IR;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CodeX.Games.CreatureBridge.Validation
{
    public static class SkinRoundTripValidator
    {
        public static SkinRoundTripReport Compare(
            IReadOnlyList<SkinVertexIR> expected,
            IReadOnlyList<SkinVertexIR> actual,
            float tolerance = 0.006f)
        {
            if (expected == null) throw new ArgumentNullException(nameof(expected));
            if (actual == null) throw new ArgumentNullException(nameof(actual));
            var report = new SkinRoundTripReport();
            if (expected.Count != actual.Count)
            {
                report.Errors.Add($"Vertex count mismatch: expected {expected.Count}, actual {actual.Count}.");
                return report;
            }

            for (var i = 0; i < expected.Count; i++)
            {
                var a = Collapse(expected[i]);
                var b = Collapse(actual[i]);
                var bones = a.Keys.Concat(b.Keys).Distinct();
                foreach (var bone in bones)
                {
                    a.TryGetValue(bone, out var ew);
                    b.TryGetValue(bone, out var aw);
                    var error = MathF.Abs(ew - aw);
                    if (error > report.MaxWeightError) report.MaxWeightError = error;
                    if (error > tolerance)
                        report.Errors.Add($"Vertex {i}, bone {bone}: expected {ew:F6}, actual {aw:F6}, error {error:F6}.");
                }
            }
            return report;
        }

        private static Dictionary<int, float> Collapse(SkinVertexIR vertex)
        {
            var result = new Dictionary<int, float>();
            if (vertex == null) return result;
            foreach (var influence in vertex.Influences)
            {
                if (influence == null || influence.Weight <= 0) continue;
                result.TryGetValue(influence.BoneIndex, out var current);
                result[influence.BoneIndex] = current + influence.Weight;
            }
            return result;
        }
    }

    public class SkinRoundTripReport
    {
        public float MaxWeightError { get; set; }
        public List<string> Errors { get; } = new();
        public bool Success => Errors.Count == 0;
    }
}
