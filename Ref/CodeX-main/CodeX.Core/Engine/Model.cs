using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Core.Engine
{
    [TC(typeof(EXP))] public class Model : BaseObject, MetaNode
    {
        public bool RenderInMainView { get; set; } = true;
        public bool RenderInShadowView { get; set; } = true;
        public bool RenderInEnvmapView { get; set; } = true;
        public Mesh[] Meshes { get; set; }
        public ModelBatch Batch { get; set; }
        public SkeletonRig Rig { get; set; }

        public Model() { }
        public Model(params Mesh[] meshes)
        {
            Meshes = meshes;
        }

        public virtual void Read(MetaNodeReader reader)
        {
            Enabled = reader.ReadBool("Enabled");
            RenderInMainView = reader.ReadBool("RenderInMainView");
            RenderInShadowView = reader.ReadBool("RenderInShadowView");
            RenderInEnvmapView = reader.ReadBool("RenderInEnvmapView");
            Meshes = reader.ReadNodeArray<Mesh>("Meshes");
            //TODO: handle ModelBatch node
            //TODO: handle Rig node
        }
        public virtual void Write(MetaNodeWriter writer)
        {
            writer.WriteBool("Enabled", Enabled);
            writer.WriteBool("RenderInMainView", RenderInMainView);
            writer.WriteBool("RenderInShadowView", RenderInShadowView);
            writer.WriteBool("RenderInEnvmapView", RenderInEnvmapView);
            writer.WriteNodeArray("Meshes", Meshes);
            //TODO: handle ModelBatch node
            //TODO: handle Rig node
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool RenderInView(SceneViewType viewType)
        {
            if (Enabled == false) return false;
            switch (viewType)
            {
                default: return RenderInMainView;
                case SceneViewType.ShadowMap: return RenderInShadowView;
                case SceneViewType.EnviroMap: return RenderInEnvmapView;
            }
        }


        public override string ToString()
        {
            var meshinf = $"{Meshes?.Length ?? 0} meshes";
            if (Batch != null)
            {
                meshinf = $"{meshinf}, {Batch.InstanceCount} instances";
            }
            if (!string.IsNullOrEmpty(Name))
            {
                return $"{Name} : {meshinf}";
            }
            return meshinf;
        }
    }

    public class ModelBatch
    {
        public Model Model;
        public byte[] Data;
        public int InstanceCount;
        public int InstanceLayout = 101;
        public int StructureSize = 64;
        public ModelBatchBVH BVH;

        public ModelBatch(Model model, ModelBatchInstance[] insts)
        {
            Model = model;
            if ((insts != null) && (insts.Length > 0))
            {
                InstanceCount = insts.Length;
                Data = BufferUtil.GetByteArray(insts);
            }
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
            BVH = new ModelBatchBVH(this);
        }

        public bool RayIntersect(SceneRayIntersection ri)
        {
            if (InstanceLayout != 101) return false;

            if (BVH == null) EnsureBVH();
            if (BVH == null) return false;

            var hit = BVH.RayIntersect(ri);

            return hit;
        }

        public BoundingBox GetDefaultBox()
        {
            var modelbox = new BoundingBox();
            var meshes = Model?.Meshes;
            if ((meshes != null) && (meshes.Length > 0))
            {
                modelbox = new BoundingBox(new Vector3(float.MaxValue), new Vector3(float.MinValue));
                for (int i = 0; i < meshes.Length; i++)
                {
                    var mesh = meshes[i];
                    var meshbox = mesh.BoundingBox;
                    modelbox.Minimum = Vector3.Min(modelbox.Minimum, meshbox.Minimum);
                    modelbox.Maximum = Vector3.Max(modelbox.Maximum, meshbox.Maximum);
                }
            }
            return modelbox;
        }
        public BoundingBox GetBounds()
        {
            var dbox = GetDefaultBox();
            if (InstanceCount <= 0) return dbox;
            var box = new BoundingBox(new Vector3(float.MaxValue), new Vector3(float.MinValue));
            for (int i = 0; i < InstanceCount; i++)
            {
                var inst = GetInstance(i);
                var ibox = inst.GetBounds(dbox);
                box.Minimum = Vector3.Min(box.Minimum, ibox.Minimum);
                box.Maximum = Vector3.Max(box.Maximum, ibox.Maximum);
            }
            return box;
        }
        public Matrix4x4 GetInstanceTransform(int i)
        {
            Matrix4x4 imat;
            if (InstanceLayout == 101)
            {
                var inst = BufferUtil.ReadStruct<ModelBatchInstance>(Data, i * StructureSize);
                imat = inst.GetTransform();
            }
            else
            {
                imat = Matrix4x4.Identity;
            }
            return imat;
        }
        public ModelBatchInstance GetInstance(int i)
        {
            return BufferUtil.ReadStruct<ModelBatchInstance>(Data, i * StructureSize);
        }
    }
    public struct ModelBatchInstance
    {
        public Matrix3x4 Matrix;
        public float ParamX;//size X or radius
        public float ParamY;//size Y or length
        public float ParamZ;//size Z
        public uint ParamW;//low byte: transform type: 0=normal, 1=box, 2=sphere, 3=capsule, 4=cylinder ... high bytes: rgb

        public Vector3 GetPosition()
        {
            return Matrix.Translation;
        }
        public Matrix4x4 GetTransform()
        {
            var imat = new Matrix4x4();
            imat.Row1(Matrix.Row1);
            imat.Row2(Matrix.Row2);
            imat.Row3(Matrix.Row3);
            //imat.Row4(new Vector4(0, 0, 0, 1));
            imat.Column4(new Vector4(0, 0, 0, 1));
            imat.Translation = Matrix.Translation;
            return imat;
        }
        public BoundingBox GetBounds(BoundingBox defaultbox)
        {
            var imat = GetTransform();
            var bb = defaultbox;
            var type = ParamW & 0xFF;
            switch (type)
            {
                default://meshes (use default box)
                    break;
                case 1://box
                    bb = new BoundingBox(new Vector3(-ParamX, -ParamY, -ParamZ), new Vector3(ParamX, ParamY, ParamZ));
                    break;
                case 2://sphere
                    bb = new BoundingBox(new Vector3(-ParamX), new Vector3(ParamX));
                    break;
                case 3://capsule
                    bb = new BoundingBox(new Vector3(-ParamX), new Vector3(ParamX, ParamX + ParamY, ParamX));
                    break;
                case 4://cylinder
                    bb = new BoundingBox(new Vector3(-ParamX, 0, -ParamX), new Vector3(ParamX, ParamY, ParamX));
                    break;
            }
            return bb.Transform(imat);
        }
    }

    public class ModelBatchBVH
    {
        public ModelBatch Batch;
        public ModelBatchBVHInst[] Insts;
        public ModelBatchBVHNode[] Nodes;
        public int[] NodeInstInds;


        public ModelBatchBVH(ModelBatch batch)
        {
            Batch = batch;

            var modelbox = batch.GetDefaultBox();

            var data = batch.Data;
            if (data == null) return;

            var count = batch.InstanceCount;
            if (count <= 0) return;

            var tmin = new Vector3(float.MaxValue);
            var tmax = new Vector3(float.MinValue);

            Insts = new ModelBatchBVHInst[count];
            for (int i = 0; i < count; i++)
            {
                var inst = batch.GetInstance(i);
                var instbox = inst.GetBounds(modelbox);
                var instmat = inst.GetTransform();

                Insts[i].Box = instbox;
                Insts[i].TransformInv = Matrix4x4Ext.Invert(instmat);
                Insts[i].Type = inst.ParamW & 0xFF;
                Insts[i].Params = new Vector3(inst.ParamX, inst.ParamY, inst.ParamZ);

                tmin = Vector3.Min(tmin, Insts[i].Box.Minimum);
                tmax = Vector3.Max(tmax, Insts[i].Box.Maximum);
            }




            var maxdepth = 8;
            var threshold = 10;
            var nodelist = new List<ModelBatchBVHNode>();
            var nodeinsts = new List<int>();
            var l1 = new List<int>();
            var l2 = new List<int>();
            var finalinsts = new List<int>();
            var root = new ModelBatchBVHNode() { InstIndex = 0, InstCount = count, Depth = maxdepth, Box = new BoundingBox(tmin, tmax), ChildIndex1 = -1, ChildIndex2 = -1 };
            nodelist.Add(root);
            for (int i = 0; i < count; i++) nodeinsts.Add(i);

            for (int i = 0; i < nodelist.Count; i++)
            {
                var node = nodelist[i];
                if ((node.InstCount <= threshold) || (node.Depth <= 0))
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

                var ti = node.InstIndex;
                for (var t = 0; t < node.InstCount; t++)
                {
                    var insti = nodeinsts[t + ti];
                    var inst = Insts[insti];
                    if (inst.Box.Contains(b1) != ContainmentType.Disjoint)
                    {
                        l1.Add(insti);
                    }
                    if (inst.Box.Contains(b2) != ContainmentType.Disjoint)
                    {
                        l2.Add(insti);
                    }
                }

                var cdepth = node.Depth - 1;
                if (l1.Count > 0)
                {
                    var node1 = new ModelBatchBVHNode() { Box = b1, Depth = cdepth, InstIndex = nodeinsts.Count, InstCount = l1.Count, ChildIndex1 = -1, ChildIndex2 = -1 };
                    node.ChildIndex1 = nodelist.Count;
                    nodeinsts.AddRange(l1);
                    nodelist.Add(node1);
                }
                if (l2.Count > 0)
                {
                    var node2 = new ModelBatchBVHNode() { Box = b2, Depth = cdepth, InstIndex = nodeinsts.Count, InstCount = l2.Count, ChildIndex1 = -1, ChildIndex2 = -1 };
                    node.ChildIndex2 = nodelist.Count;
                    nodeinsts.AddRange(l2);
                    nodelist.Add(node2);
                }

                nodelist[i] = node;

            }

            for (int i = 0; i < nodelist.Count; i++)
            {
                var node = nodelist[i];
                if ((node.ChildIndex1 >= 0) || (node.ChildIndex2 >= 0))
                {
                    node.InstCount = 0;//only leaf nodes should have insts stored
                    node.InstIndex = -1;
                    nodelist[i] = node;
                    continue;
                }

                var oi = node.InstIndex;
                node.InstIndex = finalinsts.Count;
                nodelist[i] = node;
                for (int j = 0; j < node.InstCount; j++)
                {
                    finalinsts.Add(nodeinsts[oi + j]);
                }
            }

            Nodes = nodelist.ToArray();
            NodeInstInds = finalinsts.ToArray();


        }

        public bool RayIntersect(SceneRayIntersection ri, int nodei = 0)
        {
            var node = Nodes[nodei];
            if (ri.Ray.Intersects(ref node.Box) == false) return false;

            var meshes = Batch.Model?.Meshes;
            var hit = false;
            var nii = node.InstIndex;
            var nic = node.InstCount;
            if (nic > 0)
            {
                for (int i = 0; i < nic; i++)
                {
                    var insti = NodeInstInds[nii + i];
                    var inst = Insts[insti];
                    if (ri.Ray.Intersects(ref inst.Box, out float bhd) && (bhd < ri.CurrentHitDist))
                    {
                        var origRay = ri.Ray;
                        var localRay = new Ray();
                        localRay.Position = inst.TransformInv.MultiplyW(ri.Ray.Position);//this probably has precision issues?
                        localRay.Direction = inst.TransformInv.MultiplyRot(ri.Ray.Direction);
                        ri.Ray = localRay;

                        switch (inst.Type)
                        {
                            default://meshes
                                if (meshes != null)
                                {
                                    for (int j = 0; j < meshes.Length; j++)
                                    {
                                        var mesh = meshes[j];
                                        if (mesh == null) continue;
                                        if (mesh.Enabled == false) continue;
                                        if (mesh.RayIntersect(ri))
                                        {
                                            ri.CurrentHitModel = Batch.Model;
                                            hit = true;
                                        }
                                    }
                                }
                                break;
                            case 1://box
                                var ibox = new BoundingBox(inst.Params * -0.5f, inst.Params * 0.5f);
                                if (ri.Ray.Intersects(ref ibox, out float iboxhd) && (iboxhd < ri.CurrentHitDist))
                                {
                                    ri.CurrentHitDist = iboxhd;
                                    ri.CurrentHitModel = Batch.Model;
                                    hit = true;
                                }
                                break;
                            case 2://sphere
                                var isph = new BoundingSphere(Vector3.Zero, inst.Params.X);
                                if (ri.Ray.Intersects(ref isph, out float isphhd) && (isphhd < ri.CurrentHitDist))
                                {
                                    ri.CurrentHitDist = isphhd;
                                    ri.CurrentHitModel = Batch.Model;
                                    hit = true;
                                }
                                break;
                            case 3://capsule
                                var icap = new BoundingCapsule(inst.Params.X, inst.Params.Y);
                                if (ri.Ray.Intersects(ref icap, out float icaphd) && (icaphd < ri.CurrentHitDist))
                                {
                                    ri.CurrentHitDist = icaphd;
                                    ri.CurrentHitModel = Batch.Model;
                                    hit = true;
                                }
                                break;
                            case 4://cylinder
                                var icyl = new BoundingCylinder(inst.Params.X, inst.Params.Y);
                                if (ri.Ray.Intersects(ref icyl, out float icylhd, out var icylnorm) && (icylhd < ri.CurrentHitDist))
                                {
                                    ri.CurrentHitDist = icylhd;
                                    ri.CurrentHitModel = Batch.Model;
                                    hit = true;
                                }
                                break;
                        }

                        ri.Ray = origRay;
                    }
                }
            }
            if (node.ChildIndex1 >= 0)
            {
                if (RayIntersect(ri, node.ChildIndex1))
                {
                    hit = true;
                }
            }
            if (node.ChildIndex2 >= 0)
            {
                if (RayIntersect(ri, node.ChildIndex2))
                {
                    hit = true;
                }
            }

            return hit;
        }


        public struct ModelBatchBVHNode
        {
            public int InstIndex;//index into NodeInstInds
            public int InstCount;
            public int ChildIndex1;
            public int ChildIndex2;
            public int Depth;
            public BoundingBox Box;
        }
        public struct ModelBatchBVHInst
        {
            public BoundingBox Box;
            public Matrix4x4 TransformInv;
            public uint Type;//0=default(mesh), 1=box, 2=sphere, 3=capsule, 4=cylinder
            public Vector3 Params;
        }

    }

}
