using CodeX.Games.CreatureBridge.IR;
using CodeX.Games.GTA5.RSC7;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace CodeX.Games.CreatureBridge.Geometry
{
    public class Gta5SkinWeightWriter
    {
        public Gta5SkinWriteReport Write(Rsc7DrawableGeometry geometry, IEnumerable<SkinVertexIR> vertices, int targetSkeletonBoneCount)
        {
            if (geometry == null) throw new ArgumentNullException(nameof(geometry));
            if (vertices == null) throw new ArgumentNullException(nameof(vertices));

            var source = vertices.OrderBy(x => x.VertexIndex).ToArray();
            if (source.Length != geometry.VertexCount)
                throw new InvalidOperationException($"Skin vertex count {source.Length} does not match geometry vertex count {geometry.VertexCount}.");

            var usedBones = source
                .SelectMany(x => x.Influences)
                .Where(x => x.Weight > 0)
                .Select(x => x.BoneIndex)
                .Distinct()
                .OrderBy(x => x)
                .ToArray();

            if (usedBones.Length == 0)
                throw new InvalidOperationException("No target skin influences remain after remapping.");
            if (usedBones.Length > 256)
                throw new InvalidOperationException($"GTA geometry requires {usedBones.Length} local bones, exceeding byte blend-index capacity (256).");
            foreach (var bone in usedBones)
            {
                if (bone < 0 || bone >= targetSkeletonBoneCount)
                    throw new InvalidOperationException($"Target bone index {bone} is outside skeleton range 0..{targetSkeletonBoneCount - 1}.");
                if (bone > ushort.MaxValue) throw new InvalidOperationException($"Target bone index {bone} exceeds GTA BoneIds storage.");
            }

            var localByGlobal = new Dictionary<int, int>();
            for (var i = 0; i < usedBones.Length; i++) localByGlobal[usedBones[i]] = i;
            geometry.BoneIds = new Rsc7RawArr<ushort>(usedBones.Select(x => (ushort)x).ToArray());
            geometry.BoneIdsCount = (ushort)usedBones.Length;

            var report = new Gta5SkinWriteReport { PaletteBoneCount = usedBones.Length };
            for (var v = 0; v < source.Length; v++)
            {
                if (source[v].VertexIndex != v)
                    throw new InvalidOperationException($"Skin vertex sequence is not dense at vertex {v}; got {source[v].VertexIndex}.");

                var influences = source[v].Influences
                    .Where(x => x.Weight > 0)
                    .OrderByDescending(x => x.Weight)
                    .ThenBy(x => x.BoneIndex)
                    .Take(4)
                    .ToArray();

                var ids = new int[4];
                var w = new float[4];
                for (var i = 0; i < influences.Length; i++)
                {
                    ids[i] = localByGlobal[influences[i].BoneIndex];
                    w[i] = influences[i].Weight;
                }
                var sum = w[0] + w[1] + w[2] + w[3];
                if (sum <= 1e-8f)
                {
                    report.ZeroWeightVertices++;
                    ids[0] = 0;
                    w[0] = 1;
                }
                else
                {
                    for (var i = 0; i < 4; i++) w[i] /= sum;
                }

                VertexSkinAccessor.WriteIndices(geometry, v, new Int4(ids[0], ids[1], ids[2], ids[3]));
                VertexSkinAccessor.WriteWeights(geometry, v, new Vector4(w[0], w[1], w[2], w[3]));
                report.VerticesWritten++;
            }
            return report;
        }
    }

    public class Gta5SkinWriteReport
    {
        public int VerticesWritten { get; set; }
        public int PaletteBoneCount { get; set; }
        public int ZeroWeightVertices { get; set; }
    }
}
