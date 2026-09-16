using CodeX.Games.GTA5.RSC7;
using CodeX.Games.RDR2.RSC8;
using System;

namespace CodeX.Games.CreatureBridge.Geometry
{
    /// <summary>
    /// First static geometry bridge. Converts RDR2's engine-normalized vertex buffer into
    /// GTA V's interleaved RSC7 vertex-buffer representation. Shader translation is handled later.
    /// </summary>
    public class Rdr2ToGtaGeometryConverter
    {
        public Rsc7DrawableGeometry Convert(Rsc8DrawableGeometry source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            var data = VertexBufferTranscoder.ToInterleaved(source, out var layout);

            var target = new Rsc7DrawableGeometry
            {
                ShaderID = source.ShaderID,
                AABB = source.AABB,
                BoundingBox = source.BoundingBox,
                BoundingSphere = source.BoundingSphere,
                VertexCount = source.VertexCount,
                VertexStride = layout.Stride,
                VertexLayout = layout,
                VertexData = data,
                Indices = source.Indices == null ? null : (ushort[])source.Indices.Clone(),
                IsSkin = source.IsSkin,
            };

            target.IndexBuffer = new Rsc7Ptr<Rsc7IndexBuffer>(new Rsc7IndexBuffer(target.Indices));
            var vertexBuffer = new Rsc7VertexBuffer(
                target.VertexCount,
                target.VertexStride,
                0,
                target.VertexData,
                target.VertexLayout,
                Rsc7VertexDeclarationTypes.GTAV1);
            var roundTripLayout = vertexBuffer.Layout.Item?.GetEngineLayout();
            if (roundTripLayout == null || roundTripLayout.Formats != target.VertexLayout.Formats ||
                roundTripLayout.Semantics != target.VertexLayout.Semantics)
            {
                throw new InvalidOperationException("RDR2 vertex layout cannot be represented exactly by GTA V GTAV1 declaration.");
            }
            target.VertexBuffer = new Rsc7Ptr<Rsc7VertexBuffer>(vertexBuffer);
            return target;
        }
    }
}
