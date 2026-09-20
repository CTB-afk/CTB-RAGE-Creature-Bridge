using CodeX.Core.Numerics;
using CodeX.Core.Shaders;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.Engine
{
    public class Voxels : Mesh
    {
        public static VertexLayout VoxelVertexLayout = new VertexLayout("PPNNCCIIWWX");

        public Voxels()
        {
            VertexLayout = VoxelVertexLayout;
            VertexStride = VertexLayout.Stride;
        }
        public void SetVertices(VoxelVertex[] v)
        {
            if (v == null) return;
            VertexData = BufferUtil.GetByteArray(v);
            VertexCount = v.Length;
        }
        public void SetIndices(ushort[] i)
        {
            Indices = i;
        }


        public static unsafe Voxels CreateSurfaceNet(VoxelData[] voxels, in Vector3I res, float scale = 1, float uvscale = 1, bool recenter = true)
        {
            if (voxels == null) return null;

            //res is cells, should be divisible by 2 for parent blending
            //one vertex output per voxel cell (2x2x2)
            //output +1 cell each dimension to be able to join meshes at borders 
            //cover +2 cells each dimension to calculate parent mesh values (also covers the +1 for above!)
            //therefore each dimension needs (res + 3) voxels to cover the (res + 2) cells
            //(the + cells should overflow in the + directions)
            //ie. voxels.Length == (res.X + 3) * (res.Y + 3) * (res.Z + 3)
            //max vertices == (res.X + 1) * (res.Y + 1) * (res.Z + 1)   <-should be below 65k! (not accounting for empty cells)

            //process:
            //find empty parent cells, calculate parent cells vertex data (use every second voxel)
            //find empty cells, calculate vertex data and indices for each cell (+combine with parent data)
            //and output 0-3 quads for each cell depending on surface nets case

            var vres = res + 1;//number of voxel points output for this tile
            var srcres = res + 3;//total number of voxel points needed for this tile (source data size)
            if (voxels.Length < (srcres.X * srcres.Y * srcres.Z)) return null;
            var celcounty = vres.Y;//output grid size in Y direction
            var celstridey = vres.X;//output grid increment for +Y
            var celstridez = vres.X * vres.Y;//output grid increment for +Z
            var srcstridey = srcres.X;//source data increment for +Y
            var srcstridez = srcres.X * srcres.Y;//source data increment for +Z
            var maxvc = vres.X * vres.Y * vres.Z;//max vertices 1 per cell (but unlikely!)
            var maxic = maxvc * 18;//max output 18 indices (6 triangles) per cell
            var verts = new VoxelVertex[maxvc];//output vertex buffer (compacted)
            var vertInds = new int[maxvc];//lookup from uncompacted vertex index to compacted index
            var inds = new int[maxic];//voxel indices output buffer, convert to vertex indices at the end. not all values will be used
            var icnt = 0;//output index count, used to generate output quads
            var vcnt = 0;//output vertex count, used to generate vertex indices
            var poffset = Vector3.Zero;//final vertex positions offset
            if (recenter)
            {
                poffset = res.ToVector3() * (-0.5f * scale);
            }

            var vinds = stackalloc int[8];//vertex indices at each corner for current cell (uncompacted - indexes into vertInds)
            var cvox = stackalloc VoxelData[8];//voxel data at each corner for current cell
            var cv = stackalloc float[8];//voxel values at each corner for current cell

            var pres = res / 2;
            var pvres = pres + 1;
            var pmaxvc = pvres.X * pvres.Y * pvres.Z;//total cell count for calculated parent grid
            var pcelcounty = pvres.Y;//parent grid size in Y direction
            var pcelstridey = pvres.X;//parent grid increment for +Y
            var pcelstridez = pvres.X * pvres.Y;//parent grid increment for +Z
            var pvertpos = new Vector3[pmaxvc];//uncompacted parent vertex position (cell-relative offset)
            var pvertnor = new Vector3[pmaxvc];//uncompacted parent vertex normals
            var pvertcol = new Colour[pmaxvc];
            for (int i = 0; i < pmaxvc; i++)
            {
                var p = new Vector3I((i % pcelstridey), (i / pcelstridey) % pcelcounty, (i / pcelstridez)) * 2;
                var mcc = FillCell(p, 2, vinds, cvox, cv, voxels, srcstridey, srcstridez, celstridey, celstridez);//parent marching cubes case
                if ((mcc == 0) || (mcc == 255)) continue;//cell is empty (has no crossings) //TODO: just average everything in this case
                InterpolateCell(cvox, cv, out var vp, out var vn, out var vc);
                pvertpos[i] = vp;
                pvertnor[i] = vn;
                pvertcol[i] = new Colour(vc);
            }

            for (int i = 0; i < maxvc; i++)
            {
                var p = new Vector3I((i % celstridey), (i / celstridey) % celcounty, (i / celstridez));
                var mcc = FillCell(p, 1, vinds, cvox, cv, voxels, srcstridey, srcstridez, celstridey, celstridez);//marching cubes case
                if ((mcc == 0) || (mcc == 255))//cell is empty (has no crossings), don't need to output anything
                {
                    vertInds[i] = -1;
                    continue;
                }
                InterpolateCell(cvox, cv, out var vp, out var vn, out var vc);

                var fp = p.ToVector3();
                var pp = (p / 2);
                var pfp = pp.ToVector3();
                var pscale = scale * 2;
                var ip = pp.X + (pp.Y * pcelstridey) + (pp.Z * pcelstridez);
                var pvp = pvertpos[ip];
                var pvn = pvertnor[ip];
                var pvc = pvertcol[ip];

                Vector3 edgeFlags;
                edgeFlags.X = (p.X == 0) ? -1 : (p.X == res.X) ? 1 : 0;
                edgeFlags.Y = (p.Y == 0) ? -1 : (p.Y == res.Y) ? 1 : 0;
                edgeFlags.Z = (p.Z == 0) ? -1 : (p.Z == res.Z) ? 1 : 0;

                ref var v = ref verts[vcnt];
                v.Position0 = new Vector4(((fp + vp) * scale) + poffset, uvscale);//final vertex position
                v.Normal0 = vn;
                v.Colour0 = new Colour(vc);
                v.Position1 = new Vector4(((pfp + pvp) * pscale) + poffset, uvscale);//parent final vertex position
                v.Normal1 = pvn;
                v.Colour1 = pvc;
                v.EdgeFlags = edgeFlags;
                //TODO: materials


                vertInds[i] = vcnt;
                vcnt++;//not great for parallelisation! (accumulating vertices)

                var np = p + 1;//don't output quads for the final rows
                if ((np.X >= vres.X) || (np.Y >= vres.Y) || (np.Z >= vres.Z)) continue;

                var snc = 0;//surface nets case
                snc += (cv[3] > 0) ? 1 : 0;
                snc += (cv[5] > 0) ? 2 : 0;
                snc += (cv[6] > 0) ? 4 : 0;
                snc += (cv[7] > 0) ? 8 : 0;
                var quadcount = SNQuadCounts[snc];
                var quadinds = SNQuadInds[snc];
                for (var qi = 0; qi < quadcount; qi++)
                {
                    var uqi = (qi == 0) ? quadinds.X : (qi == 1) ? quadinds.Y : quadinds.Z;
                    var qcorners = SNQuadCorners[uqi];
                    var i0 = vinds[0];
                    var i1 = vinds[qcorners.X];
                    var i2 = vinds[qcorners.Y];
                    var i3 = vinds[qcorners.Z];
                    inds[icnt + 0] = i0;
                    inds[icnt + 1] = i2;
                    inds[icnt + 2] = i3;
                    inds[icnt + 3] = i3;
                    inds[icnt + 4] = i1;
                    inds[icnt + 5] = i0;
                    icnt += 6;//not great for parallelisation! (accumulating indices)
                }
            }

            if ((vcnt == 0) || (icnt == 0)) return null;//nothing to output!

            var oinds = new ushort[icnt];
            var vic = vertInds.Length;
            for (int i = 0; i < icnt; i++)//convert final voxel indices into vertex indices
            {
                var ii = inds[i];
                var vi = ((ii < 0) || (ii >= vic)) ? 0 : vertInds[ii];
                var oi = ((vi >= 0) && (vi <= 0xFFFF)) ? (ushort)vi : (ushort)0;
                oinds[i] = oi;
            }
            var overts = new VoxelVertex[vcnt];
            Array.Copy(verts, overts, vcnt);

            var mesh = new Voxels();
            mesh.Name = "Voxel";
            mesh.SetDefaultShader();
            mesh.SetVertices(overts);
            mesh.SetIndices(oinds);
            mesh.UpdateBounds();
            mesh.BuildBVH();

            return mesh;
        }
        public static Voxels CreateSurfaceNet(int res, float scale, Func<Vector3I, VoxelData> func)
        {
            var dres = res + 3;
            var dlen = dres * dres * dres;
            var data = new VoxelData[dlen];
            var slicevc = dres * dres;
            for (var i = 0; i < dlen; i++)
            {
                var p = new Vector3I((i % dres), (i / dres) % dres, (i / slicevc));
                data[i] = func(p);
            }
            return CreateSurfaceNet(data, new Vector3I(res), scale);
        }


        static Vector3I[] Corners = new Vector3I[8];
        static Vector3[] CornerOffsets = new Vector3[8];
        static int[] EdgeCornerInds0 = new int[] { 0, 2, 4, 6, 0, 1, 4, 5, 0, 1, 2, 3 };
        static int[] EdgeCornerInds1 = new int[] { 1, 3, 5, 7, 2, 3, 6, 7, 4, 5, 6, 7 };
        static Vector3[] EdgeCornerOffsets0 = new Vector3[12];
        static Vector3[] EdgeCornerOffsets1 = new Vector3[12];
        static int[] SNQuadCounts = new int[] { 0, 1, 1, 2, 1, 2, 2, 3, 3, 2, 2, 1, 2, 1, 1, 0 };//number of quads for each surface nets case
        static Vector3I[] SNQuadInds = new Vector3I[] {//indexes into QuadCorners array below for each surface nets case
            new Vector3I(0,0,0), new Vector3I(0,0,0), new Vector3I(1,0,0), new Vector3I(0,1,0),
            new Vector3I(2,0,0), new Vector3I(0,2,0), new Vector3I(1,2,0), new Vector3I(0,1,2),
            new Vector3I(3,4,5), new Vector3I(4,5,0), new Vector3I(3,5,0), new Vector3I(5,0,0),
            new Vector3I(3,4,0), new Vector3I(4,0,0), new Vector3I(3,0,0), new Vector3I(0,0,0),
        };
        static Vector3I[] SNQuadCorners = new Vector3I[] //corner indices for each possible different quad that could be output, all quads start from corner index 0
        {
            new Vector3I(2,1,3), new Vector3I(1,4,5), new Vector3I(4,2,6),
            new Vector3I(1,2,3), new Vector3I(4,1,5), new Vector3I(2,4,6),
        };
        static Voxels()
        {
            for (int i = 0; i < 8; i++)
            {
                Corners[i] = new Vector3I(i & 1, (i >> 1) & 1, i >> 2);
                CornerOffsets[i] = Corners[i].ToVector3();
            }
            for (int i = 0; i < 12; i++)
            {
                var ec0 = EdgeCornerInds0[i];
                var ec1 = EdgeCornerInds1[i];
                EdgeCornerOffsets0[i] = CornerOffsets[ec0];
                EdgeCornerOffsets1[i] = CornerOffsets[ec1];
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static unsafe int FillCell(in Vector3I p, int stride, int* vinds, VoxelData* cvox, float* cv, VoxelData[] voxels, int srcstridey, int srcstridez, int vtxstridey, int vtxstridez)
        {
            var mcc = 0;//returns marching cubes case
            for (int c = 0; c < 8; c++)
            {
                var cp = p + (Corners[c] * stride);
                var ci = cp.X + (cp.Y * srcstridey) + (cp.Z * srcstridez);
                vinds[c] = cp.X + (cp.Y * vtxstridey) + (cp.Z * vtxstridez);
                cvox[c] = voxels[ci];
                cv[c] = voxels[ci].Value;
                mcc += (cv[c] > 0) ? (1 << c) : 0;
            }
            return mcc;
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static unsafe void InterpolateCell(VoxelData* cvox, float* cv, out Vector3 vpc, out Vector3 vn, out Vector4 vcol)
        {
            var etotal = Vector3.Zero;//total position offset to get the average
            var ctotal = Vector4.Zero;//total colour contributions to get the average
            var ecount = 0;//total number of edge crossings for this cell
            for (int e = 0; e < 12; e++)//iterate edges for this cell and find intersection points
            {
                var i0 = EdgeCornerInds0[e];
                var i1 = EdgeCornerInds1[e];
                var f0 = cv[i0];
                var f1 = cv[i1];
                if ((f0 > 0) != (f1 > 0))//crossing on this edge
                {
                    var f = f0 / (f0 - f1);//how far along this edge the intersection point is
                    var c0 = EdgeCornerOffsets0[e];
                    var c1 = EdgeCornerOffsets1[e];
                    etotal += Vector3.Lerp(c0, c1, f);
                    ctotal += Vector4.Lerp(cvox[i0].Colour.ToVector4(), cvox[i1].Colour.ToVector4(), f);
                    ecount++;
                }
            }
            var vnx = 0.25f * ((cv[0] - cv[1]) + (cv[2] - cv[3]) + (cv[4] - cv[5]) + (cv[6] - cv[7]));
            var vny = 0.25f * ((cv[0] - cv[2]) + (cv[1] - cv[3]) + (cv[4] - cv[6]) + (cv[5] - cv[7]));
            var vnz = 0.25f * ((cv[0] - cv[4]) + (cv[1] - cv[5]) + (cv[2] - cv[6]) + (cv[3] - cv[7]));
            vn = new Vector3(vnx, vny, vnz).GetSafeNormal();//these normals aren't great but ok for now - TODO: calculate normals from triangles in another pass
            vpc = (ecount > 0) ? (etotal / ecount) : Vector3.Zero;//position in the cell for this vertex (0-1 range)
            vcol = (ecount > 0) ? (ctotal / ecount) : Vector4.Zero;
        }

    }


    public struct VoxelData
    {
        public float Value;
        public Colour Colour;
        public Colour MaterialIndices;
        public Colour MaterialWeights;
    }

    public struct VoxelVertex
    {
        public Vector4 Position0;//include texcoord scaling factor in W
        public Vector4 Position1;
        public Vector3 Normal0;
        public Vector3 Normal1;
        public Colour Colour0;
        public Colour Colour1;
        public Colour MaterialIndices0;
        public Colour MaterialIndices1;
        public Colour MaterialWeights0;
        public Colour MaterialWeights1;
        public Vector3 EdgeFlags;//xyz +/-1 to indicate if it's on that edge
    }

}
