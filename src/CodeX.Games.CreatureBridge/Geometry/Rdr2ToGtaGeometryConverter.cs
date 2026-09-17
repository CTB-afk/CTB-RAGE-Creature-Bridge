using CodeX.Games.GTA5.RSC7;
using CodeX.Games.RDR2.RSC8;
using System;

namespace CodeX.Games.CreatureBridge.Geometry
{
    /// <summary>
    /// Converts RDR2 geometry into GTA V's fixed GTAV1 vertex declaration.
    /// Vertex semantics are preserved, while storage formats are normalized to
    /// the representation GTA expects for each semantic.
    /// </summary>
    public class Rdr2ToGtaGeometryConverter
    {
        public Rsc7DrawableGeometry Convert(Rsc8DrawableGeometry source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));

            var transcode = GtaVertexLayoutAdapter.Convert(source);
            var target = new Rsc7DrawableGeometry
            {
                ShaderID = source.ShaderID,
                AABB = source.AABB,
                BoundingBox = source.BoundingBox,
                BoundingSphere = source.BoundingSphere,
                VertexCount = source.VertexCount,
                VertexStride = transcode.VertexLayout.Stride,
                VertexLayout = transcode.VertexLayout,
                VertexData = transcode.VertexData,
                Indices = source.Indices == null ? null : (ushort[])source.Indices.Clone(),
                IsSkin = source.IsSkin,
                NonInterleaved = false,
            };

            target.IndexBuffer = new Rsc7Ptr<Rsc7IndexBuffer>(new Rsc7IndexBuffer(target.Indices));

            var vertexBuffer = new Rsc7VertexBuffer(
                target.VertexCount,
                target.VertexStride,
                0,
                target.VertexData,
                target.VertexLayout,
                Rsc7VertexDeclarationTypes.GTAV1);

            // The generic CodeX Rsc7VertexDeclaration(VertexLayout, type) constructor does
            // not reliably choose the correct repeated COLOR/TEXCOORD slots for every
            // engine layout. Use the explicit declaration produced by our semantic adapter.
            vertexBuffer.Layout = new Rsc7Ptr<Rsc7VertexDeclaration>(transcode.Declaration);
            target.VertexBuffer = new Rsc7Ptr<Rsc7VertexBuffer>(vertexBuffer);

            var roundTripLayout = vertexBuffer.Layout.Item?.GetEngineLayout();
            if (roundTripLayout == null ||
                roundTripLayout.Formats != target.VertexLayout.Formats ||
                roundTripLayout.Semantics != target.VertexLayout.Semantics)
            {
                throw new InvalidOperationException("Generated GTA V vertex declaration failed semantic round-trip validation.");
            }

            return target;
        }
    }
}
