using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using CodeX.Core.Numerics;
using CodeX.Core.Physics;
using CodeX.Core.Shaders;
using CodeX.Core.Utilities;

namespace CodeX.Core.Engine
{
    public class Shape : Mesh
    {
        public Collider Collider;//optional
        public static VertexLayout ShapeVertexLayout = new VertexLayout("PNCTX");

        public Shape(string vertexLayout = null)
        {
            VertexLayout = (vertexLayout != null) ? new VertexLayout(vertexLayout) : ShapeVertexLayout;
            VertexStride = VertexLayout.Stride;
        }

        public void SetVertices(Vector4[] v)
        {
            if (v == null) return;
            var count = v.Length;
            var data = new byte[count * VertexStride];
            for (int i = 0; i < count; i++)
            {
                BufferUtil.WriteVector4(data, i * VertexStride, ref v[i]);
            }
            VertexData = data;
            VertexCount = count;
        }
        public void SetVertices(ShapeVertex[] v)
        {
            if (v == null) return;
            VertexData = BufferUtil.GetByteArray(v);
            VertexCount = v.Length;
        }
        public void SetIndices(ushort[] i)
        {
            Indices = i;
        }

        public static Shape Create(string name, ShapeVertex[] verts, ushort[] inds)
        {
            var shape = new Shape();
            shape.Name = name;
            shape.SetDefaultShader();
            shape.SetVertices(verts);
            shape.SetIndices(inds);
            shape.UpdateBounds();
            shape.BuildBVH();
            return shape;
        }
        public static Shape Create(string name, Vector4[] verts, ushort[] inds)
        {
            var shape = new Shape("P");
            shape.Name = name;
            shape.SetDefaultShader();//maybe need a different shader?
            shape.SetVertices(verts);
            shape.SetIndices(inds);
            shape.UpdateBounds();
            shape.BuildBVH();
            return shape;
        }
        public static Shape CreatePart(EditablePartShape shape, Vector3 size, uint rgba)
        {
            switch (shape)
            {
                case EditablePartShape.Box: return CreateBox(size, rgba);
                case EditablePartShape.Sphere: return CreateSphere(3, false, size.X, rgba);
                case EditablePartShape.Capsule: return CreateCapsule(4, false, size.X, size.Y, true, rgba);
                case EditablePartShape.Cylinder: return CreateCylinder(4, false, size.X, size.Y, true, rgba);
                case EditablePartShape.ConeLight: return CreateConeLight(3, false, size.X, size.Y);
                case EditablePartShape.Cone: return CreateCone(3, false, size.X, size.Y, rgba);
                default: return null;
            }
        }
        public static Shape CreateBox(Vector3 size, uint rgba = 0xFFFFFFFF, float density = 0.0f, Matrix3x4? matrix = null)
        {

            var p = size*0.5f;
            var n = -size*0.5f;
            var colour = Colour.FromRgba(rgba);

            var verts = new[]
            {
                //-Z face
                new ShapeVertex(new Vector4(n.X,n.Y,n.Z,1), new Vector3(0,0,-1), colour, new Vector2(0,0), new Vector3(1,0,0)),
                new ShapeVertex(new Vector4(p.X,n.Y,n.Z,1), new Vector3(0,0,-1), colour, new Vector2(1,0), new Vector3(1,0,0)),
                new ShapeVertex(new Vector4(n.X,p.Y,n.Z,1), new Vector3(0,0,-1), colour, new Vector2(0,1), new Vector3(1,0,0)),
                new ShapeVertex(new Vector4(p.X,p.Y,n.Z,1), new Vector3(0,0,-1), colour, new Vector2(1,1), new Vector3(1,0,0)),
                //+Z face
                new ShapeVertex(new Vector4(n.X,n.Y,p.Z,1), new Vector3(0,0, 1), colour, new Vector2(1,0), new Vector3(1,0,0)),
                new ShapeVertex(new Vector4(p.X,n.Y,p.Z,1), new Vector3(0,0, 1), colour, new Vector2(0,0), new Vector3(1,0,0)),
                new ShapeVertex(new Vector4(n.X,p.Y,p.Z,1), new Vector3(0,0, 1), colour, new Vector2(1,1), new Vector3(1,0,0)),
                new ShapeVertex(new Vector4(p.X,p.Y,p.Z,1), new Vector3(0,0, 1), colour, new Vector2(0,1), new Vector3(1,0,0)),
                //-Y face
                new ShapeVertex(new Vector4(n.X,n.Y,n.Z,1), new Vector3(0,-1,0), colour, new Vector2(0,1), new Vector3(1,0,0)),
                new ShapeVertex(new Vector4(p.X,n.Y,n.Z,1), new Vector3(0,-1,0), colour, new Vector2(1,1), new Vector3(1,0,0)),
                new ShapeVertex(new Vector4(n.X,n.Y,p.Z,1), new Vector3(0,-1,0), colour, new Vector2(0,0), new Vector3(1,0,0)),
                new ShapeVertex(new Vector4(p.X,n.Y,p.Z,1), new Vector3(0,-1,0), colour, new Vector2(1,0), new Vector3(1,0,0)),
                //+Y face
                new ShapeVertex(new Vector4(n.X,p.Y,n.Z,1), new Vector3(0, 1,0), colour, new Vector2(1,1), new Vector3(1,0,0)),
                new ShapeVertex(new Vector4(p.X,p.Y,n.Z,1), new Vector3(0, 1,0), colour, new Vector2(0,1), new Vector3(1,0,0)),
                new ShapeVertex(new Vector4(n.X,p.Y,p.Z,1), new Vector3(0, 1,0), colour, new Vector2(1,0), new Vector3(1,0,0)),
                new ShapeVertex(new Vector4(p.X,p.Y,p.Z,1), new Vector3(0, 1,0), colour, new Vector2(0,0), new Vector3(1,0,0)),
                //-X face
                new ShapeVertex(new Vector4(n.X,n.Y,n.Z,1), new Vector3(-1,0,0), colour, new Vector2(0,0), new Vector3(0,1,0)),
                new ShapeVertex(new Vector4(n.X,p.Y,n.Z,1), new Vector3(-1,0,0), colour, new Vector2(1,0), new Vector3(0,1,0)),
                new ShapeVertex(new Vector4(n.X,n.Y,p.Z,1), new Vector3(-1,0,0), colour, new Vector2(0,1), new Vector3(0,1,0)),
                new ShapeVertex(new Vector4(n.X,p.Y,p.Z,1), new Vector3(-1,0,0), colour, new Vector2(1,1), new Vector3(0,1,0)),
                //+X face
                new ShapeVertex(new Vector4(p.X,n.Y,n.Z,1), new Vector3( 1,0,0), colour, new Vector2(0,1), new Vector3(0,1,0)),
                new ShapeVertex(new Vector4(p.X,p.Y,n.Z,1), new Vector3( 1,0,0), colour, new Vector2(1,1), new Vector3(0,1,0)),
                new ShapeVertex(new Vector4(p.X,n.Y,p.Z,1), new Vector3( 1,0,0), colour, new Vector2(0,0), new Vector3(0,1,0)),
                new ShapeVertex(new Vector4(p.X,p.Y,p.Z,1), new Vector3( 1,0,0), colour, new Vector2(1,0), new Vector3(0,1,0)),
            };

            var inds = new ushort[]
            {
                0,2,1,1,2,3,
                4,5,6,5,7,6,
                8,9,10,9,11,10,
                12,14,13,13,14,15,
                16,18,17,17,18,19,
                20,21,22,21,23,22
            };

            if (matrix.HasValue)
            {
                TransformVertices(verts, matrix.Value);
            }

            var shape = Create("Box", verts, inds);

            if (density != 0)
            {
                var coll = new Collider(ColliderType.Box);
                coll.PartSize = size;
                coll.Mass = size.X * size.Y * size.Z * density * 1000.0f;
                coll.PartTransform = matrix.HasValue ? matrix.Value : Matrix3x4.Identity;
                coll.ComputeBodyInertia();
                shape.Collider = coll;
            }

            return shape;
        }
        public static Shape CreateCapsule(int detail = 4, bool invert = false, float radius = 1.0f, float length = 0.0f, bool recenter = false, uint rgba = 0xFFFFFFFF, Matrix3x4? matrix = null, float density = 0.0f)
        {
            var colour = Colour.FromRgba(rgba);
            var verts = new List<Vector4>();
            //var vdict = new Dictionary<Vector4, int>();
            var curtris = new List<MeshTriangle>();
            //var nxttris = new List<MeshTriangle>();

            var yoff = recenter ? length * -0.5f : 0.0f;

            verts.Add(new Vector4(0.0f, -1.0f, 0.0f, 0.0f));//top end
            verts.Add(new Vector4(0.0f, 1.0f, 0.0f, 1.0f));//bottom end

            //detail = nlats each hemisphere
            //nlons = detail*4

            int nlats = detail;
            int nlons = detail * 4;
            int firstlat = 1 - nlats;
            int lastlat = nlats - 1;
            int lastlon = nlons - 1;
            int vertsperlon = 2 + (nlats - 1) * 2;
            float latrng = 1.0f / (detail);
            float lonrng = 1.0f / (nlons);
            float halfpi = (float)(0.5 * Math.PI);
            float twopi = (float)(2.0 * Math.PI);

            for (int lon = 0; lon < nlons; lon++)
            {
                float tlon = lon * lonrng;
                float rlon = tlon * twopi;
                float lonx = MathF.Sin(rlon);
                float lonz = MathF.Cos(rlon);
                for (int lat = firstlat; lat < nlats; lat++)
                {
                    float tlat = lat * latrng;
                    float rlat = tlat * halfpi;
                    float laty = MathF.Sin(rlat);
                    float latxz = MathF.Cos(rlat);
                    float hemi = (lat > 0) ? 1.0f : 0.0f;

                    verts.Add(new Vector4(lonx * latxz, laty, lonz * latxz, hemi));

                    if (lat == 0)
                    {
                        verts.Add(new Vector4(lonx * latxz, laty, lonz * latxz, 1.0f)); //split at the "equator"
                    }
                }
            }

            for (int lon = 0; lon < nlons; lon++)
            {
                int i0 = 2 + lon * vertsperlon;//top row
                int i1 = i0 + vertsperlon;
                int i2 = i1 - 1;//bottom row
                int i3 = i2 + vertsperlon;

                if (lon == lastlon)
                {
                    i1 = 2;
                    i3 = 1 + vertsperlon;
                }

                curtris.Add(new MeshTriangle(0, i1, i0)); //top cap triangles

                for (int lat = firstlat; lat <= lastlat; lat++)
                {
                    int offs = lat - firstlat;
                    int f1 = i0 + offs;
                    int f2 = f1 + vertsperlon;
                    int f3 = f1 + 1;
                    if (lon == lastlon)
                    {
                        f2 = 2 + offs;
                    }
                    int f4 = f2 + 1;
                    curtris.Add(new MeshTriangle(f1, f2, f3));
                    curtris.Add(new MeshTriangle(f3, f2, f4)); //fill the rest
                }

                curtris.Add(new MeshTriangle(1, i2, i3)); //bottom cap triangles


            }


            #region cube version (unfinished)
            /* cube version
             
            verts.Add(new Vector4(-1.0f, 0.0f, 0.0f, 0.0f));
            verts.Add(new Vector4(1.0f, 0.0f, 0.0f, 0.0f));
            verts.Add(new Vector4(0.0f, -1.0f, 0.0f, 0.0f));
            verts.Add(new Vector4(0.0f, 1.0f, 0.0f, 1.0f));//bottom end
            verts.Add(new Vector4(0.0f, 0.0f, -1.0f, 0.0f));
            verts.Add(new Vector4(0.0f, 0.0f, 1.0f, 0.0f));

            verts.Add(new Vector4(-1.0f, 0.0f, 0.0f, 1.0f));//0==6  - bottom equator split
            verts.Add(new Vector4(1.0f, 0.0f, 0.0f, 1.0f));//1==7
            verts.Add(new Vector4(0.0f, 0.0f, -1.0f, 1.0f));//4==8
            verts.Add(new Vector4(0.0f, 0.0f, 1.0f, 1.0f));//5==9

            curtris.Add(new MeshTriangle(0, 4, 2));
            curtris.Add(new MeshTriangle(4, 1, 2));
            curtris.Add(new MeshTriangle(1, 5, 2));
            curtris.Add(new MeshTriangle(5, 0, 2));

            curtris.Add(new MeshTriangle(8, 6, 3));//split halves - Y axis
            curtris.Add(new MeshTriangle(7, 8, 3));
            curtris.Add(new MeshTriangle(9, 7, 3));
            curtris.Add(new MeshTriangle(6, 9, 3));

            for (int i = 0; i < verts.Count; i++)
            {
                vdict[verts[i]] = i;
            }


            for (int i = 0; i < detail; i++)
            {
                nxttris.Clear();
                foreach (var tri in curtris)
                {
                    Vector4 v1 = verts[tri.v1];
                    Vector4 v2 = verts[tri.v2];
                    Vector4 v3 = verts[tri.v3];
                    Vector4 s1 = new Vector4(Vector3.Normalize((v1 + v2).XYZ()), v1.W);
                    Vector4 s2 = new Vector4(Vector3.Normalize((v2 + v3).XYZ()), v1.W);
                    Vector4 s3 = new Vector4(Vector3.Normalize((v3 + v1).XYZ()), v1.W);
                    int i1, i2, i3;
                    if (!vdict.TryGetValue(s1, out i1))
                    {
                        i1 = verts.Count;
                        verts.Add(s1);
                        vdict[s1] = i1;
                    }
                    if (!vdict.TryGetValue(s2, out i2))
                    {
                        i2 = verts.Count;
                        verts.Add(s2);
                        vdict[s2] = i2;
                    }
                    if (!vdict.TryGetValue(s3, out i3))
                    {
                        i3 = verts.Count;
                        verts.Add(s3);
                        vdict[s3] = i3;
                    }
                    nxttris.Add(new MeshTriangle(tri.v1, i1, i3));
                    nxttris.Add(new MeshTriangle(tri.v2, i2, i1));
                    nxttris.Add(new MeshTriangle(tri.v3, i3, i2));
                    nxttris.Add(new MeshTriangle(i1, i2, i3));
                }
                var cur = curtris;
                curtris = nxttris;
                nxttris = cur;
            }
            */
            #endregion


            var vdata = new ShapeVertex[verts.Count];
            for (int i = 0; i < verts.Count; i++)
            {
                var v = verts[i];
                vdata[i] = new ShapeVertex(new Vector4((v.XYZ() * radius) + new Vector3(0, (v.W * length) + yoff, 0), v.W), v.XYZ(), colour);
            }

            var idata = new ushort[curtris.Count * 3];
            for (int i = 0; i < curtris.Count; i++)
            {
                var tri = curtris[i];
                var ii = i * 3;
                idata[ii] = ((ushort)tri.Index1);
                idata[ii+1] = ((ushort)(invert ? tri.Index3 : tri.Index2));
                idata[ii+2] = ((ushort)(invert ? tri.Index2 : tri.Index3));
            }

            if (matrix.HasValue)
            {
                TransformVertices(vdata, matrix.Value);
            }

            var shape = Create("Capsule", vdata, idata);

            if (density != 0)
            {
                var coll = new Collider(ColliderType.Capsule);
                coll.PartSize = new Vector3(radius, length, 0);
                coll.Mass = (((4.0f / 3.0f) * FloatUtil.Pi * radius * radius * radius) + (FloatUtil.Pi * radius * radius * length)) * density * 1000.0f;
                coll.ComputeBodyInertia();
                shape.Collider = coll;
            }

            return shape;
        }
        public static Shape CreateCone(int detail = 4, bool invert = false, float radius = 1.0f, float height = 0.0f, uint rgba = 0xFFFFFFFF)
        {
            var verts = new List<ShapeVertex>();
            var inds = new List<ushort>();
            var colour = Colour.FromRgba(rgba);
            var segments = detail * 8;
            var pointround = 0.0001f;
            var pointcap = false;
            var botnorm = -Vector3.UnitZ;
            var botcen = Vector3.Zero;

            //bottom cap
            verts.Add(new ShapeVertex(new Vector4(botcen, 1), botnorm, colour, Vector2.Zero, Vector3.UnitX));
            for (int i = 0; i < segments; i++)
            {
                var fi = (float)i / segments;
                var ai = fi * FloatUtil.TwoPi;
                var hn = new Vector3(MathF.Sin(ai), MathF.Cos(ai), 0.0f);
                var hp = hn * radius;
                verts.Add(new ShapeVertex(new Vector4(botcen + hp, 1), botnorm, colour, new Vector2(hn.X, hn.Y), Vector3.UnitX));
                var i00 = (ushort)(1 + i);
                var i01 = (ushort)(1 + ((i + 1) % segments));
                inds.Add(0);
                inds.Add(invert ? i01 : i00);
                inds.Add(invert ? i00 : i01);
            }
            //cone
            var ibase = verts.Count;
            var top = new Vector3(0, 0, height);
            var top1 = new Vector3(0, 0, height - height * pointround);
            var subs = Math.Max(segments / 4, 1);//split the cone into smaller quads to improve shading
            var subs1 = subs + 1;
            for (int i = 0; i < segments; i++)
            {
                var fi = (float)i / segments;
                var hn = new Vector3(verts[1 + i].Texcoord, 0);
                var hp = hn * radius;
                var hq = hp * pointround;
                var hx = Vector3.Normalize(top - (botcen + hp));
                var hy = Vector3.Normalize(Vector3.Cross(hn, Vector3.UnitZ));
                var vn = Vector3.Normalize(Vector3.Cross(hx, hy));
                var p0 = botcen + hp;
                var p1 = top1 + hq;
                var t0 = new Vector2(fi, 0.0f);
                var t1 = new Vector2(fi, 1.0f);
                for (int j = 0; j < subs1; j++)
                {
                    var fj = MathF.Pow((float)j / subs, 0.333f);
                    var p = Vector3.Lerp(p0, p1, fj);
                    var t = Vector2.Lerp(t0, t1, fj);
                    verts.Add(new ShapeVertex(new Vector4(p, 1), vn, colour, t, hy));
                }
                var i0 = ibase + (i * subs1);
                var i1 = ibase + (((i + 1) % segments) * subs1);
                for (int j = 0; j < subs; j++)
                {
                    var i00 = (ushort)(i0 + j);
                    var i10 = (ushort)(i1 + j);
                    var i01 = (ushort)(i00 + 1);
                    var i11 = (ushort)(i10 + 1);
                    inds.Add(i00);
                    inds.Add(invert ? i10 : i01);
                    inds.Add(invert ? i01 : i10);
                    inds.Add(invert ? i01 : i10);
                    inds.Add(invert ? i10 : i01);
                    inds.Add(i11);
                }
            }
            if (pointcap)
            {
                //"rounded" point to try avoid degenerate tris
                var ibase1 = (ushort)(verts.Count);
                verts.Add(new ShapeVertex(new Vector4(top, 1), Vector3.UnitZ, colour, Vector2.Zero, Vector3.UnitX));
                for (int i = 0; i < segments; i++)
                {
                    var i0 = (ushort)(ibase + (i * subs1) + subs);
                    var i1 = (ushort)(ibase + (((i + 1) % segments) * subs1) + subs);
                    inds.Add(ibase1);
                    inds.Add(invert ? i0 : i1);
                    inds.Add(invert ? i1 : i0);
                }
            }

            return Create("Cone", verts.ToArray(), inds.ToArray());
        }
        public static Shape CreateConeLight(int detail = 3, bool invert = false, float radius = 1.0f, float height = 0.0f)
        {
            var tris = new List<Matrix3x4>();
            var newtris = new List<Matrix3x4>();//let's just use a matrix struct to hold 3 triangle corners
            var curtris = new List<Matrix3x4>();

            curtris.Clear();//"cone" triangles
            curtris.Add(new Matrix3x4(new Vector4(0, 0, 0, 0), new Vector4(-radius, 0, height, 1), new Vector4(0, -radius, height, 1)));
            curtris.Add(new Matrix3x4(new Vector4(0, 0, 0, 0), new Vector4(0, radius, height, 1), new Vector4(-radius, 0, height, 1)));
            curtris.Add(new Matrix3x4(new Vector4(0, 0, 0, 0), new Vector4(radius, 0, height, 1), new Vector4(0, radius, height, 1)));
            curtris.Add(new Matrix3x4(new Vector4(0, 0, 0, 0), new Vector4(0, -radius, height, 1), new Vector4(radius, 0, height, 1)));
            for (int i = 0; i < detail; i++)
            {
                foreach (var tri in curtris)
                {
                    var v1 = tri.Row1;
                    var v2 = tri.Row2;
                    var v3 = tri.Row3;
                    var v4 = new Vector4(Vector3.Normalize((v2 + v3).XYZ() * 0.5f), 1);
                    newtris.Add(new Matrix3x4(v1, v2, v4));
                    newtris.Add(new Matrix3x4(v1, v4, v3));
                }
                curtris = newtris;
                newtris = new List<Matrix3x4>();
            }
            tris.AddRange(curtris);

            curtris.Clear();//hemisphere triangles
            curtris.Add(new Matrix3x4(new Vector4(0, 0, radius + height, 1), new Vector4(0, -radius, height, 1), new Vector4(-radius, 0, height, 1)));
            curtris.Add(new Matrix3x4(new Vector4(0, 0, radius + height, 1), new Vector4(-radius, 0, height, 1), new Vector4(0, radius, height, 1)));
            curtris.Add(new Matrix3x4(new Vector4(0, 0, radius + height, 1), new Vector4(0, radius, height, 1), new Vector4(radius, 0, height, 1)));
            curtris.Add(new Matrix3x4(new Vector4(0, 0, radius + height, 1), new Vector4(radius, 0, height, 1), new Vector4(0, -radius, height, 1)));
            for (int i = 0; i < detail; i++)
            {
                foreach (var tri in curtris)
                {
                    var v1 = tri.Row1;
                    var v2 = tri.Row2;
                    var v3 = tri.Row3;
                    var v4 = new Vector4(Vector3.Normalize((v1 + v2).XYZ() * 0.5f), 1);
                    var v5 = new Vector4(Vector3.Normalize((v2 + v3).XYZ() * 0.5f), 1);
                    var v6 = new Vector4(Vector3.Normalize((v3 + v1).XYZ() * 0.5f), 1);
                    newtris.Add(new Matrix3x4(v1, v4, v6));
                    newtris.Add(new Matrix3x4(v4, v2, v5));
                    newtris.Add(new Matrix3x4(v4, v5, v6));
                    newtris.Add(new Matrix3x4(v6, v5, v3));
                }
                curtris = newtris;
                newtris = new List<Matrix3x4>();
            }
            tris.AddRange(curtris);


            var verts = new List<Vector4>();
            var vdict = new Dictionary<Vector4, int>();
            var idata = new List<ushort>();
            ushort addVert(Vector4 v)
            {
                if (vdict.TryGetValue(v, out int i)) return (ushort)i;
                var n = verts.Count;
                verts.Add(v);
                vdict[v] = n;
                return (ushort)n;
            }
            foreach (var tri in tris)
            {
                idata.Add(addVert(tri.Row1));
                idata.Add(addVert(invert ? tri.Row3 : tri.Row2));
                idata.Add(addVert(invert ? tri.Row2 : tri.Row3));
            }

            return Create("ConeLight", verts.ToArray(), idata.ToArray());
        }
        public static Shape CreateCube(bool signed = true, bool invert = false, float size = 1.0f, uint rgba = 0xFFFFFFFF, Matrix3x4? matrix = null)
        {

            var p = size;
            var n = signed ? -size : 0.0f;
            var colour = Colour.FromRgba(rgba);

            var verts = new[]
            {
                //-Z face
                new ShapeVertex(new Vector4(n,n,n,1), new Vector3(0,0,-1), colour, new Vector2(0,0), new Vector3(1,0,0)),
                new ShapeVertex(new Vector4(p,n,n,1), new Vector3(0,0,-1), colour, new Vector2(1,0), new Vector3(1,0,0)),
                new ShapeVertex(new Vector4(n,p,n,1), new Vector3(0,0,-1), colour, new Vector2(0,1), new Vector3(1,0,0)),
                new ShapeVertex(new Vector4(p,p,n,1), new Vector3(0,0,-1), colour, new Vector2(1,1), new Vector3(1,0,0)),
                //+Z face
                new ShapeVertex(new Vector4(n,n,p,1), new Vector3(0,0, 1), colour, new Vector2(1,0), new Vector3(1,0,0)),
                new ShapeVertex(new Vector4(p,n,p,1), new Vector3(0,0, 1), colour, new Vector2(0,0), new Vector3(1,0,0)),
                new ShapeVertex(new Vector4(n,p,p,1), new Vector3(0,0, 1), colour, new Vector2(1,1), new Vector3(1,0,0)),
                new ShapeVertex(new Vector4(p,p,p,1), new Vector3(0,0, 1), colour, new Vector2(0,1), new Vector3(1,0,0)),
                //-Y face
                new ShapeVertex(new Vector4(n,n,n,1), new Vector3(0,-1,0), colour, new Vector2(0,1), new Vector3(1,0,0)),
                new ShapeVertex(new Vector4(p,n,n,1), new Vector3(0,-1,0), colour, new Vector2(1,1), new Vector3(1,0,0)),
                new ShapeVertex(new Vector4(n,n,p,1), new Vector3(0,-1,0), colour, new Vector2(0,0), new Vector3(1,0,0)),
                new ShapeVertex(new Vector4(p,n,p,1), new Vector3(0,-1,0), colour, new Vector2(1,0), new Vector3(1,0,0)),
                //+Y face
                new ShapeVertex(new Vector4(n,p,n,1), new Vector3(0, 1,0), colour, new Vector2(1,1), new Vector3(1,0,0)),
                new ShapeVertex(new Vector4(p,p,n,1), new Vector3(0, 1,0), colour, new Vector2(0,1), new Vector3(1,0,0)),
                new ShapeVertex(new Vector4(n,p,p,1), new Vector3(0, 1,0), colour, new Vector2(1,0), new Vector3(1,0,0)),
                new ShapeVertex(new Vector4(p,p,p,1), new Vector3(0, 1,0), colour, new Vector2(0,0), new Vector3(1,0,0)),
                //-X face
                new ShapeVertex(new Vector4(n,n,n,1), new Vector3(-1,0,0), colour, new Vector2(0,0), new Vector3(0,1,0)),
                new ShapeVertex(new Vector4(n,p,n,1), new Vector3(-1,0,0), colour, new Vector2(1,0), new Vector3(0,1,0)),
                new ShapeVertex(new Vector4(n,n,p,1), new Vector3(-1,0,0), colour, new Vector2(0,1), new Vector3(0,1,0)),
                new ShapeVertex(new Vector4(n,p,p,1), new Vector3(-1,0,0), colour, new Vector2(1,1), new Vector3(0,1,0)),
                //+X face
                new ShapeVertex(new Vector4(p,n,n,1), new Vector3( 1,0,0), colour, new Vector2(0,1), new Vector3(0,1,0)),
                new ShapeVertex(new Vector4(p,p,n,1), new Vector3( 1,0,0), colour, new Vector2(1,1), new Vector3(0,1,0)),
                new ShapeVertex(new Vector4(p,n,p,1), new Vector3( 1,0,0), colour, new Vector2(0,0), new Vector3(0,1,0)),
                new ShapeVertex(new Vector4(p,p,p,1), new Vector3( 1,0,0), colour, new Vector2(1,0), new Vector3(0,1,0)),
            };

            var inds = invert ? new ushort[] 
            {
                0,1,2,1,3,2,
                4,6,5,5,6,7,
                8,10,9,9,10,11,
                12,13,14,13,15,14,
                16,17,18,17,19,18,
                20,22,21,21,22,23
            }
             : new ushort[]
            {
                0,2,1,1,2,3,
                4,5,6,5,7,6,
                8,9,10,9,11,10,
                12,14,13,13,14,15,
                16,18,17,17,18,19,
                20,21,22,21,23,22
            };

            if (matrix.HasValue)
            {
                TransformVertices(verts, matrix.Value);
            }

            return Create("Cube", verts, inds);
        }
        public static Shape CreateCylinder(int detail = 4, bool invert = false, float radius = 1.0f, float height = 0.0f, bool recenter = false, uint rgba = 0xFFFFFFFF, Matrix3x4? matrix = null, float density = 0.0f)
        {
            var colour = Colour.FromRgba(rgba);
            var verts = new List<ShapeVertex>();
            var curtris = new List<MeshTriangle>();

            var yoff = recenter ? height * 0.5f : 0.0f;
            var topy = yoff - height;
            var boty = yoff;

            verts.Add(new ShapeVertex(new Vector4(0.0f, topy, 0.0f, 0.0f), new Vector3(0.0f, -1.0f, 0.0f), colour));//top end (translated by VS!)
            verts.Add(new ShapeVertex(new Vector4(0.0f, boty, 0.0f, 1.0f), new Vector3(0.0f, 1.0f, 0.0f), colour));//bottom end

            int nlons = detail * 4;
            int lastlon = nlons - 1;
            float latrng = 1.0f / (detail);
            float lonrng = 1.0f / (nlons);
            float twopi = (float)(2.0 * Math.PI);

            for (int lon = 0; lon < nlons; lon++)
            {
                float tlon = lon * lonrng;
                float rlon = tlon * twopi;
                float lonx = MathF.Sin(rlon);
                float lonz = MathF.Cos(rlon);

                verts.Add(new ShapeVertex(new Vector4(lonx*radius, topy, lonz*radius, 0.0f), new Vector3(0.0f, -1.0f, 0.0f), colour));//0//top normal
                verts.Add(new ShapeVertex(new Vector4(lonx*radius, topy, lonz*radius, 0.0f), new Vector3(lonx, 0.0f, lonz), colour));//1//side normal
                verts.Add(new ShapeVertex(new Vector4(lonx*radius, boty, lonz*radius, 1.0f), new Vector3(lonx, 0.0f, lonz), colour));//2//side normal
                verts.Add(new ShapeVertex(new Vector4(lonx*radius, boty, lonz*radius, 1.0f), new Vector3(0.0f, 1.0f, 0.0f), colour));//3//bottom normal
            }

            for (int lon = 0; lon < nlons; lon++)
            {
                int i0 = 2 + lon * 4;// vertsperlon;//top row
                int i1 = i0 + 4;// vertsperlon;
                int i2 = i0 + 3;//bottom row
                int i3 = i2 + 4;// vertsperlon;
                int f1 = i0 + 1;
                int f2 = f1 + 4;// vertsperlon;

                if (lon == lastlon)
                {
                    i1 = 2;
                    i3 = 5;// 1 + vertsperlon;
                    f2 = 3;// + offs;
                }

                curtris.Add(new MeshTriangle(0, i1, i0)); //top cap triangles
                curtris.Add(new MeshTriangle(f1, f2, f1 + 1));
                curtris.Add(new MeshTriangle(f1 + 1, f2, f2 + 1)); //fill the rest
                curtris.Add(new MeshTriangle(1, i2, i3)); //bottom cap triangles
            }



            var vdata = verts.ToArray();

            var idata = new ushort[curtris.Count * 3];
            for (int i = 0; i < curtris.Count; i++)
            {
                var tri = curtris[i];
                var ii = i * 3;
                idata[ii] = ((ushort)tri.Index1);
                idata[ii + 1] = ((ushort)(invert ? tri.Index3 : tri.Index2));
                idata[ii + 2] = ((ushort)(invert ? tri.Index2 : tri.Index3));
            }

            if (matrix.HasValue)
            {
                TransformVertices(vdata, matrix.Value);
            }

            var shape = Create("Cylinder", vdata, idata);

            if (density != 0)
            {
                var coll = new Collider(ColliderType.Cylinder);
                coll.PartSize = new Vector3(radius, height, 0);
                coll.Mass = (FloatUtil.Pi * radius * radius * height) * density * 1000.0f;
                coll.ComputeBodyInertia();
                shape.Collider = coll;
            }

            return shape;
        }
        public static Shape CreateCylinder2(int detail = 4, bool invert = false, float radius = 0.01f, float height = 1.0f, uint rgba = 0xFFFFFFFF, Matrix3x4? matrix = null)
        {
            //this version is aligned along the Z axis, and matches the line part of CreateArrow
            var verts = new List<ShapeVertex>();
            var inds = new List<ushort>();
            var colour = Colour.FromRgba(rgba);

            //cylinder sides
            var sidebot = Vector3.Zero;
            var sidetop = new Vector3(0, 0, height);
            for (int i = 0; i < detail; i++)
            {
                var fi = (float)i / detail;
                var ai = fi * FloatUtil.TwoPi;
                var ln = new Vector3(MathF.Sin(ai), MathF.Cos(ai), 0.0f);
                var lt = Vector3.Cross(ln, Vector3.UnitZ);
                var lp = ln * radius;
                verts.Add(new ShapeVertex(new Vector4(sidebot + lp, 1), ln, colour, new Vector2(fi, 0.0f), lt));
                verts.Add(new ShapeVertex(new Vector4(sidetop + lp, 1), ln, colour, new Vector2(fi, 1.0f), lt));
                var i00 = (ushort)(i * 2);
                var i01 = (ushort)(i00 + 1);
                var i10 = (ushort)(((i + 1) % detail) * 2);
                var i11 = (ushort)(i10 + 1);
                inds.Add(i00);
                inds.Add(invert ? i10 : i01);
                inds.Add(invert ? i01 : i10);
                inds.Add(invert ? i01 : i10);
                inds.Add(invert ? i10 : i01);
                inds.Add(i11);
            }
            //bottom cap
            var bnrm = -Vector3.UnitZ;
            var ibot = verts.Count;
            var ibot1 = ibot + 1;
            verts.Add(new ShapeVertex(new Vector4(sidebot, 1), bnrm, colour, Vector2.Zero, Vector3.UnitX));
            for (int i = 0; i < detail; i++)
            {
                var v = verts[i * 2];
                var vn = v.Normal;
                v.Normal = bnrm;
                v.Texcoord = new Vector2(vn.X, vn.Y);
                v.Tangent = Vector3.UnitX;
                verts.Add(v);
                var i00 = (ushort)(ibot1 + i);
                var i01 = (ushort)(ibot1 + ((i + 1) % detail));
                inds.Add((ushort)ibot);
                inds.Add(invert ? i01 : i00);
                inds.Add(invert ? i00 : i01);
            }
            //top cap
            var tnrm = Vector3.UnitZ;
            var itop = verts.Count;
            var itop1 = itop + 1;
            verts.Add(new ShapeVertex(new Vector4(sidetop, 1), tnrm, colour, Vector2.Zero, Vector3.UnitX));
            for (int i = 0; i < detail; i++)
            {
                var v = verts[i * 2 + 1];
                var vn = v.Normal;
                v.Normal = tnrm;
                v.Texcoord = new Vector2(vn.X, vn.Y);
                v.Tangent = Vector3.UnitX;
                verts.Add(v);
                var i00 = (ushort)(itop1 + i);
                var i01 = (ushort)(itop1 + ((i + 1) % detail));
                inds.Add((ushort)itop);
                inds.Add(invert ? i00 : i01);
                inds.Add(invert ? i01 : i00);
            }

            var varr = verts.ToArray();
            if (matrix.HasValue)
            {
                TransformVertices(varr, matrix.Value);
            }

            return Create("Arrow", varr, inds.ToArray());
        }
        public static Shape CreateDisc(int segments = 30, bool invert = false, float radius = 1.0f)
        {
            var verts = new List<ShapeVertex>();
            var inds = new List<ushort>();
            verts.Add(new ShapeVertex(Vector4.Zero, Vector3.UnitZ, new Vector2(0.5f,0.5f), Vector3.UnitX));
            float incr = MathF.PI * 2.0f / segments;
            for (int i = 0; i < segments; i++)
            {
                var a = incr * i;
                var px = MathF.Sin(a);
                var py = MathF.Cos(a);
                verts.Add(new ShapeVertex(new Vector4(px, py, 0, 1)*radius, Vector3.UnitZ, new Vector2(px,py)*0.5f+new Vector2(0.5f), Vector3.UnitX));
            }
            for (int i = 0; i < segments; i++)
            {
                var ci = (ushort)((i == 0) ? segments : i);
                var ni = (ushort)(i + 1);
                inds.Add(0);
                inds.Add(invert ? ni : ci);
                inds.Add(invert ? ci : ni);
            }

            return Create("Disc", verts.ToArray(), inds.ToArray());
        }
        public static Shape CreateQuad(bool signed = true, bool invert = false, float size = 1.0f)
        {
            var p = size;
            var n = signed ? -size : 0.0f;
            var nz = invert ? 1.0f : -1.0f;
            var tp = signed ? 0.0f : 1.0f;
            var tn = signed ? 1.0f : 0.0f;
            var verts = new[]
            {
                new ShapeVertex(new Vector4(n,n,0,1), new Vector3(0,0,nz), new Vector2(0,tn), Vector3.UnitX),
                new ShapeVertex(new Vector4(p,n,0,1), new Vector3(0,0,nz), new Vector2(1,tn), Vector3.UnitX),
                new ShapeVertex(new Vector4(n,p,0,1), new Vector3(0,0,nz), new Vector2(0,tp), Vector3.UnitX),
                new ShapeVertex(new Vector4(p,p,0,1), new Vector3(0,0,nz), new Vector2(1,tp), Vector3.UnitX),
            };
            var inds = invert ? new ushort[] 
            {
                0,1,2,1,3,2
            }
             : new ushort[]
            {
                0,2,1,1,2,3
            };

            return Create("Quad", verts, inds);
        }
        public static Shape CreateSphere(int detail = 4, bool invert = false, float radius = 1.0f, uint rgba = 0xFFFFFFFF, float density = 0.0f)
        {
            var colour = Colour.FromRgba(rgba);
            var verts = new List<Vector3>();
            var vdict = new Dictionary<Vector3, int>();
            var curtris = new List<MeshTriangle>();
            var nxttris = new List<MeshTriangle>();

            verts.Add(new Vector3(-1.0f, 0.0f, 0.0f));
            verts.Add(new Vector3(1.0f, 0.0f, 0.0f));
            verts.Add(new Vector3(0.0f, -1.0f, 0.0f));
            verts.Add(new Vector3(0.0f, 1.0f, 0.0f));
            verts.Add(new Vector3(0.0f, 0.0f, -1.0f));
            verts.Add(new Vector3(0.0f, 0.0f, 1.0f));
            curtris.Add(new MeshTriangle(0, 4, 2));
            curtris.Add(new MeshTriangle(4, 1, 2));
            curtris.Add(new MeshTriangle(1, 5, 2));
            curtris.Add(new MeshTriangle(5, 0, 2));
            curtris.Add(new MeshTriangle(4, 0, 3));
            curtris.Add(new MeshTriangle(1, 4, 3));
            curtris.Add(new MeshTriangle(5, 1, 3));
            curtris.Add(new MeshTriangle(0, 5, 3));

            for (int i = 0; i < verts.Count; i++)
            {
                vdict[verts[i]] = i;
            }

            for (int i = 0; i < detail; i++)
            {
                nxttris.Clear();
                foreach (var tri in curtris)
                {
                    Vector3 v1 = verts[tri.Index1];
                    Vector3 v2 = verts[tri.Index2];
                    Vector3 v3 = verts[tri.Index3];
                    Vector3 s1 = Vector3.Normalize(v1 + v2);
                    Vector3 s2 = Vector3.Normalize(v2 + v3);
                    Vector3 s3 = Vector3.Normalize(v3 + v1);
                    int i1, i2, i3;
                    if (!vdict.TryGetValue(s1, out i1))
                    {
                        i1 = verts.Count;
                        verts.Add(s1);
                        vdict[s1] = i1;
                    }
                    if (!vdict.TryGetValue(s2, out i2))
                    {
                        i2 = verts.Count;
                        verts.Add(s2);
                        vdict[s2] = i2;
                    }
                    if (!vdict.TryGetValue(s3, out i3))
                    {
                        i3 = verts.Count;
                        verts.Add(s3);
                        vdict[s3] = i3;
                    }
                    nxttris.Add(new MeshTriangle(tri.Index1, i1, i3));
                    nxttris.Add(new MeshTriangle(tri.Index2, i2, i1));
                    nxttris.Add(new MeshTriangle(tri.Index3, i3, i2));
                    nxttris.Add(new MeshTriangle(i1, i2, i3));
                }
                var cur = curtris;
                curtris = nxttris;
                nxttris = cur;
            }


            var vdata = new ShapeVertex[verts.Count];
            for (int i = 0; i < verts.Count; i++)
            {
                var v = verts[i];
                vdata[i] = new ShapeVertex(new Vector4(v * radius, 1), v, colour);//TODO: correct texcoord and tangent
            }

            var idata = new ushort[curtris.Count * 3];
            for (int i = 0; i < curtris.Count; i++)
            {
                var tri = curtris[i];
                var ii = i * 3;
                idata[ii] = ((ushort)tri.Index1);
                idata[ii + 1] = ((ushort)(invert ? tri.Index3 : tri.Index2));
                idata[ii + 2] = ((ushort)(invert ? tri.Index2 : tri.Index3));
            }

            var shape = Create("Sphere", vdata, idata);

            if (density != 0)
            {
                var coll = new Collider(ColliderType.Sphere);
                coll.PartSize = new Vector3(radius, 0, 0);
                coll.Mass = (4.0f / 3.0f) * FloatUtil.Pi * radius * radius * radius * density * 1000.0f;
                coll.ComputeBodyInertia();
                shape.Collider = coll;
            }

            return shape;
        }
        public static Shape CreateTorus(int segments1 = 50, int segments2 = 30, bool invert = false, float radius1 = 1.0f, float radius2 = 0.5f, uint rgba = 0xFFFFFFFF, Matrix3x4? matrix = null)
        {
            var vc = segments1 * segments2;
            var ic = vc * 6;
            var colour = Colour.FromRgba(rgba);
            var verts = new ShapeVertex[vc];
            var inds = new ushort[ic];

            for (int x = 0; x < segments1; x++)
            {
                var fx = (float)x / segments1;
                var ax = fx * FloatUtil.TwoPi;
                var dx = new Vector3(MathF.Sin(ax), MathF.Cos(ax), 0.0f);
                var px = dx * radius1;
                var tx = Vector3.Cross(dx, Vector3.UnitZ);
                var ix = x * segments2;
                for (int y = 0; y < segments2; y++)
                {
                    var vi = ix + y;
                    var ii = vi * 6;
                    var fy = (float)y / segments2;
                    var ay = fy * FloatUtil.TwoPi;
                    var dy = new Vector3(MathF.Sin(ay), MathF.Cos(ay), 0.0f);
                    var n = dx * dy.X + Vector3.UnitZ * dy.Y;
                    var p = px + n * radius2;
                    verts[vi].Position = new Vector4(p, 1);
                    verts[vi].Normal = Vector3.Normalize(n);
                    verts[vi].Colour = colour;
                    verts[vi].Texcoord = new Vector2(fx, fy);
                    verts[vi].Tangent = tx;
                    var v00 = (ushort)vi;
                    var v01 = (ushort)(ix + (y + 1) % segments2);
                    var v10 = (ushort)((v00 + segments2) % vc);
                    var v11 = (ushort)((v01 + segments2) % vc);
                    inds[ii + 0] = v00;
                    inds[ii + 1] = invert ? v01 : v10;
                    inds[ii + 2] = invert ? v10 : v01;
                    inds[ii + 3] = invert ? v10 : v01;
                    inds[ii + 4] = invert ? v01 : v10;
                    inds[ii + 5] = v11;
                }
            }

            if (matrix.HasValue)
            {
                TransformVertices(verts, matrix.Value);
            }

            return Create("Torus", verts, inds);
        }
        public static Shape CreateArrow(int linedetail = 4, int headdetail = 4, bool invert = false, float length = 1.0f, float lineradius = 0.01f, float headlength = 0.1f, float headradius = 0.25f, uint rgba = 0xFFFFFFFF, Matrix3x4? matrix = null)
        {
            var verts = new List<ShapeVertex>();
            var inds = new List<ushort>();
            var colour = Colour.FromRgba(rgba);
            var headround = 0.0001f;
            var headcap = false;

            //cylinder for the line
            var linebot = Vector3.Zero;
            var linetop = new Vector3(0, 0, length - headlength);
            for (int i = 0; i < linedetail; i++)
            {
                var fi = (float)i / linedetail;
                var ai = fi * FloatUtil.TwoPi;
                var ln = new Vector3(MathF.Sin(ai), MathF.Cos(ai), 0.0f);
                var lt = Vector3.Cross(ln, Vector3.UnitZ);
                var lp = ln * lineradius;
                verts.Add(new ShapeVertex(new Vector4(linebot + lp, 1), ln, colour, new Vector2(fi, 0.0f), lt));
                verts.Add(new ShapeVertex(new Vector4(linetop + lp, 1), ln, colour, new Vector2(fi, 1.0f), lt));
                var i00 = (ushort)(i * 2);
                var i01 = (ushort)(i00 + 1);
                var i10 = (ushort)(((i + 1) % linedetail) * 2);
                var i11 = (ushort)(i10 + 1);
                inds.Add(i00);
                inds.Add(invert ? i10 : i01);
                inds.Add(invert ? i01 : i10);
                inds.Add(invert ? i01 : i10);
                inds.Add(invert ? i10 : i01);
                inds.Add(i11);
            }
            //line bottom cap
            var cnrm = -Vector3.UnitZ;
            var ibot = verts.Count;
            var ibot1 = ibot + 1;
            verts.Add(new ShapeVertex(new Vector4(linebot, 1), cnrm, colour, Vector2.Zero, Vector3.UnitX));
            for (int i = 0; i < linedetail; i++)
            {
                var v = verts[i * 2];
                var vn = v.Normal;
                v.Normal = cnrm;
                v.Texcoord = new Vector2(vn.X, vn.Y);
                v.Tangent = Vector3.UnitX;
                verts.Add(v);
                var i00 = (ushort)(ibot1 + i);
                var i01 = (ushort)(ibot1 + ((i + 1) % linedetail));
                inds.Add((ushort)ibot);
                inds.Add(invert ? i01 : i00);
                inds.Add(invert ? i00 : i01);
            }
            //arrow bottom cap
            var itop = verts.Count;
            var itop1 = itop + 1;
            verts.Add(new ShapeVertex(new Vector4(linetop, 1), cnrm, colour, Vector2.Zero, Vector3.UnitX));
            for (int i = 0; i < headdetail; i++)
            {
                var fi = (float)i / headdetail;
                var ai = fi * FloatUtil.TwoPi;
                var hn = new Vector3(MathF.Sin(ai), MathF.Cos(ai), 0.0f);
                var hp = hn * headradius;
                verts.Add(new ShapeVertex(new Vector4(linetop + hp, 1), cnrm, colour, new Vector2(hn.X, hn.Y), Vector3.UnitX));
                var i00 = (ushort)(itop1 + i);
                var i01 = (ushort)(itop1 + ((i + 1) % headdetail));
                inds.Add((ushort)itop);
                inds.Add(invert ? i01 : i00);
                inds.Add(invert ? i00 : i01);
            }
            //arrow head
            var ihead = verts.Count;
            var headtop = new Vector3(0, 0, length);
            var headtop1 = new Vector3(0, 0, length - headlength * headround);
            var headsubs = Math.Max(headdetail / 4, 1);//split the cone into smaller quads to improve shading
            var headsubs1 = headsubs + 1;
            for (int i = 0; i < headdetail; i++)
            {
                var fi = (float)i / headdetail;
                var hn = new Vector3(verts[itop1 + i].Texcoord, 0);
                var hp = hn * headradius;
                var hq = hp * headround;
                var hx = Vector3.Normalize(headtop - (linetop + hp));
                var hy = Vector3.Normalize(Vector3.Cross(hn, Vector3.UnitZ));
                var vn = Vector3.Normalize(Vector3.Cross(hx, hy));
                var p0 = linetop + hp;
                var p1 = headtop1 + hq;
                var t0 = new Vector2(fi, 0.0f);
                var t1 = new Vector2(fi, 1.0f);
                for (int j = 0; j < headsubs1; j++)
                {
                    var fj = MathF.Pow((float)j / headsubs, 0.333f);
                    var p = Vector3.Lerp(p0, p1, fj);
                    var t = Vector2.Lerp(t0, t1, fj);
                    verts.Add(new ShapeVertex(new Vector4(p, 1), vn, colour, t, hy));
                }
                var i0 = ihead + (i * headsubs1);
                var i1 = ihead + (((i + 1) % headdetail) * headsubs1);
                for (int j = 0; j < headsubs; j++)
                {
                    var i00 = (ushort)(i0 + j);
                    var i10 = (ushort)(i1 + j);
                    var i01 = (ushort)(i00 + 1);
                    var i11 = (ushort)(i10 + 1);
                    inds.Add(i00);
                    inds.Add(invert ? i10 : i01);
                    inds.Add(invert ? i01 : i10);
                    inds.Add(invert ? i01 : i10);
                    inds.Add(invert ? i10 : i01);
                    inds.Add(i11);
                }
            }
            if (headcap)
            {
                //"rounded" point to try avoid degenerate tris
                var ihead1 = (ushort)(verts.Count);
                verts.Add(new ShapeVertex(new Vector4(headtop, 1), Vector3.UnitZ, colour, Vector2.Zero, Vector3.UnitX));
                for (int i = 0; i < headdetail; i++)
                {
                    var i0 = (ushort)(ihead + (i * headsubs1) + headsubs);
                    var i1 = (ushort)(ihead + (((i + 1) % headdetail) * headsubs1) + headsubs);
                    inds.Add(ihead1);
                    inds.Add(invert ? i0 : i1);
                    inds.Add(invert ? i1 : i0);
                }
            }

            var varr = verts.ToArray();
            if (matrix.HasValue)
            {
                TransformVertices(varr, matrix.Value);
            }

            return Create("Arrow", varr, inds.ToArray());
        }
        public static Shape CreateTriPrism(Vector3 size, bool invert = false, uint rgba = 0xFFFFFFFF, Matrix3x4? matrix = null)
        {
            var verts = new List<ShapeVertex>();
            var inds = new List<ushort>();
            var colour = Colour.FromRgba(rgba);

            var sx = size.X;
            var sy = size.Y;
            var sz = size.Z;
            var nu = Vector3.UnitZ;
            var nd = -nu;
            var nx = -Vector3.UnitX;
            var ny = -Vector3.UnitY;
            var tx = Vector3.UnitX;
            var th = Vector3.Normalize(new Vector3(0, sy, 0) - new Vector3(sx, 0, 0));
            var nh = Vector3.Normalize(Vector3.Cross(th, Vector3.UnitZ));
            verts.Add(new ShapeVertex(new Vector4(0, 0, 0, 1), nd, colour, new Vector2(0, 0), tx));
            verts.Add(new ShapeVertex(new Vector4(sx, 0, 0, 1), nd, colour, new Vector2(1, 0), tx));
            verts.Add(new ShapeVertex(new Vector4(0, sy, 0, 1), nd, colour, new Vector2(0, 1), tx));
            verts.Add(new ShapeVertex(new Vector4(0, 0, sz, 1), nu, colour, new Vector2(0, 0), tx));
            verts.Add(new ShapeVertex(new Vector4(sx, 0, sz, 1), nu, colour, new Vector2(1, 0), tx));
            verts.Add(new ShapeVertex(new Vector4(0, sy, sz, 1), nu, colour, new Vector2(0, 1), tx));
            verts.Add(new ShapeVertex(new Vector4(0, 0, 0, 1), ny, colour, new Vector2(0, 0), tx));
            verts.Add(new ShapeVertex(new Vector4(sx, 0, 0, 1), ny, colour, new Vector2(1, 0), tx));
            verts.Add(new ShapeVertex(new Vector4(0, 0, sz, 1), ny, colour, new Vector2(0, 1), tx));
            verts.Add(new ShapeVertex(new Vector4(sx, 0, sz, 1), ny, colour, new Vector2(1, 1), tx));
            verts.Add(new ShapeVertex(new Vector4(0, 0, 0, 1), nx, colour, new Vector2(0, 0), tx));
            verts.Add(new ShapeVertex(new Vector4(0, sy, 0, 1), nx, colour, new Vector2(1, 0), tx));
            verts.Add(new ShapeVertex(new Vector4(0, 0, sz, 1), nx, colour, new Vector2(0, 1), tx));
            verts.Add(new ShapeVertex(new Vector4(0, sy, sz, 1), nx, colour, new Vector2(1, 1), tx));
            verts.Add(new ShapeVertex(new Vector4(sx, 0, 0, 1), nh, colour, new Vector2(0, 0), th));
            verts.Add(new ShapeVertex(new Vector4(0, sy, 0, 1), nh, colour, new Vector2(1, 0), th));
            verts.Add(new ShapeVertex(new Vector4(sx, 0, sz, 1), nh, colour, new Vector2(0, 1), th));
            verts.Add(new ShapeVertex(new Vector4(0, sy, sz, 1), nh, colour, new Vector2(1, 1), th));
            
            inds.Add(0);
            inds.Add((ushort)(invert ? 1 : 2));
            inds.Add((ushort)(invert ? 2 : 1));
            inds.Add(3);
            inds.Add((ushort)(invert ? 5 : 4));
            inds.Add((ushort)(invert ? 4 : 5));
            inds.Add(6);
            inds.Add((ushort)(invert ? 8 : 7));
            inds.Add((ushort)(invert ? 7 : 8));
            inds.Add(9);
            inds.Add((ushort)(invert ? 7 : 8));
            inds.Add((ushort)(invert ? 8 : 7));
            inds.Add(10);
            inds.Add((ushort)(invert ? 11 : 12));
            inds.Add((ushort)(invert ? 12 : 11));
            inds.Add(13);
            inds.Add((ushort)(invert ? 12 : 11));
            inds.Add((ushort)(invert ? 11 : 12));
            inds.Add(14);
            inds.Add((ushort)(invert ? 16 : 15));
            inds.Add((ushort)(invert ? 15 : 16));
            inds.Add(17);
            inds.Add((ushort)(invert ? 15 : 16));
            inds.Add((ushort)(invert ? 16 : 15));


            var varr = verts.ToArray();
            if (matrix.HasValue)
            {
                TransformVertices(varr, matrix.Value);
            }

            return Create("TriPrism", varr, inds.ToArray());
        }
        public static Shape CreateOctahedron(Vector3 sizep, Vector3 sizen, uint rgba = 0xFFFFFFFF, Matrix3x4? matrix = null)
        {
            var verts = new List<ShapeVertex>();
            var inds = new List<ushort>();
            var colour = Colour.FromRgba(rgba);

            var ppx = new Vector3(sizep.X, 0, 0);
            var ppy = new Vector3(0, sizep.Y, 0);
            var ppz = new Vector3(0, 0, sizep.Z);
            var pnx = new Vector3(-sizen.X, 0, 0);
            var pny = new Vector3(0, -sizen.Y, 0);
            var pnz = new Vector3(0, 0, -sizen.Z);
            var npxpypz = Vector3.Normalize(Vector3.Cross(ppy - ppx, ppz - ppx));
            var npxpynz = Vector3.Normalize(Vector3.Cross(pnz - ppx, ppy - ppx));
            var npxnypz = Vector3.Normalize(Vector3.Cross(ppz - ppx, pny - ppx));
            var npxnynz = Vector3.Normalize(Vector3.Cross(pny - ppx, pnz - ppx));
            var nnxpypz = Vector3.Normalize(Vector3.Cross(ppz - pnx, ppy - pnx));
            var nnxpynz = Vector3.Normalize(Vector3.Cross(ppy - pnx, pnz - pnx));
            var nnxnypz = Vector3.Normalize(Vector3.Cross(pny - pnx, ppz - pnx));
            var nnxnynz = Vector3.Normalize(Vector3.Cross(pnz - pnx, pny - pnx));
            verts.Add(new ShapeVertex(new Vector4(ppx, 1), npxpypz, colour)); inds.Add(0);
            verts.Add(new ShapeVertex(new Vector4(ppy, 1), npxpypz, colour)); inds.Add(1);
            verts.Add(new ShapeVertex(new Vector4(ppz, 1), npxpypz, colour)); inds.Add(2);
            verts.Add(new ShapeVertex(new Vector4(ppx, 1), npxpynz, colour)); inds.Add(3);
            verts.Add(new ShapeVertex(new Vector4(pnz, 1), npxpynz, colour)); inds.Add(4);
            verts.Add(new ShapeVertex(new Vector4(ppy, 1), npxpynz, colour)); inds.Add(5);
            verts.Add(new ShapeVertex(new Vector4(ppx, 1), npxnypz, colour)); inds.Add(6);
            verts.Add(new ShapeVertex(new Vector4(ppz, 1), npxnypz, colour)); inds.Add(7);
            verts.Add(new ShapeVertex(new Vector4(pny, 1), npxnypz, colour)); inds.Add(8);
            verts.Add(new ShapeVertex(new Vector4(ppx, 1), npxnynz, colour)); inds.Add(9);
            verts.Add(new ShapeVertex(new Vector4(pny, 1), npxnynz, colour)); inds.Add(10);
            verts.Add(new ShapeVertex(new Vector4(pnz, 1), npxnynz, colour)); inds.Add(11);
            verts.Add(new ShapeVertex(new Vector4(pnx, 1), nnxpypz, colour)); inds.Add(12);
            verts.Add(new ShapeVertex(new Vector4(ppz, 1), nnxpypz, colour)); inds.Add(13);
            verts.Add(new ShapeVertex(new Vector4(ppy, 1), nnxpypz, colour)); inds.Add(14);
            verts.Add(new ShapeVertex(new Vector4(pnx, 1), nnxpynz, colour)); inds.Add(15);
            verts.Add(new ShapeVertex(new Vector4(ppy, 1), nnxpynz, colour)); inds.Add(16);
            verts.Add(new ShapeVertex(new Vector4(pnz, 1), nnxpynz, colour)); inds.Add(17);
            verts.Add(new ShapeVertex(new Vector4(pnx, 1), nnxnypz, colour)); inds.Add(18);
            verts.Add(new ShapeVertex(new Vector4(pny, 1), nnxnypz, colour)); inds.Add(19);
            verts.Add(new ShapeVertex(new Vector4(ppz, 1), nnxnypz, colour)); inds.Add(20);
            verts.Add(new ShapeVertex(new Vector4(pnx, 1), nnxnynz, colour)); inds.Add(21);
            verts.Add(new ShapeVertex(new Vector4(pnz, 1), nnxnynz, colour)); inds.Add(22);
            verts.Add(new ShapeVertex(new Vector4(pny, 1), nnxnynz, colour)); inds.Add(23);
            
            var varr = verts.ToArray();
            if (matrix.HasValue)
            {
                TransformVertices(varr, matrix.Value);
            }

            return Create("Octahedron", varr, inds.ToArray());
        }


        public static Shape Combine(params Shape[] shapes)
        {
            if (shapes == null) return null;
            if (shapes.Length == 0) return null;

            var vc = 0;
            var ic = 0;
            foreach (var shape in shapes)
            {
                if (shape.VertexData == null) continue;
                if (shape.Indices == null) continue;
                vc += shape.VertexCount;
                ic += shape.Indices.Length;
            }
            var s = new Shape();
            var stride = s.VertexStride;
            var vdata = new byte[vc * stride];
            var idata = new ushort[ic];
            var vo = 0;
            var io = 0;
            var ii = 0;
            foreach (var shape in shapes)
            {
                if (shape.VertexData == null) continue;
                if (shape.Indices == null) continue;
                var bc = shape.VertexCount * stride;
                Buffer.BlockCopy(shape.VertexData, 0, vdata, vo, bc);
                vo += bc;
                var inds = shape.Indices;
                for (int i = 0; i < inds.Length; i++)
                {
                    idata[io] = (ushort)(inds[i] + ii);
                    io++;
                }
                ii += shape.VertexCount;
            }
            s.VertexData = vdata;
            s.VertexCount = vc;
            s.Indices = idata;
            return s;
        }
        public static Shape Transform(Shape shape, Matrix3x4 m, bool copy = false)
        {
            if (shape == null) return null;
            if (shape.Indices == null) return null;
            if (shape.VertexData == null) return null;

            var inds = new ushort[shape.Indices.Length];
            Array.Copy(shape.Indices, inds, shape.Indices.Length);

            var verts = BufferUtil.ReadArray<ShapeVertex>(shape.VertexData, 0, shape.VertexCount);
            TransformVertices(verts, m);

            var s = copy ? new Shape() : shape;
            s.SetVertices(verts);
            s.SetIndices(inds);

            return s;
        }


        public static void TransformVertices(ShapeVertex[] varr, Matrix3x4 m)
        {
            var vc = varr.Length;
            for (int i = 0; i < vc; i++)
            {
                var p = varr[i].Position.XYZ();
                var w = varr[i].Position.W;
                var n = varr[i].Normal;
                var t = varr[i].Tangent;
                varr[i].Position = new Vector4(m.Transform(p), w);
                varr[i].Normal = m.Rotate(n);
                varr[i].Tangent = m.Rotate(t);
            }
        }
    }
    public struct ShapeVertex
    {
        public Vector4 Position;
        public Vector3 Normal;
        public Colour Colour;
        public Vector2 Texcoord;
        public Vector3 Tangent;

        public ShapeVertex(in Vector4 position, in Vector3 normal)
        {
            Position = position;
            Normal = normal;
            Colour = Colour.White;
            Texcoord = Vector2.Zero;
            Tangent = normal;//TODO: correct tangent for this??
        }
        public ShapeVertex(in Vector4 position, in Vector3 normal, in Vector2 texcoord, in Vector3 tangent)
        {
            Position = position;
            Normal = normal;
            Colour = Colour.White;
            Texcoord = texcoord;
            Tangent = tangent;
        }
        public ShapeVertex(in Vector4 position, in Vector3 normal, in Colour colour, in Vector2 texcoord, in Vector3 tangent)
        {
            Position = position;
            Normal = normal;
            Colour = colour;
            Texcoord = texcoord;
            Tangent = tangent;
        }
        public ShapeVertex(in Vector4 position, in Vector3 normal, in Colour colour, in Vector2 texcoord)
        {
            Position = position;
            Normal = normal;
            Colour = colour;
            Texcoord = texcoord;
            Tangent = normal;//TODO: correct tangent for this??
        }
        public ShapeVertex(in Vector4 position, in Vector3 normal, in Colour colour)
        {
            Position = position;
            Normal = normal;
            Colour = colour;
            Texcoord = Vector2.Zero;
            Tangent = normal;//TODO: correct tangent for this??
        }
        public ShapeVertex(in Vector4 position, in Vector2 texcoord)
        {
            Position = position;
            Normal = Vector3.UnitZ;
            Colour = Colour.White;
            Texcoord = texcoord;
            Tangent = Vector3.UnitX;
        }
    }




}
