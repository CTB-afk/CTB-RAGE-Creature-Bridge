using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using CodeX.Core.Numerics;
using CodeX.Core.Physics;
using CodeX.Core.Utilities;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Core.Engine
{
    [TC(typeof(EXP))] public class Piece : BaseObject, MetaNode
    {
        public bool ImmediateLoad;//whether to load to gpu on render thread, or render content thread
        public float MetersPerUnit { get; set; } = 1.0f;
        public int MinShadowLod { get; set; } = -1;
        public int MaxShadowLod { get; set; } = -1;//limit shadow views to this lod if >= 0
        public Model[] AllModels { get; set; }
        public PieceLod[] Lods { get; set; }
        public BoundingBox BoundingBox { get; set; } //AABB of all models' vertices
        public BoundingSphere BoundingSphere { get; set; } //Smallest sphere containing all models
        public Skeleton Skeleton { get; set; }
        public Light[] Lights { get; set; }
        public BoundingBox LightsBox { get; set; } //AABB containing all lights
        public TexturePack TexturePack { get; set; } //textures contained in this piece
        public Collider Collider { get; set; }
        //TODO:
        //audio, particle effects



        public Piece() { }
        public Piece(Mesh mesh, float lodDist = 10000.0f) //convenience constructor
        {
            var m = new Model() { Meshes = new[] { mesh }, Name = mesh.Name };
            var l = new PieceLod() { Models = new[] { m }, LodDist = lodDist };
            Lods = new[] { l };
            Name = mesh.Name;
            UpdateAllModels();
            UpdateBounds();
            if (mesh is Shape s)
            {
                Collider = s.Collider;
            }
        }
        public Piece(float lodDist, params Mesh[] meshes) //convenience constructor
        {
            var name = meshes?[0].Name;
            var m = new Model() { Meshes = meshes, Name = name };
            var l = new PieceLod() { Models = new[] { m }, LodDist = lodDist };
            Lods = new[] { l };
            Name = name;
            UpdateAllModels();
            UpdateBounds();
        }
        public Piece(params Model[] models) //convenience constructor
        {
            var l = new PieceLod() { Models = models, LodDist = 10000.0f };
            Lods = new[] { l };
            UpdateAllModels();
            UpdateBounds();
        }


        public void UpdateAllModels()
        {
            var mc = 0;
            if (Lods != null)
            {
                for (int i = 0; i < Lods.Length; i++)
                {
                    var lod = Lods[i];
                    if (lod == null) continue;
                    if (lod.Models == null) continue;
                    mc += lod.Models.Length;
                }
                if (mc > 0)
                {
                    var arr = new Model[mc];
                    mc = 0;
                    var minShadowLod = -1;
                    var maxShadowLod = -1;
                    for (int i = 0; i < Lods.Length; i++)
                    {
                        var lod = Lods[i];
                        if (lod == null) continue;
                        if (lod.Models == null) continue;
                        for (int j = 0; j < lod.Models.Length; j++)
                        {
                            var m = lod.Models[j];
                            arr[mc] = m;
                            mc++;
                            if ((m != null) && m.RenderInShadowView)
                            {
                                maxShadowLod = i;
                                if (minShadowLod == -1) minShadowLod = i;
                            }
                        }
                    }
                    MinShadowLod = minShadowLod;
                    MaxShadowLod = maxShadowLod;
                    AllModels = arr;
                    return;
                }
            }
            MinShadowLod = -1;
            MaxShadowLod = -1;
            AllModels = null;
        }
        public void UpdateBounds()
        {
            if (AllModels != null)
            {
                var rad = 0.0f;
                var min = new Vector3(float.MaxValue);
                var max = new Vector3(float.MinValue);
                foreach (var model in AllModels)
                {
                    if (model?.Batch != null)
                    {
                        var box = model.Batch.GetBounds();
                        var cen = box.Center;
                        rad = Math.Max(rad, cen.Length() + box.Size.Length() * 0.5f);
                        min = Vector3.Min(min, box.Minimum);
                        max = Vector3.Max(max, box.Maximum);
                        continue;
                    }
                    if (model?.Meshes == null) continue;
                    foreach (var mesh in model.Meshes)
                    {
                        if (mesh == null) continue;
                        var cen = mesh.BoundingSphere.Center;
                        var box = mesh.BoundingBox;
                        var bone = Skeleton?.GetBone(mesh.BoneIndex);
                        if (bone != null)
                        {
                            cen = bone.AnimTransform.MultiplyW(cen);
                            box = box.Transform(bone.AnimTransform);
                        }
                        rad = Math.Max(rad, cen.Length() + mesh.BoundingSphere.Radius);
                        min = Vector3.Min(min, box.Minimum);
                        max = Vector3.Max(max, box.Maximum);
                    }
                }

                if (min == new Vector3(float.MaxValue)) min = Vector3.Zero;
                if (max == new Vector3(float.MinValue)) max = Vector3.Zero;

                BoundingBox = new BoundingBox(min, max);
                BoundingSphere = new BoundingSphere(Vector3.Zero, rad);//this could be much better...
            }
            else if (Collider != null)
            {
                BoundingBox = Collider.BoundingBox;
                BoundingSphere = new BoundingSphere(BoundingBox.Center, BoundingBox.Size.Length() * 0.5f);
            }
            if (Lights != null)
            {
                var min = new Vector3(float.MaxValue);
                var max = new Vector3(float.MinValue);
                foreach (var light in Lights)
                {
                    if (light == null) continue;
                    var box = light.BoundingBox;
                    var bone = Skeleton?.GetBone(light.Params.BoneIndex);
                    if (bone != null)
                    {
                        box = box.Transform(bone.AnimTransform);
                    }
                    min = Vector3.Min(min, box.Minimum);
                    max = Vector3.Max(max, box.Maximum);
                }
                if (min == new Vector3(float.MaxValue)) min = Vector3.Zero;
                if (max == new Vector3(float.MinValue)) max = Vector3.Zero;
                LightsBox = new BoundingBox(min, max);
                if (BoundingBox.Minimum == BoundingBox.Maximum)
                {
                    BoundingBox = LightsBox;
                }
            }
        }

        public void UpdateRigs()
        {
            if (AllModels != null)
            {
                for (int i = 0; i < AllModels.Length; i++)
                {
                    var model = AllModels[i];
                    if (model == null) continue;
                    if (model.Rig != null) model.Rig.UpdateThisFrame = true;
                    if (model.Meshes != null)
                    {
                        for (int j = 0; j < model.Meshes.Length; j++)
                        {
                            var mesh = model.Meshes[j];
                            if (mesh?.Rig != null) mesh.Rig.UpdateThisFrame = true;
                        }
                    }
                }
            }
        }


        public bool RayIntersect(SceneRayIntersection ri)
        {
            var hit = false;
            var origray = ri.Ray;

            if (ri.Flag(SceneRayIntersectionFlags.Light))
            {
                if (Lights != null)
                {
                    for (int i = 0; i < Lights.Length; i++)
                    {
                        var light = Lights[i];
                        if (light == null) continue;
                        var bone = Skeleton?.GetBone(light.Params.BoneIndex);
                        if (bone != null)
                        {
                            ri.Ray.Position = bone.AnimTransformInv.MultiplyW(origray.Position);
                            ri.Ray.Direction = bone.AnimTransformInv.MultiplyRot(origray.Direction);
                        }
                        if (light.RayIntersect(ri))
                        {
                            ri.CurrentHitPiece = this;
                            ri.CurrentHitLight = light;
                            ri.CurrentHitBone = bone;
                            hit = true;
                        }
                        ri.Ray = origray;
                    }
                }
            }
            if (ri.Flag(SceneRayIntersectionFlags.Entity))
            {
                if (Lods == null) return false;
                if (Lods.Length < 1) return false;

                var lod = Lods[0];
                if (lod == null) return false;
                if (lod.Models == null) return false;

                for (int i = 0; i < lod.Models.Length; i++)
                {
                    var model = lod.Models[i];
                    if (model == null) continue;
                    if (model.Enabled == false) continue;
                    if (model.RenderInMainView == false) continue;
                    if (model.Batch != null)
                    {
                        if (model.Batch.RayIntersect(ri))
                        {
                            ri.CurrentHitPiece = this;
                            ri.CurrentHitModel = model;
                            hit = true;
                        }
                        continue;
                    }
                    if (model.Meshes == null) continue;
                    for (int j = 0; j < model.Meshes.Length; j++)
                    {
                        var mesh = model.Meshes[j];
                        if (mesh == null) continue;
                        if (mesh.Enabled == false) continue;
                        var bone = Skeleton?.GetBone(mesh.BoneIndex);
                        if (bone != null)
                        {
                            ri.Ray.Position = bone.AnimTransformInv.MultiplyW(origray.Position);
                            ri.Ray.Direction = bone.AnimTransformInv.MultiplyRot(origray.Direction);
                        }
                        if (mesh.RayIntersect(ri))
                        {
                            ri.CurrentHitPiece = this;
                            ri.CurrentHitModel = model;
                            ri.CurrentHitBone = bone;
                            hit = true;
                        }
                        ri.Ray = origray;
                    }
                }
            }

            return hit;
        }



        public virtual void GetEditableParts(List<EditablePart> parts, JenkHash type)
        {
            switch (type)
            {
                case 0x9629054C://"Collision"
                    if (Collider != null) parts.Add(Collider);
                    break;
                //case 0x5857FA39://"Navmesh"
                //    break;
            }
        }



        public virtual void Read(MetaNodeReader reader)
        {
            Enabled = reader.ReadBool("Enabled");
            ImmediateLoad = reader.ReadBool("ImmediateLoad");
            MetersPerUnit = reader.ReadSingle("MetersPerUnit");
            BoundingBox = reader.ReadStruct<BoundingBox>("BoundingBox");
            BoundingSphere = reader.ReadStruct<BoundingSphere>("BoundingSphere");
            Skeleton = reader.ReadNode<Skeleton>("Skeleton");
            Collider = reader.ReadNode<Collider>("Collider");
            Lights = reader.ReadNodeArray<Light>("Lights");
            Lods = reader.ReadNodeArray<PieceLod>("Lods");
            //TODO: TexturePack
        }
        public virtual void Write(MetaNodeWriter writer)
        {
            writer.WriteBool("Enabled", Enabled);
            writer.WriteBool("ImmediateLoad", ImmediateLoad);
            writer.WriteSingle("MetersPerUnit", MetersPerUnit);
            writer.WriteStruct("BoundingBox", BoundingBox);
            writer.WriteStruct("BoundingSphere", BoundingSphere);
            writer.WriteNode("Skeleton", Skeleton);
            writer.WriteNode("Collider", Collider);
            writer.WriteNodeArray("Lights", Lights);
            writer.WriteNodeArray("Lods", Lods);
            //TODO: TexturePack
        }



        public static Piece CreateCompound(string name, Shape[] shapes, Matrix3x4[] xforms, bool useskel = false)
        {
            var skel = useskel ? Skeleton.Create(xforms) : null;
            var colls = new List<Collider>();
            for (int i = 0; i < shapes.Length; i++)
            {
                var shape = shapes[i];
                if (useskel)
                {
                    shape.BoneIndex = i + 1;
                }
                else
                {
                    shape.MeshTransformMode = 1;
                    shape.MeshTransform = xforms[i];
                    shape.BuildBVH();
                    shape.UpdateBounds();
                }
                if (shape.Collider != null)
                {
                    if (useskel)
                    {
                        shape.Collider.BoneIndex = i + 1;
                    }
                    else
                    {
                        shape.Collider.PartTransform = xforms[i];
                    }
                    colls.Add(shape.Collider);
                }
            }
            var coll = Collider.CreateCompound(colls.ToArray());
            var model = new Model() { Meshes = shapes };
            var p = new Piece();
            var plod = new PieceLod() { Models = new[] { model }, LodDist = 10000.0f };
            p.Name = name;
            p.Lods = new[] { plod };
            p.Skeleton = skel;
            p.Collider = coll;
            p.UpdateAllModels();
            p.UpdateBounds();
            return p;
        }



        public override string ToString()
        {
            var nstr = (Name != null) ? $"{Name} : " : "";
            var mstr = (AllModels != null) ? $"{AllModels.Length} models, {Lods?.Length ?? 0} lods" : null;
            var cstr = (Collider != null) ? $"Collider: {Collider.ToString()}" : null;
            if (mstr != null)
            {
                nstr += mstr;
                if (cstr != null) nstr += ", " + cstr;
            }
            else if (cstr != null)
            {
                nstr += cstr;
            }
            return nstr;
        }
    }
    [TC(typeof(EXP))] public class PieceLod : MetaNode
    { 
        public Model[] Models { get; set; }
        public float LodDist { get; set; }

        public virtual void Read(MetaNodeReader reader)
        {
            LodDist = reader.ReadSingle("LodDist");
            Models = reader.ReadNodeArray<Model>("Models");
        }
        public virtual void Write(MetaNodeWriter writer)
        {
            writer.WriteSingle("LodDist", LodDist);
            writer.WriteNodeArray("Models", Models);
        }

        public override string ToString()
        {
            return $"{Models?.Length ?? 0} models, LodDist: {LodDist}";
        }
    }
    [TC(typeof(EXP))] public class PiecePack : FilePack
    {
        public Piece Piece { get; set; }
        public Dictionary<JenkHash, Piece> Pieces { get; set; }

        public PiecePack() : base(null) { }
        public PiecePack(GameArchiveFileInfo info) : base(info)
        { }

        public override void Load(byte[] data)
        {
            //TODO
        }
        public override byte[] Save()
        {
            //TODO
            return null;
        }
        public override void Read(MetaNodeReader reader)
        {
        }
        public override void Write(MetaNodeWriter writer)
        {
        }
    }


}
