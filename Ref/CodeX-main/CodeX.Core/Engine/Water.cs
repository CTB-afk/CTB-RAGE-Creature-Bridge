using CodeX.Core.Numerics;
using CodeX.Core.Shaders;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using MI = System.Runtime.CompilerServices.MethodImplAttribute;
using MO = System.Runtime.CompilerServices.MethodImplOptions;

namespace CodeX.Core.Engine
{
    public class Water
    {
        public WaterOcean Ocean;


        public void Update(float elapsed)
        {
            Ocean?.Update(elapsed);
        }

    }

    public class WaterOcean : Entity
    {
        public float PlanetRadius = 6000000.0f;//sea level radius


        public WaterOcean()
        {
            CreateTiles();//maybe move this
        }


        public void CreateTiles()
        {

            var sealeveloffset = new Vector3(0, 0, -0.5f); //base sea level position in level space
            var refpos = new Vector3(0, 0, 1);
            var maxsiz = 0.1f;
            var minsiz = 0.0001f;
            var splitd = 4.0f;
            var splitstack = new Stack<BoundingBox>();
            var posadj = new Dictionary<Vector3, Vector3>();//adjusted vertex positions to stitch gaps
            var tiles = new List<BoundingBox>();
            var verts = new List<ShapeVertex>();
            var inds = new List<ushort>();

            var facemin = new[] { new Vector3(-1,-1, 1), new Vector3(-1, 1, 1), new Vector3( 1, 1, 1), new Vector3( 1,-1, 1), new Vector3(-1,-1, 1), new Vector3(-1, 1,-1) };
            var facemax = new[] { new Vector3( 1, 1, 1), new Vector3( 1, 1,-1), new Vector3( 1,-1,-1), new Vector3(-1,-1,-1), new Vector3(-1, 1,-1), new Vector3( 1,-1,-1) };
            var facepxs = new[] { new Vector3( 1, 0, 0), new Vector3( 1, 0, 0), new Vector3( 0, 1, 0), new Vector3( 1, 0, 0), new Vector3( 0, 1, 0), new Vector3( 1, 0, 0) };
            var facepys = new[] { new Vector3( 0, 1, 0), new Vector3( 0, 0, 1), new Vector3( 0, 0, 1), new Vector3( 0, 0, 1), new Vector3( 0, 0, 1), new Vector3( 0, 1, 0) };
            for (int f = 0; f < 6; f++)
            {
                var facebox = new BoundingBox(facemin[f], facemax[f]);
                var facepx = facepxs[f];
                var facepy = facepys[f];
                splitstack.Push(facebox);
                while (splitstack.Count > 0)
                {
                    var tile = splitstack.Pop();
                    var splitcen = tile.Center;
                    var r = tile.Size.Length() * 0.5f;
                    var d = (Vector3.Normalize(splitcen) - refpos).Length();
                    var rd = d / r;
                    if ((r > maxsiz) || ((rd < splitd) && (r > minsiz)))
                    {
                        var splitsz = tile.Size * 0.5f;
                        var splitpx = splitsz * facepx;
                        var splitpy = splitsz * facepy;
                        splitstack.Push(new BoundingBox(tile.Minimum, splitcen));
                        splitstack.Push(new BoundingBox(splitcen - splitpy, splitcen + splitpx));
                        splitstack.Push(new BoundingBox(splitcen, tile.Maximum));
                        splitstack.Push(new BoundingBox(splitcen - splitpx, splitcen + splitpy));
                    }
                    else
                    {
                        tiles.Add(tile);
                        var ts = tile.Size;
                        var b1 = tile.Minimum;
                        var b2 = b1 + ts * facepx;
                        var b3 = tile.Maximum;
                        var b4 = b1 + ts * facepy;
                        var n1 = Vector3.Normalize(b1);
                        var n2 = Vector3.Normalize(b2);
                        var n3 = Vector3.Normalize(b3);
                        var n4 = Vector3.Normalize(b4);
                        var c1 = (b1 + b2) * 0.5f;
                        var c2 = (b2 + b3) * 0.5f;
                        var c3 = (b3 + b4) * 0.5f;
                        var c4 = (b4 + b1) * 0.5f;
                        var v1 = (n1 + n2) * 0.5f;
                        var v2 = (n2 + n3) * 0.5f;
                        var v3 = (n3 + n4) * 0.5f;
                        var v4 = (n4 + n1) * 0.5f;
                        posadj[c1] = v1;
                        posadj[c2] = v2;
                        posadj[c3] = v3;
                        posadj[c4] = v4;
                    }
                }
                for (int i = 0; i < tiles.Count; i++)
                {
                    var tile = tiles[i];
                    var ts = tile.Size;
                    var b1 = tile.Minimum;
                    var b2 = b1 + ts * facepx;
                    var b3 = tile.Maximum;
                    var b4 = b1 + ts * facepy;
                    var n1 = Vector3.Normalize(b1);
                    var n2 = Vector3.Normalize(b2);
                    var n3 = Vector3.Normalize(b3);
                    var n4 = Vector3.Normalize(b4);
                    if (!posadj.TryGetValue(b1, out var pc1)) pc1 = n1;
                    if (!posadj.TryGetValue(b2, out var pc2)) pc2 = n2;
                    if (!posadj.TryGetValue(b3, out var pc3)) pc3 = n3;
                    if (!posadj.TryGetValue(b4, out var pc4)) pc4 = n4;
                    var p1 = (pc1 - refpos) * PlanetRadius + sealeveloffset;
                    var p2 = (pc2 - refpos) * PlanetRadius + sealeveloffset;
                    var p3 = (pc3 - refpos) * PlanetRadius + sealeveloffset;
                    var p4 = (pc4 - refpos) * PlanetRadius + sealeveloffset;
                    var t1 = new Vector2(Vector3.Dot(b1, facepx), Vector3.Dot(b1, facepy));
                    var t2 = new Vector2(Vector3.Dot(b2, facepx), Vector3.Dot(b2, facepy));
                    var t3 = new Vector2(Vector3.Dot(b3, facepx), Vector3.Dot(b3, facepy));
                    var t4 = new Vector2(Vector3.Dot(b4, facepx), Vector3.Dot(b4, facepy));
                    var x1 = Vector3.Normalize(Vector3.Cross(n1, facepy));
                    var x2 = Vector3.Normalize(Vector3.Cross(n2, facepy));
                    var x3 = Vector3.Normalize(Vector3.Cross(n3, facepy));
                    var x4 = Vector3.Normalize(Vector3.Cross(n4, facepy));
                    var c1 = new Colour(Noise.RandVec((uint)i), 1);
                    var v1 = new ShapeVertex(new Vector4(p1, 1), n1, c1, t1, x1);
                    var v2 = new ShapeVertex(new Vector4(p2, 1), n2, c1, t2, x2);
                    var v3 = new ShapeVertex(new Vector4(p3, 1), n3, c1, t3, x3);
                    var v4 = new ShapeVertex(new Vector4(p4, 1), n4, c1, t4, x4);
                    var id = verts.Count;
                    verts.Add(v1);
                    verts.Add(v2);
                    verts.Add(v3);
                    verts.Add(v4);
                    inds.Add((ushort)(id + 0));
                    inds.Add((ushort)(id + 1));
                    inds.Add((ushort)(id + 2));
                    inds.Add((ushort)(id + 2));
                    inds.Add((ushort)(id + 3));
                    inds.Add((ushort)(id + 0));
                }
                tiles.Clear();
                posadj.Clear();
            }

            var shape = Shape.Create("Ocean", verts.ToArray(), inds.ToArray());
            var piece = new Piece(shape, PlanetRadius * 10);
            var model = piece.AllModels[0];
            model.RenderInEnvmapView = false;
            model.RenderInShadowView = false;
            shape.SetCoreShader<RefractShader>(ShaderBucket.Translucency);
            SetPiece(piece);
            UpdateBounds();
        }



        public void Update(float elapsed)
        {

        }






    }

}
