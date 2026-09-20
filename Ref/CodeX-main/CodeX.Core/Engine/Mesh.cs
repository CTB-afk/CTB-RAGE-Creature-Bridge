using CodeX.Core.Shaders;
using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using MI = System.Runtime.CompilerServices.MethodImplAttribute;
using MO = System.Runtime.CompilerServices.MethodImplOptions;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Core.Engine
{
    [TC(typeof(EXP))] public class Mesh : BaseObject, MetaNode
    {
        public VertexLayout VertexLayout { get; set; }
        public int VertexStride { get; set; }
        public int VertexCount { get; set; }
        public byte[] VertexData { get; set; }
        public ushort[] Indices { get; set; }
        public MeshBVH BVH { get; set; }
        public BoundingBox BoundingBox { get; set; } //AABB of vertices
        public BoundingSphere BoundingSphere { get; set; } //Smallest sphere containing vertices
        public Shader Shader { get; set; }
        public ShaderState ShaderState { get; set; }
        public ShaderBucket ShaderBucket { get; set; }
        public DataBag2 ShaderInputs { get; set; }
        public int ShaderTechnique { get; set; }//optional value to assist in selecting the shader technique
        public Texture[] Textures { get; set; }//albedo map, normal map, PBR material attrs map: R:Smoothness, G:Metallic, B:AO, A:Emissive?
        public bool IsSkin { get; set; }
        public int BoneIndex { get; set; } = -1;
        public bool DontCastShadows { get; set; }
        public object Tag { get; set; }//used by eg. editor for linking helpers back to original objects
        public int PositionOffset;//offset in vertex data to first position value
        public int PositionStride;//size of the position value (eg 12 for Vector3)
        public VertexElementFormat PositionFormat;//format of the position value (eg Float3 for Vector3)
        public uint MeshTransformMode;//1=use transform matrix, make sure to also set MeshTransformMode for DefaultShader, be careful for other shaders!
        public Matrix3x4 MeshTransform;//make sure to also use MeshTransformMode=1, make sure to also set MeshTransform for DefaultShader, be careful for other shaders!
        public bool NonInterleaved;
        public MeshRigMode RigMode;
        public SkeletonRig Rig;



        public Mesh Clone()
        {
            var m = new Mesh();
            m.VertexLayout = VertexLayout;
            m.VertexStride = VertexStride;
            m.VertexCount = VertexCount;
            m.VertexData = VertexData;
            m.Indices = Indices;
            m.BoundingBox = BoundingBox;
            m.BoundingSphere = BoundingSphere;
            m.Shader = Shader;
            m.ShaderState = ShaderState;
            m.ShaderBucket = ShaderBucket;
            m.ShaderInputs = ShaderInputs;
            m.ShaderTechnique = ShaderTechnique;
            m.Textures = Textures;
            m.IsSkin = IsSkin;
            m.BoneIndex = BoneIndex;
            m.DontCastShadows = DontCastShadows;
            m.Enabled = Enabled;
            m.PositionOffset = PositionOffset;
            m.PositionStride = PositionStride;
            m.PositionFormat = PositionFormat;
            m.MeshTransformMode = MeshTransformMode;
            m.MeshTransform = MeshTransform;
            m.NonInterleaved = NonInterleaved;
            m.RigMode = RigMode;
            m.Rig = Rig;
            return m;
        }


        public void EnsureBVH()
        {
            if (BVH == null)
            {
                BuildBVH();
            }
        }
        public void BuildBVH()
        {
            if (VertexLayout != null)
            {
                PositionOffset = VertexLayout.GetPositionOffset();
                PositionStride = VertexLayout.GetPositionStride();
                PositionFormat = VertexLayout.GetPositionFormat();
                NonInterleaved = VertexLayout.NonInterleaved;
                if (NonInterleaved)
                {
                    PositionOffset = PositionOffset * VertexCount;
                }
            }
            else
            {
                PositionOffset = 0;
                PositionStride = 12;
                PositionFormat = VertexElementFormat.Float3;
                NonInterleaved = false;
            }

            BVH = new MeshBVH(this);
        }


        public void UpdateBounds()
        {
            if (VertexData == null) return;

            var min = new Vector3(float.MaxValue);
            var max = new Vector3(float.MinValue);
            var cen = Vector3.Zero;
            var rad = 0.0f;

            for (int i = 0; i < VertexCount; i++)
            {
                var p = GetVertexPosition(i);
                min = Vector3.Min(min, p);
                max = Vector3.Max(max, p);
                cen += p;
            }
            cen *= 1.0f / VertexCount;
            for (int i = 0; i < VertexCount; i++)
            {
                var p = GetVertexPosition(i);
                var dist = (p - cen).Length();
                rad = Math.Max(rad, dist);
            }

            BoundingBox = new BoundingBox(min, max);
            BoundingSphere = new BoundingSphere(cen, rad);
        }

        [MI(MO.AggressiveInlining)] public Vector3 GetVertexPosition(int i)
        {
            var o = (NonInterleaved ? (PositionStride * i) : (VertexStride * i)) + PositionOffset;
            Vector3 p;
            switch (PositionFormat)
            {
                case VertexElementFormat.Short4N:
                    p.X = BufferUtil.ReadShort(VertexData, o);
                    p.Y = BufferUtil.ReadShort(VertexData, o + 2);
                    p.Z = BufferUtil.ReadShort(VertexData, o + 4);
                    p *= 0.000030518509476f;
                    break;
                case VertexElementFormat.Float3:
                case VertexElementFormat.Float4:
                    p = BufferUtil.ReadVector3(VertexData, o);
                    break;
                case VertexElementFormat.Half4:
                    var vector = BufferUtil.ReadStruct<Half4>(VertexData, o);
                    return (Vector3)vector;
                default://TODO: handle other formats
                    p = BufferUtil.ReadVector3(VertexData, o);
                    break;
            }
            if (MeshTransformMode == 1u)
            {
                p = MeshTransform.Transform(p);
            }
            return p;
        }
        [MI(MO.AggressiveInlining)] public void SetVertexPosition(int i, Vector3 p)
        {
            var o = (NonInterleaved ? (PositionStride * i) : (VertexStride * i)) + PositionOffset;
            if (MeshTransformMode == 1u)
            {
                p = MeshTransform.TransformInv(p);
            }
            switch (PositionFormat)
            {
                case VertexElementFormat.Short4N:
                    p *= 32767.0f;
                    BufferUtil.WriteShort(VertexData, o, (short)p.X);
                    BufferUtil.WriteShort(VertexData, o + 2, (short)p.Y);
                    BufferUtil.WriteShort(VertexData, o + 4, (short)p.Z);
                    break;
                case VertexElementFormat.Float3:
                case VertexElementFormat.Float4:
                    BufferUtil.WriteVector3(VertexData, o, ref p);
                    break;
                case VertexElementFormat.Half4:
                    var vector = new Half4(p.X, p.Y, p.Z, 0);
                    BufferUtil.WriteStruct(VertexData, o, ref vector);
                    break;
                default://TODO: handle other formats
                    BufferUtil.WriteVector3(VertexData, o, ref p);
                    break;
            }
        }

        [MI(MO.AggressiveInlining)] public T GetVertexElement<T>(int v, int es, int eo) where T : unmanaged
        {
            var o = (NonInterleaved ? (es * v) : (VertexStride * v)) + eo;
            return BufferUtil.ReadStruct<T>(VertexData, o);
        }
        [MI(MO.AggressiveInlining)] public T GetVertexElement<T>(int v, int e) where T : unmanaged
        {
            //slow version!
            var es = VertexLayout.GetElementStride(e);
            var eo = VertexLayout.GetElementOffset(e);
            return GetVertexElement<T>(v, es, eo);
        }
        [MI(MO.AggressiveInlining)] public string GetVertexElementString(int v, int es, int eo, VertexElementFormat f)
        {
            switch (f)
            {
                case VertexElementFormat.Float: return FloatUtil.ToString(GetVertexElement<float>(v, es, eo));
                case VertexElementFormat.Float2: return FloatUtil.GetVector2String(GetVertexElement<Vector2>(v, es, eo), " ");
                case VertexElementFormat.Float3: return FloatUtil.GetVector3String(GetVertexElement<Vector3>(v, es, eo), " ");
                case VertexElementFormat.Float4: return FloatUtil.GetVector4String(GetVertexElement<Vector4>(v, es, eo), " ");
                case VertexElementFormat.Colour: return FloatUtil.GetColourString(GetVertexElement<Colour>(v, es, eo), " ");
                case VertexElementFormat.UByte4: return FloatUtil.GetColourString(GetVertexElement<Colour>(v, es, eo), " ");
                case VertexElementFormat.Half2: return FloatUtil.GetHalf2String(GetVertexElement<Half2>(v, es, eo), " ");
                case VertexElementFormat.Half4: return FloatUtil.GetHalf4String(GetVertexElement<Half4>(v, es, eo), " ");
                case VertexElementFormat.Dec3N: return FloatUtil.GetDec3NString(GetVertexElement<uint>(v, es, eo), " ");
                case VertexElementFormat.Short4N: return FloatUtil.GetShort4NString(GetVertexElement<ulong>(v, es, eo), " ");
                case VertexElementFormat.UShort2: return FloatUtil.GetUShort2String(GetVertexElement<uint>(v, es, eo), " ");
                case VertexElementFormat.UShort2N: return FloatUtil.GetUShort2NString(GetVertexElement<uint>(v, es, eo), " ");
                default: return "";
            }
        }
        [MI(MO.AggressiveInlining)] public void SetVertexElement<T>(int v, int es, int eo, T val) where T : unmanaged
        {
            var o = (NonInterleaved ? (es * v) : (VertexStride * v)) + eo;
            BufferUtil.WriteStruct(VertexData, o, ref val);
        }
        [MI(MO.AggressiveInlining)] public void SetVertexElement<T>(int v, int e, T val) where T : unmanaged
        {
            //slow version!
            var es = VertexLayout.GetElementStride(e);
            var eo = VertexLayout.GetElementOffset(e);
            SetVertexElement<T>(v, es, eo, val);
        }
        [MI(MO.AggressiveInlining)] public void SetVertexElementString(int v, int es, int eo, VertexElementFormat f, string str)
        {
            switch (f)
            {
                case VertexElementFormat.Float: SetVertexElement(v, es, eo, FloatUtil.Parse(str)); break;
                case VertexElementFormat.Float2: SetVertexElement(v, es, eo, FloatUtil.ParseVector2String(str, ' ')); break;
                case VertexElementFormat.Float3: SetVertexElement(v, es, eo, FloatUtil.ParseVector3String(str, ' ')); break;
                case VertexElementFormat.Float4: SetVertexElement(v, es, eo, FloatUtil.ParseVector4String(str, ' ')); break;
                case VertexElementFormat.Colour: SetVertexElement(v, es, eo, FloatUtil.ParseColourString(str, ' ')); break;
                case VertexElementFormat.UByte4: SetVertexElement(v, es, eo, FloatUtil.ParseColourString(str, ' ')); break;
                case VertexElementFormat.Half2: SetVertexElement(v, es, eo, FloatUtil.ParseHalf2String(str, ' ')); break;
                case VertexElementFormat.Half4: SetVertexElement(v, es, eo, FloatUtil.ParseHalf4String(str, ' ')); break;
                case VertexElementFormat.Dec3N: SetVertexElement(v, es, eo, FloatUtil.ParseDec3NString(str, ' ')); break;
                case VertexElementFormat.Short4N: SetVertexElement(v, es, eo, FloatUtil.ParseShort4NString(str, ' ')); break;
                case VertexElementFormat.UShort2: SetVertexElement(v, es, eo, FloatUtil.ParseUShort2String(str, ' ')); break;
                case VertexElementFormat.UShort2N: SetVertexElement(v, es, eo, FloatUtil.ParseUShort2NString(str, ' ')); break;
                default: break;
            }
        }

        public string GetVertexDataString()
        {
            var vc = VertexCount;
            var ni = VertexLayout.NonInterleaved;
            var ec = VertexLayout.ElementCount;
            var es = new int[ec];
            var eo = new int[ec];
            var ef = new VertexElementFormat[ec];
            var o = 0;
            for (int i = 0; i < ec; i++)
            {
                es[i] = VertexLayout.GetElementStride(i);
                ef[i] = VertexLayout.GetElementFormat(i);
                eo[i] = ni ? (o * vc) : o;
                o += es[i];
            }
            var sb = new StringBuilder();
            for (int i = 0; i < VertexCount; i++)
            {
                for (int c = 0; c < ec; c++)
                {
                    var str = GetVertexElementString(i, es[c], eo[c], ef[c]);
                    if (c > 0) sb.Append("\t");
                    sb.Append(str);
                }
                sb.AppendLine();
            }
            return sb.ToString();
        }
        public void SetVertexDataString(string str)
        {
            var vstrs = str.Trim().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var vc = vstrs.Length;
            var ni = VertexLayout.NonInterleaved;
            var ec = VertexLayout.ElementCount;
            var es = new int[ec];
            var eo = new int[ec];
            var ef = new VertexElementFormat[ec];
            var o = 0;
            for (int i = 0; i < ec; i++)
            {
                es[i] = VertexLayout.GetElementStride(i);
                ef[i] = VertexLayout.GetElementFormat(i);
                eo[i] = ni ? (o * vc) : o;
                o += es[i];
            }
            var vs = VertexLayout.Stride;
            VertexCount = vc;
            VertexStride = vs;
            VertexData = new byte[vc * vs];
            for (int i = 0; i < VertexCount; i++)
            {
                var estrs = vstrs[i].Split('\t', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                var estrc = estrs.Length;
                for (int e = 0; (e < ec) && (e < estrc); e++)
                {
                    SetVertexElementString(i, es[e], eo[e], ef[e], estrs[e]);
                }
            }
        }

        public virtual void Read(MetaNodeReader reader)
        {
            VertexLayout = reader.ReadNode<VertexLayout>("VertexLayout");
            if (VertexLayout == null) return;
            NonInterleaved = VertexLayout.NonInterleaved;
            Name = reader.ReadString("Name");
            BoneIndex = reader.ReadInt32("BoneIndex", -1);
            SetVertexDataString(reader.ReadString("Vertices"));
            Indices = reader.ReadUInt16Array("Indices");
            UpdateBounds();
            BuildBVH();
        }
        public virtual void Write(MetaNodeWriter writer)
        {
            if (VertexLayout == null) return;
            if (string.IsNullOrEmpty(Name) == false) writer.WriteString("Name", Name);
            if (BoneIndex != -1) writer.WriteInt32("BoneIndex", BoneIndex);
            writer.WriteNode("VertexLayout", VertexLayout);
            writer.WriteString("Vertices", GetVertexDataString());
            writer.WriteUInt16Array("Indices", Indices);
        }



        public void SetCoreShader<T>(ShaderBucket b) where T : Shader, new()
        {
            Shader = CoreShaders.Get<T>();
            ShaderState = ShaderState.FromShaderBucket(b);
            ShaderBucket = b;
        }
        public void SetCoreShader<T>(ShaderBucket b, in ShaderState s) where T : Shader, new()
        {
            Shader = CoreShaders.Get<T>();
            ShaderState = s;
            ShaderBucket = b;
        }
        public void SetOverlayShader<T>(ShaderBucket b) where T : Shader, new()
        {
            Shader = CoreShaders.Get<T>();
            ShaderState = ShaderState.FromOverlayShaderBucket(b);
            ShaderBucket = b;
        }
        public void SetDefaultShader()
        {
            Shader = CoreShaders.Get<DefaultShader>();
            ShaderState = ShaderState.Solid;
            ShaderBucket = ShaderBucket.Solid;
        }
        public void SetShaderBucket(ShaderBucket b)
        {
            ShaderState = ShaderState.FromShaderBucket(b);
            ShaderBucket = b;
        }
        public void SetDefaultTextures(Texture albedo, Texture normal, Texture attrs)
        {
            Textures = new[] { albedo, normal, attrs };
        }


        public bool RayIntersect(SceneRayIntersection ri)
        {
            if (BVH == null) EnsureBVH();

            var hitdist = ri.CurrentHitDist;
            var hit = BVH.RayIntersect(ref ri.Ray, ref hitdist);
            if (hit >= 0)
            {
                ri.CurrentHitDist = hitdist;
                ri.CurrentHitMesh = this;
                return true;
            }

            return false;
        }



        public void EnsureTextures(int minCount)
        {
            if (minCount <= 0) return;
            if (Textures == null)
            {
                Textures = new Texture[minCount];
            }
            else if (Textures.Length < minCount)
            {
                var texs = Textures;
                Array.Resize(ref texs, minCount);
                Textures = texs;
            }
        }


        public override string ToString()
        {
            var vertinf = $"{VertexCount} vertices, {VertexLayout}";
            if (!string.IsNullOrEmpty(Name))
            {
                return $"{Name} : {vertinf}";
            }
            return vertinf;
        }
    }



    public class MeshBVH
    {
        public Vector3[] Vertices;
        public MeshBVHTriangle[] Triangles;
        public MeshBVHNode[] Nodes;
        public int[] NodeTriInds;

        public MeshBVH(Mesh m)
        {
            if (m == null) return;
            if (m.VertexData == null) return;
            if (m.Indices == null) return;

            Vertices = new Vector3[m.VertexCount];
            for (int i = 0; i < m.VertexCount; i++)
            {
                var v = m.GetVertexPosition(i);
                Vertices[i] = v;
            }

            var tmin = new Vector3(float.MaxValue);
            var tmax = new Vector3(float.MinValue);
            var tc = m.Indices.Length / 3;
            Triangles = new MeshBVHTriangle[tc];
            for (int i = 0; i < tc; i++)
            {
                var i0 = i * 3;
                var i1 = m.Indices[i0];
                var i2 = m.Indices[i0 + 1];
                var i3 = m.Indices[i0 + 2];
                var min = Vector3.Min(Vector3.Min(Vertices[i1], Vertices[i2]), Vertices[i3]);
                var max = Vector3.Max(Vector3.Max(Vertices[i1], Vertices[i2]), Vertices[i3]);
                tmin = Vector3.Min(tmin, min);
                tmax = Vector3.Max(tmax, max);
                Triangles[i] = new MeshBVHTriangle() { Index1 = i1, Index2 = i2, Index3 = i3, Box = new BoundingBox(min, max) };
            }

            var maxdepth = 8;
            var threshold = 10;
            var nodelist = new List<MeshBVHNode>();
            var nodetris = new List<int>();
            var l1 = new List<int>();
            var l2 = new List<int>();
            var finaltris = new List<int>();
            var root = new MeshBVHNode() { TriIndex = 0, TriCount = tc, Depth = maxdepth, Box = new BoundingBox(tmin, tmax), ChildIndex1 = -1, ChildIndex2 = -1 };
            nodelist.Add(root);
            for (int i = 0; i < tc; i++) nodetris.Add(i);

            for (int i = 0; i < nodelist.Count; i++)
            {
                var node = nodelist[i];
                if ((node.TriCount <= threshold) || (node.Depth <= 0))
                {
                    node.ChildIndex1 = -1;
                    node.ChildIndex2 = -1;
                    nodelist[i] = node;
                    continue;
                }

                l1.Clear();
                l2.Clear();
                var min = node.Box.Minimum;
                var max = node.Box.Maximum;
                var cen = node.Box.Center;
                var siz = node.Box.Size;
                BoundingBox b1, b2;
                if ((siz.X >= siz.Y) && (siz.X >= siz.Z))
                {
                    b1 = new BoundingBox(min, new Vector3(cen.X, max.Y, max.Z));
                    b2 = new BoundingBox(new Vector3(cen.X, min.Y, min.Z), max);
                }
                else if (siz.Y >= siz.Z)
                {
                    b1 = new BoundingBox(min, new Vector3(max.X, cen.Y, max.Z));
                    b2 = new BoundingBox(new Vector3(min.X, cen.Y, min.Z), max);
                }
                else
                {
                    b1 = new BoundingBox(min, new Vector3(max.X, max.Y, cen.Z));
                    b2 = new BoundingBox(new Vector3(min.X, min.Y, cen.Z), max);
                }

                var ti = node.TriIndex;
                for (var t = 0; t < node.TriCount; t++)
                {
                    var trii = nodetris[t + ti];
                    var tri = Triangles[trii];
                    if (tri.Box.Contains(b1) != ContainmentType.Disjoint)
                    {
                        l1.Add(trii);
                    }
                    if (tri.Box.Contains(b2) != ContainmentType.Disjoint)
                    {
                        l2.Add(trii);
                    }
                }

                var cdepth = node.Depth - 1;
                if (l1.Count > 0)
                {
                    var node1 = new MeshBVHNode() { Box = b1, Depth = cdepth, TriIndex = nodetris.Count, TriCount = l1.Count, ChildIndex1 = -1, ChildIndex2 = -1 };
                    node.ChildIndex1 = nodelist.Count;
                    nodetris.AddRange(l1);
                    nodelist.Add(node1);
                }
                if (l2.Count > 0)
                {
                    var node2 = new MeshBVHNode() { Box = b2, Depth = cdepth, TriIndex = nodetris.Count, TriCount = l2.Count, ChildIndex1 = -1, ChildIndex2 = -1 };
                    node.ChildIndex2 = nodelist.Count;
                    nodetris.AddRange(l2);
                    nodelist.Add(node2);
                }

                nodelist[i] = node;

            }

            for (int i = 0; i < nodelist.Count; i++)
            {
                var node = nodelist[i];
                if ((node.ChildIndex1 >= 0) || (node.ChildIndex2 >= 0))
                {
                    node.TriCount = 0;//only leaf nodes should have tris stored
                    node.TriIndex = -1;
                    nodelist[i] = node;
                    continue;
                }

                var oi = node.TriIndex;
                node.TriIndex = finaltris.Count;
                nodelist[i] = node;
                for (int j = 0; j < node.TriCount; j++)
                {
                    finaltris.Add(nodetris[oi + j]);
                }
            }

            Nodes = nodelist.ToArray();
            NodeTriInds = finaltris.ToArray();

        }

        public int RayIntersect(ref Ray ray, ref float hitdist, int nodei = 0)
        {
            var node = Nodes[nodei];
            if (ray.Intersects(node.Box) == false) return -1;

            int hit = -1;
            var nti = node.TriIndex;
            var ntc = node.TriCount;
            if (ntc > 0)
            {
                for (int i = 0; i < ntc; i++)
                {
                    var trii = NodeTriInds[nti + i];
                    var tri = Triangles[trii];
                    var v1 = Vertices[tri.Index1];
                    var v2 = Vertices[tri.Index2];
                    var v3 = Vertices[tri.Index3];
                    if (ray.Intersects(ref v1, ref v2, ref v3, out float d) && (d < hitdist) && (d > 0))
                    {
                        hitdist = d;
                        hit = trii;
                    }
                }
            }
            if (node.ChildIndex1 >= 0)
            {
                var hd = hitdist;
                var h = RayIntersect(ref ray, ref hd, node.ChildIndex1);
                if ((h >= 0) && (hd < hitdist))
                {
                    hitdist = hd;
                    hit = h;
                }
            }
            if (node.ChildIndex2 >= 0)
            {
                var hd = hitdist;
                var h = RayIntersect(ref ray, ref hd, node.ChildIndex2);
                if ((h >= 0) && (hd < hitdist))
                {
                    hitdist = hd;
                    hit = h;
                }
            }

            return hit;
        }

        public struct MeshBVHNode
        {
            public int TriIndex;//index into NodeTriInds
            public int TriCount;
            public int ChildIndex1;
            public int ChildIndex2;
            public int Depth;
            public BoundingBox Box;
        }
        public struct MeshBVHTriangle
        {
            public int Index1;//vertex indices
            public int Index2;
            public int Index3;
            public BoundingBox Box;
        }
    }







    public class MeshTriangle : TriangleBVHItem
    {
        public Mesh Owner;
        public int Index;//index of this triangle in the array
        public int Index1;//vertex indices
        public int Index2;
        public int Index3;

        public MeshTriangle(int i1, int i2, int i3)
        {
            Index1 = i1;
            Index2 = i2;
            Index3 = i3;
        }
        public MeshTriangle(Mesh owner, int index)
        {
            Owner = owner;
            Index = index;

            //assumes the first 12 bytes of each vertex are the position...
            var ii = index * 3;
            Index1 = owner.Indices[ii];
            Index2 = owner.Indices[ii + 1];
            Index3 = owner.Indices[ii + 2];
            Corner1 = owner.GetVertexPosition(Index1);
            Corner2 = owner.GetVertexPosition(Index2);
            Corner3 = owner.GetVertexPosition(Index3);
        }

    }




    public enum MeshRigMode : int
    {
        Default = 0, //use entity or piece skeleton directly (max 256 bones!)
        ModelRig = 1, //use rig from parent model if available (uses piece skeleton only - don't share between entities!)
        MeshRig = 2, //use rig on this mesh (uses piece skeleton only - don't share between entities!)
    }


}
