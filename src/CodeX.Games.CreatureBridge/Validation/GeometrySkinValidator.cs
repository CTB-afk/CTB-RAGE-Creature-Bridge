using CodeX.Games.CreatureBridge.Geometry;
using CodeX.Core.Engine;
using System.Collections.Generic;

namespace CodeX.Games.CreatureBridge.Validation
{
    public static class GeometrySkinValidator
    {
        public static List<string> Validate(Mesh mesh)
        {
            var errors = new List<string>();
            if (mesh == null)
            {
                errors.Add("Mesh is null.");
                return errors;
            }

            if (mesh.VertexLayout == null) errors.Add("Vertex layout is null.");
            if (mesh.VertexData == null) errors.Add("Vertex data is null.");
            if (mesh.VertexCount <= 0) errors.Add("Vertex count is zero.");

            if (mesh.VertexLayout != null && mesh.VertexData != null)
            {
                var expected = mesh.VertexCount * mesh.VertexLayout.Stride;
                if (mesh.VertexData.Length != expected)
                    errors.Add($"Vertex data length {mesh.VertexData.Length} != expected {expected}.");
                if (!VertexSkinAccessor.TryFindSemantic(mesh, VertexSkinAccessor.BlendWeightsSemantic, out _))
                    errors.Add("Missing BLENDWEIGHTS semantic.");
                if (!VertexSkinAccessor.TryFindSemantic(mesh, VertexSkinAccessor.BlendIndicesSemantic, out _))
                    errors.Add("Missing BLENDINDICES semantic.");
            }

            return errors;
        }
    }
}
