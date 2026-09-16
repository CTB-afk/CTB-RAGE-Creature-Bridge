using CodeX.Games.CreatureBridge.IR;
using CodeX.Games.GTA5.RSC7;
using System;
using System.Collections.Generic;

namespace CodeX.Games.CreatureBridge.Geometry
{
    /// <summary>
    /// Decodes a GTA V geometry's local BoneIds palette back into global skeleton bone indices.
    /// Used for validation after writing converted weights.
    /// </summary>
    public class Gta5SkinWeightReader
    {
        public List<SkinVertexIR> Extract(Rsc7DrawableGeometry geometry)
        {
            if (geometry == null) throw new ArgumentNullException(nameof(geometry));
            var palette = geometry.BoneIds.Items;
            if (palette == null || palette.Length == 0)
                throw new InvalidOperationException("GTA geometry has no BoneIds palette.");

            var result = new List<SkinVertexIR>(geometry.VertexCount);
            for (var v = 0; v < geometry.VertexCount; v++)
            {
                var weights = VertexSkinAccessor.ReadWeights(geometry, v);
                var indices = VertexSkinAccessor.ReadIndices(geometry, v);
                var vertex = new SkinVertexIR { VertexIndex = v };
                Add(vertex, indices.X, weights.X, palette);
                Add(vertex, indices.Y, weights.Y, palette);
                Add(vertex, indices.Z, weights.Z, palette);
                Add(vertex, indices.W, weights.W, palette);
                result.Add(vertex);
            }
            return result;
        }

        private static void Add(SkinVertexIR vertex, int localIndex, float weight, ushort[] palette)
        {
            if (weight <= 0.000001f) return;
            if ((uint)localIndex >= (uint)palette.Length)
                throw new InvalidOperationException($"Vertex {vertex.VertexIndex}: GTA blend index {localIndex} exceeds BoneIds palette ({palette.Length}).");
            vertex.Influences.Add(new SkinInfluenceIR
            {
                BoneIndex = palette[localIndex],
                Weight = weight,
            });
        }
    }
}
