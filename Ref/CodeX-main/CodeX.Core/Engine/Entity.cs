using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using System.Threading;
using CodeX.Core.Numerics;
using CodeX.Core.Physics;
using CodeX.Core.Shaders;
using CodeX.Core.Utilities;
using MI = System.Runtime.CompilerServices.MethodImplAttribute;
using MO = System.Runtime.CompilerServices.MethodImplOptions;

namespace CodeX.Core.Engine
{
    public class Entity : BaseObject
    {
        public Level Level;
        public Entity LodParent;
        public HashSet<Entity> LodChildren;
        public Entity AttachedTo;
        public Vector3 Scale { get; set; } = Vector3.One;
        public Vector3 Position { get; set; } = Vector3.Zero;
        public Vector3L Position64 = Vector3L.Zero;
        public Quaternion Orientation { get; set; } = Quaternion.Identity;
        public Quaternion OrientationInv = Quaternion.Identity;
        public Matrix4x4 LocalTransform = Matrix4x4.Identity;
        public Matrix4x4 WorldTransform = Matrix4x4.Identity;
        public Matrix4x4 WorldTransformInv = Matrix4x4.Identity;
        public BoundingBox BoundingBox;
        public BoundingSphere BoundingSphere;
        public Piece Piece { get; set; }
        public Light[] Lights;
        public BoundingBox LightsBox;//in local space
        public bool LightsEnabled = true;//use EnableLights method to change this
        public Skeleton Skeleton;
        public EntityBatch Batch;
        public EntityBatchLod BatchLod;
        public int LodLevel;//indicates how many child levels are beneath this one
        public float LodDistMax;//the max distance this entity is visible at
        public float LodDistMin;//the distance to force switch to child entities
        public int ParentIndex = -1;//index of the parent entity in the parent or owner level
        public bool ParentInParentLevel;//indicates if the parent entity is in the parent level or the owner level
        public bool UseBoundingSphere;//otherwise, box is used for culling
        public float StreamingDistance; //used for calculating LODs and streaming etc
        public float CurrentDistance; //updated on a per-view basis, for distance sort
        public int PieceLodOverride = -1;//force a specific piece lod to use
        public float ColourTintValue;//index in a tint palette to use (normalised UV value)
        public ShaderConfig ShaderOverride;//use a specific shader for this whole entity
        public bool RequireRenderThreadSync;//enables calling RenderThreadSync method for this entity (has to be set in Update for every required frame)
        public bool NeedsRenderable;
        public int PhysicsHandle = -1;
        public PhysicsObjectType PhysicsType = PhysicsObjectType.Static;
        public Vector3 Velocity;
        public Vector3 AngularVelocity;
        public bool DisableMouseSelect;
        public bool DisablePhysics;//entity won't get added to physics sim, even if it has a collider
        public Animator Animator;

        public Entity() { }
        public Entity(Piece p) 
        {
            Name = p?.Name;
            SetPiece(p);
            UpdateBounds();
        }
        public Entity(Piece p, Vector3 pos)
        {
            Name = p?.Name;
            SetPiece(p);
            Position = pos;
            UpdateBounds();
        }
        public Entity(Piece p, Vector3 pos, Quaternion ori)
        {
            Name = p?.Name;
            SetPiece(p);
            Position = pos;
            Orientation = ori;
            OrientationInv = Quaternion.Inverse(ori);
            UpdateBounds();
        }
        public Entity(Piece p, Vector3 pos, Quaternion ori, Vector3 sca)
        {
            Name = p?.Name;
            SetPiece(p);
            Position = pos;
            Orientation = ori;
            OrientationInv = Quaternion.Inverse(ori);
            Scale = sca;
            UpdateBounds();
        }
        public Entity(Mesh mesh, bool updateBounds = true)
        {
            var p = new Piece(mesh);
            Name = p.Name;
            SetPiece(p);
            if (updateBounds)
            {
                UpdateBounds();
            }
        }
        public Entity(Mesh mesh, Vector3 pos) : this(mesh, false)
        {
            Position = pos;
            UpdateBounds();
        }
        public Entity(Mesh mesh, Vector3 pos, Quaternion ori) : this(mesh, false)
        {
            Position = pos;
            Orientation = ori;
            OrientationInv = Quaternion.Inverse(ori);
            UpdateBounds();
        }
        public Entity(Mesh mesh, Vector3 pos, Quaternion ori, Vector3 sca) : this(mesh, false)
        {
            Position = pos;
            Orientation = ori;
            OrientationInv = Quaternion.Inverse(ori);
            Scale = sca;
            UpdateBounds();
        }
        public Entity(Light light, Vector3 pos)
        {
            Name = light?.Name;
            Position = pos;
            var p = new Piece() { Lights = new[] { light } };
            light.Piece = p;
            light.Entity = this;
            p.UpdateBounds();
            SetPiece(p);
            UpdateBounds();
        }

        public virtual void SetPiece(Piece p)
        {
            Piece = p;
            //Skeleton = p?.Skeleton;

            if (p != null)
            {
                if (p.Lods != null)
                {
                    var ld = 0.0f;
                    for (int i = 0; i < p.Lods.Length; i++)
                    {
                        if (p.Lods[i] != null)
                        {
                            ld = Math.Max(ld, p.Lods[i].LodDist);
                        }
                    }
                    LodDistMax = ld; //todo: move this somewhere else
                }
                EnsurePieceLightInstances();
            }

        }

        public void SetScale(Vector3 scale, bool updateBounds = true)
        {
            Scale = scale;
            if (updateBounds) UpdateBounds();
        }
        public void SetPosition(Vector3 position, bool updateBounds = true)
        {
            Position = position;
            if (updateBounds) UpdateBounds();
        }
        public void SetOrientation(Quaternion orientation, bool updateBounds = true)
        {
            Orientation = orientation;
            OrientationInv = Quaternion.Inverse(orientation);
            if (updateBounds) UpdateBounds();
        }
        public void SetTransform(Vector3 position, Quaternion orientation, Vector3 scale, bool updateBounds = true)
        {
            Position = position;
            Orientation = orientation;
            OrientationInv = Quaternion.Inverse(orientation);
            Scale = scale;
            if (updateBounds) UpdateBounds();
        }
        public void SetTransform(Vector3 position, Quaternion orientation, bool updateBounds = true)
        {
            Position = position;
            Orientation = orientation;
            OrientationInv = Quaternion.Inverse(orientation);
            if (updateBounds) UpdateBounds();
        }
        public void SetTransform(Vector3 position, Vector3 scale, bool updateBounds = true)
        {
            Position = position;
            Scale = scale;
            if (updateBounds) UpdateBounds();
        }


        public void AddLodChild(Entity e)
        {
            if (LodChildren == null)
            {
                LodChildren = new HashSet<Entity>();
            }
            LodChildren.Add(e);
        }
        public void RemoveLodChild(Entity e)
        {
            if (LodChildren != null)
            {
                LodChildren.Remove(e);
                if (LodChildren.Count == 0)
                {
                    LodChildren = null;
                }
            }
        }


        public virtual void UpdateLocalTransform()
        {
            //calculate the local transform matrix from position,scale,orientation
            LocalTransform = Matrix4x4Ext.Transformation(Scale, Orientation, Position);
        }
        public virtual void UpdateWorldTransform()
        {
            //calculate the final world transform matrix from the local transform and the AttachedTo transform
            UpdateLocalTransform();
            if (AttachedTo != null)
            {
                WorldTransform = LocalTransform * AttachedTo.WorldTransform;
            }
            else
            {
                WorldTransform = LocalTransform;
            }
            Matrix4x4.Invert(WorldTransform, out WorldTransformInv);
        }
        public virtual void UpdateBounds()
        {
            //calculate bounding box from the piece and the scale/pos/ori
            if (Piece != null)
            {
                UpdateBoundsFromLocal(Piece.BoundingSphere, Piece.BoundingBox, false, true);
            }
            else
            {
                UpdateWorldTransform();
                BoundingSphere = new BoundingSphere(Position, 1);
                BoundingBox = new BoundingBox(Position - Vector3.One, Position + Vector3.One);
            }
        }
        public void UpdateBounds(ref BoundingSphere bs, ref BoundingBox bb)
        {
            //### probably don't use this. override UpdateBounds() instead?
            UpdateBoundsFromLocal(bs, bb, false, true);
        }

        [MI(MO.AggressiveInlining)]
        public void UpdateBoundsFromLocal(BoundingSphere bs, BoundingBox bb, bool usepiece = true, bool uselights = true)
        {
            //calculate bounding box from the given box and sphere, and the scale/pos/ori
            UpdateWorldTransform();
            if (usepiece && (Piece != null))
            {
                bb.Minimum = Vector3.Min(bb.Minimum, Piece.BoundingBox.Minimum);
                bb.Maximum = Vector3.Max(bb.Maximum, Piece.BoundingBox.Maximum);
                bs.Radius = MathF.Max(bs.Radius, Piece.BoundingSphere.Radius);
            }
            if (uselights && (Lights != null))
            {
                bb.Minimum = Vector3.Min(bb.Minimum, LightsBox.Minimum);
                bb.Maximum = Vector3.Max(bb.Maximum, LightsBox.Maximum);
            }
            BoundingSphere = new BoundingSphere() //this could be much better!
            {
                Center = (Orientation.Multiply(bs.Center) * Scale) + Position,
                Radius = bs.Radius * Math.Max(Scale.X, Math.Max(Scale.Y, Scale.Z))
            };
            if (Orientation == Quaternion.Identity)
            {
                BoundingBox = new BoundingBox()
                {
                    Minimum = (Vector3.Min(bb.Minimum, bb.Maximum) * Scale) + Position,
                    Maximum = (Vector3.Max(bb.Minimum, bb.Maximum) * Scale) + Position
                };
            }
            else
            {
                var mat = LocalTransform;// Matrix.Transformation(Vector3.Zero, Quaternion.Identity, Scale, Vector3.Zero, Orientation, Position);
                var matabs = mat.Abs();
                var bbcenter = (bb.Maximum + bb.Minimum) * 0.5f;
                var bbextent = (bb.Maximum - bb.Minimum) * 0.5f;
                var ncenter = Matrix4x4Ext.TransformCoordinate(bbcenter, mat);
                var nextent = Vector3.TransformNormal(bbextent, matabs).Abs();
                BoundingBox = new BoundingBox()
                {
                    Minimum = ncenter - nextent,
                    Maximum = ncenter + nextent,
                };
            }
        }

        public void UpdateNeedsRenderable()
        {
            NeedsRenderable = (Skeleton != null) || (Lights != null) || (Batch != null) || (BatchLod != null) || (ShaderOverride != null);
        }

        public virtual void RenderThreadSync() { } //use to update renderthread sensitive data such as shader params, don't forget to set RequireRenderThreadSync to true

        public virtual void OnLevelChanged(Level oldLevel) { }

        public void SetLights(params Light[] lights)
        {
            if ((lights?.Length ?? 0) == 0) lights = null;
            Lights = lights;
            UpdateLightsBox();
            UpdateNeedsRenderable();
        }
        public void UpdateLightsBox()
        {
            if (Lights == null) return;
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
        }
        public void EnableLights(bool enable)
        {
            if (Lights == null) return;
            var d = !enable;
            foreach (var l in Lights)
            {
                l.Params.Disabled = d;
            }
            LightsEnabled = enable;
        }
        public void EnsurePieceLightInstances()
        {
            if ((Lights == null) && (Piece?.Lights != null))//create light instances
            {
                var pl = Piece.Lights;
                var lights = new Light[pl.Length];
                for (int i = 0; i < pl.Length; i++)
                {
                    lights[i] = pl[i].Clone();
                    lights[i].Entity = this;
                }
                Lights = lights;
                LightsBox = Piece.LightsBox;
                UpdateNeedsRenderable();
            }
        }

        public void SetSkeleton(Skeleton s)
        {
            Skeleton = s;
            UpdateNeedsRenderable();
        }
        public void SetBatch(EntityBatch b)
        {
            Batch = b;
            UpdateNeedsRenderable();
        }
        public void SetBatchLod(EntityBatchLod bl)
        {
            BatchLod = bl;
            UpdateNeedsRenderable();
        }
        public void SetShaderOverride(ShaderConfig sc)
        {
            ShaderOverride = sc;
            UpdateNeedsRenderable();
        }


        public bool RayIntersect(SceneRayIntersection ri)
        {
            float bbdist;
            var bbox = BoundingBox;
            if (ri.Flag(SceneRayIntersectionFlags.Light))
            {
                //expand bounding box to include lights if necessary
                if (Lights != null)
                {
                    bbox = LightsBox.Transform(WorldTransform);
                }
            }
            if (ri.Ray.Intersects(ref bbox, out bbdist) == false) return false;

            bbdist *= Level?.MetersPerUnit ?? 1.0f;

            if (bbdist > ri.CurrentHitDist) return false;//there's already a closer hit.

            if ((Piece == null) && (Lights == null))
            {
                ////should this ignore entities with no piece?
                //ri.CurrentHitDist = bbdist;
                //ri.CurrentHitEntity = this;
                return false;//or true?
            }

            if (Batch != null)
            {
                if (Batch.RayIntersect(ri))
                {
                    ri.CurrentHitEntity = this;
                    return true;
                }
                return false;
            }
            else if (BatchLod?.Batch != null)
            {
                if (BatchLod.Batch.RayIntersect(ri))
                {
                    ri.CurrentHitEntity = this;
                    return true;
                }
                return false;
            }

            var origRay = ri.Ray;
            var localRay = new Ray();
            localRay.Position = WorldTransformInv.MultiplyW(ri.Ray.Position);//this probably has precision issues?
            localRay.Direction = WorldTransformInv.MultiplyRot(ri.Ray.Direction);
            ri.Ray = localRay;


            if (ri.Flag(SceneRayIntersectionFlags.Light))
            {
                var lhit = false;
                if (Lights != null)
                {
                    var skel = Skeleton ?? Piece?.Skeleton;
                    for (int i = 0; i < Lights.Length; i++)
                    {
                        var light = Lights[i];
                        if (light == null) continue;
                        var bone = skel?.GetBone(light.Params.BoneIndex);
                        if (bone != null)
                        {
                            ri.Ray.Position = bone.AnimTransformInv.MultiplyW(localRay.Position);
                            ri.Ray.Direction = bone.AnimTransformInv.MultiplyRot(localRay.Direction);
                        }
                        if (light.RayIntersect(ri))
                        {
                            ri.CurrentHitEntity = this;
                            ri.CurrentHitPiece = light.Piece;
                            ri.CurrentHitLight = light;
                            ri.CurrentHitBone = bone;
                            lhit = true;
                        }
                        ri.Ray = localRay;
                    }
                }
                ri.Ray = origRay;
                return lhit;
            }

            if (ri.Flag(SceneRayIntersectionFlags.Entity))
            {
                if (Piece == null) return false;

                var hit = Piece.RayIntersect(ri);
                ri.Ray = origRay;
                if (hit)
                {
                    ri.CurrentHitEntity = this;
                    return true;
                }
            }

            return false;
        }



        public void CopyFrom(Entity e)
        {
            Position = e.Position;
            Position64 = e.Position64;
            Orientation = e.Orientation;
            Scale = e.Scale;
            LocalTransform = e.LocalTransform;
            WorldTransform = e.WorldTransform;
            WorldTransformInv = e.WorldTransformInv;
            BoundingBox = e.BoundingBox;
            BoundingSphere = e.BoundingSphere;
            Piece = e.Piece;
            Lights = e.Lights;
            LightsBox = e.LightsBox;
            Skeleton = e.Skeleton;
            Batch = e.Batch;
            BatchLod = e.BatchLod;
            LodLevel = e.LodLevel;
            LodDistMax = e.LodDistMax;
            LodDistMin = e.LodDistMin;
            StreamingDistance = e.StreamingDistance;
            CurrentDistance = e.CurrentDistance;
            DisableMouseSelect = e.DisableMouseSelect;
            NeedsRenderable = e.NeedsRenderable;
        }


        public Vector3 LocalToWorld(Vector3 offset)
        {
            //transforms a vector from the local space to the parent, ignoring scaling.
            return Position + Orientation.Multiply(offset);
        }

        public Quaternion GetOrientationIn(Level level)
        {
            //gets this entity's orientation in a parent level, or the root level (if level==null)
            var o = Orientation;
            var l = Level;
            while ((l != null) && (l.Level != null) && (l != level))
            {
                o = l.Orientation * o;
                l = l.Level;
            }
            return o;
        }


        public virtual string GetAssetName()
        {
            return Name;
        }
        public override BaseObject GetContainer()
        {
            return Level;
        }
        public override FilePack GetProjectFilePack()
        {
            return FilePack ?? Level?.FilePack;
        }

        public override string ToString()
        {
            //var usep64 = ((Level != null) && (Level.Use64bitCoords));
            //var pstr = usep64 ? Position64.ToString() : Position.ToString();
            //var nstr = ((Name != null) ? (Name + ": ") : "");
            //var mstr = ((Piece != null) ? $"({Piece.Name ?? Piece.ToString()}): " : "");
            //return nstr + mstr + pstr;
            return Name ?? Piece?.Name ?? "(No name)";
        }
    }

    public class EntityBatch
    {
        public Entity Entity;
        public byte[] Data;
        public int InstanceCount;
        public int InstanceLayout;
        public Vector4 InstanceBatchMin;//w: instance normal alignment
        public Vector4 InstanceBatchSize;//w: use instance id for rotations (for InstanceLayout 2), otherwise use ParamY
        public Vector4 InstanceScaleParams;//x:min, y:max, w:use instance normals
        public BoundingBox Box;//for convenience
        public EntityBatchGrid Grid;
        public EntityBatchLod[] Lods;
        public EntityBatchBVH BVH;
        public bool UpdateBoxFromBVH;
        public volatile bool UpdateRequired;
        public object SyncRoot = new object();//all the lods for the batch need to be updated together, otherwise flickering during transitions!
        public int StructureSize
        {
            get
            {
                switch (InstanceLayout)
                {
                    default:
                    case 0: return 0;//don't go here
                    case 1: return 64;
                    case 2: return 16;
                    case 3: return 64;
                }
            }
        }


        public EntityBatch(Entity entity)
        {
            Entity = entity;
        }

        public void InitGrid(int sizex, int sizey, float cellSize)
        {
            Box = new BoundingBox(InstanceBatchMin.XYZ(), InstanceBatchMin.XYZ() + InstanceBatchSize.XYZ());
            var positions = new Vector3[InstanceCount];
            if (InstanceLayout == 1)
            {
                var insts = BufferUtil.ReadArray<EntityBatchInstance1>(Data, 0, InstanceCount);
                for (int i = 0; i < InstanceCount; i++)
                {
                    positions[i] = insts[i].GetPosition();
                }
            }
            else if (InstanceLayout == 2)
            {
                var insts = BufferUtil.ReadArray<EntityBatchInstance2>(Data, 0, InstanceCount);
                for (int i = 0; i < InstanceCount; i++)
                {
                    positions[i] = insts[i].GetPosition(Box);
                }
            }
            else if (InstanceLayout == 3)
            {
                var insts = BufferUtil.ReadArray<EntityBatchInstance3>(Data, 0, InstanceCount);
                for (int i = 0; i < InstanceCount; i++)
                {
                    positions[i] = insts[i].GetPosition();
                }
            }
            else
            { }//you shouldn't be here you know

            Grid = new EntityBatchGrid(sizex, sizey, cellSize, Box, positions, Data, StructureSize);


        }

        public void InitLods(params float[] dists)
        {
            var ds = Data?.Length ?? 0;
            if ((dists == null) || (dists.Length == 0))
            {
                Lods = new EntityBatchLod[1];
                Lods[0] = new EntityBatchLod(ds, this, 5000.0f);
            }
            else
            {
                Lods = new EntityBatchLod[dists.Length];
                for (int i = 0; i < dists.Length; i++)
                {
                    Lods[i] = new EntityBatchLod(ds, this, dists[i]);
                }
            }
        }


        public void Update(ref Vector3 spos)
        {
            if (Lods == null) return;
            if (Grid == null) return;

            var sx = Grid.SizeX;
            var sy = Grid.SizeY;
            var cs = Grid.CellSize;
            var minz = Box.Minimum.Z;
            var maxz = Box.Maximum.Z;

            Monitor.Enter(SyncRoot);
            for (int i = 0; i < Lods.Length; i++)
            {
                Lods[i].BeginUpdate();
            }
            for (int y = 0; y < sy; y++)
            {
                for (int x = 0; x < sx; x++)
                {
                    var ci = y * sx + x;
                    var c = Grid.Cells[ci];
                    if (c != null)
                    {
                        //find the lod level for this cell
                        for (int i = 0; i < Lods.Length; i++)
                        {
                            var l = Lods[i];
                            var d = l.LodDist;
                            var cmin = Box.Minimum + (cs * new Vector3(x, y, 0));
                            var cmax = cmin + cs;
                            var smin = spos - new Vector3(d);
                            var smax = spos + new Vector3(d);
                            var anyin = (smin.X <= cmax.X) && (smax.X >= cmin.X) && (smin.Y <= cmax.Y) && (smax.Y >= cmin.Y) && (smin.Z <= maxz) && (smax.Z >= minz);
                            if (anyin)
                            {
                                //add this cell's contents to the lod
                                var celldata = c.InstData;
                                Buffer.BlockCopy(celldata, 0, l.Data, l.InstanceCount * StructureSize, celldata.Length);
                                l.InstanceCount += c.Count;
                                l.AddCellID(ci);
                                break;
                            }
                        }
                    }
                }
            }
            Monitor.Exit(SyncRoot);
            for (int i = 0; i < Lods.Length; i++)
            {
                Lods[i].EndUpdate();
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
            if (Entity?.Piece == null) return;

            BVH = new EntityBatchBVH(this);

            if (UpdateBoxFromBVH && (Entity != null))
            {
                var box = BVH.Box;
                var sph = new BoundingSphere(box.Center, box.Size.Length() * 0.5f);
                Entity.BoundingBox = box;
                Entity.BoundingSphere = sph;
                if (Lods != null)
                {
                    for (int i = 0; i < Lods.Length; i++)
                    {
                        var l = Lods[i];
                        if (l == null) continue;
                        if (l.RenderEntity == null) continue;
                        l.RenderEntity.BoundingBox = box;
                        l.RenderEntity.BoundingSphere = sph;
                    }
                }
                UpdateBoxFromBVH = false;
            }
        }

        public bool RayIntersect(SceneRayIntersection ri)
        {
            if (InstanceLayout != 1) return false;//for now, only do ray intersection for full item batches (most grass uses layout 2)

            if (BVH == null) EnsureBVH();
            if (BVH == null) return false;

            var hit = BVH.RayIntersect(ri);

            return hit;
        }


        public Matrix4x4 GetInstanceTransform(int i)
        {
            Matrix4x4 imat;
            if (InstanceLayout == 1)
            {
                var inst = BufferUtil.ReadStruct<EntityBatchInstance1>(Data, i * StructureSize);
                imat = inst.GetTransform();
            }
            else if (InstanceLayout == 2)
            {
                var inst = BufferUtil.ReadStruct<EntityBatchInstance2>(Data, i * StructureSize);
                var scmin = InstanceScaleParams.X;
                var scmax = InstanceScaleParams.Y;
                var scrng = scmax - scmin;
                var align = InstanceScaleParams.W;//whether or not to use normals to align to terrain
                var bbbox = new BoundingBox(InstanceBatchMin.XYZ(), InstanceBatchMin.XYZ() + InstanceBatchSize.XYZ());
                imat = inst.GetTransform(bbbox, scmin, scrng);
            }
            else
            {
                imat = Matrix4x4.Identity;
            }
            return imat;
        }
        public void SetInstanceTransform(int i, in Matrix4x4 imat)
        {
            if (InstanceLayout == 1)
            {
                var inst = BufferUtil.ReadStruct<EntityBatchInstance1>(Data, i * StructureSize);
                inst.SetTransform(imat);
                BufferUtil.WriteStruct(Data, i * StructureSize, ref inst);
            }
            else if (InstanceLayout == 2)
            {
                var inst = BufferUtil.ReadStruct<EntityBatchInstance2>(Data, i * StructureSize);
                var scmin = InstanceScaleParams.X;
                var scmax = InstanceScaleParams.Y;
                var scrng = scmax - scmin;
                var align = InstanceScaleParams.W;//whether or not to use normals to align to terrain
                var bbbox = new BoundingBox(InstanceBatchMin.XYZ(), InstanceBatchMin.XYZ() + InstanceBatchSize.XYZ());
                inst.SetTransform(bbbox, scmin, scrng, imat);
                BufferUtil.WriteStruct(Data, i * StructureSize, ref inst);
            }
            else
            {
                //TODO?
            }

            if (Lods != null)
            {
                //update grid/lods and flag update of renderable(s)
                if ((Grid?.InstCellIndex != null) && (i < Grid.InstCellIndex.Length))
                {
                    var ci = Grid.InstCellIndex[i];
                    var ii = Grid.InstIndexInCell[i];
                    var cell = Grid.Cells[ci];
                    cell.UpdateInstance(Data, StructureSize, ii);
                    //TODO: check this is still the correct cell, signal rebuild grid if not!
                    //TODO: signal update lod(s)
                }
                else
                { }
            }
            else
            {
                UpdateRequired = true;//just signal to the render system to update this batch
            }
            UpdateBoxFromBVH = true;//update entity bounds from updated BVH box
            BVH = null;//rebuild the BVH as necessary
        }

    }
    public class EntityBatchLod
    {
        public byte[] Data;
        public EntityBatch Batch;
        public float LodDist;
        public int InstanceCount;
        public int InstanceCountPrev;
        public Entity RenderEntity;
        public List<int> CurrentCellIDs = new();
        public List<int> PreviousCellIDs = new();
        public bool CellsChangedFlag;
        public volatile bool UpdateRequired;

        public EntityBatchLod(int datasize, EntityBatch b, float loddist)
        {
            Data = new byte[datasize];
            Batch = b;
            LodDist = loddist;
        }

        public void BeginUpdate()
        {
            var t = PreviousCellIDs;
            PreviousCellIDs = CurrentCellIDs;
            CurrentCellIDs = t;
            CurrentCellIDs.Clear();
            CellsChangedFlag = false;
            InstanceCountPrev = InstanceCount;
            InstanceCount = 0;
        }
        public void AddCellID(int cellID)
        {
            var i = CurrentCellIDs.Count;
            if ((i >= PreviousCellIDs.Count) || (PreviousCellIDs[i] != cellID))
            {
                CellsChangedFlag = true;
            }
            CurrentCellIDs.Add(cellID);
        }
        public void EndUpdate()
        {
            if (CellsChangedFlag || (InstanceCount != InstanceCountPrev))
            {
                UpdateRequired = true;
            }
        }

    }
    public class EntityBatchGrid
    {
        public int InstSize;
        public int SizeX;
        public int SizeY;
        public int LastX;
        public int LastY;
        public BoundingBox BoundingBox;
        public Vector3 CellSize;
        public EntityBatchGridCell[] Cells;
        public int[] InstCellIndex;
        public int[] InstIndexInCell;

        public EntityBatchGrid(int sizex, int sizey, float cellSize, BoundingBox box, Vector3[] positions, byte[] idata, int isize)
        {
            InstSize = isize;
            SizeX = sizex;
            SizeY = sizey;
            LastX = sizex - 1;
            LastY = sizey - 1;
            BoundingBox = box;
            if (positions != null)
            {
                CellSize = (cellSize == 0) ? box.Size / new Vector3(sizex, sizey, 1) : new Vector3(cellSize);
                Cells = new EntityBatchGridCell[sizex * sizey];
                InstCellIndex = new int[positions.Length];
                InstIndexInCell = new int[positions.Length];

                for (int i = 0; i < positions.Length; i++)
                {
                    var ci = GetCellIndex(positions[i]);
                    var cell = Cells[ci];
                    if (cell == null)
                    {
                        cell = new EntityBatchGridCell();
                        Cells[ci] = cell;
                    }
                    InstCellIndex[i] = ci;
                    InstIndexInCell[i] = cell.Count;
                    cell.Add(i);
                }
                for (int i = 0; i < Cells.Length; i++)
                {
                    var cell = Cells[i];
                    if (cell != null)
                    {
                        cell.Build(idata, isize);
                    }
                }
            }
        }

        [MI(MO.AggressiveInlining)]
        public int GetCellIndex(in Vector3 position)
        {
            var p = position - BoundingBox.Minimum;
            var c = Vector3.Max(p / CellSize, Vector3.Zero);
            var cx = Math.Min((int)c.X, LastX);
            var cy = Math.Min((int)c.Y, LastY);
            var ci = (cy * SizeX) + cx;
            if (ci >= Cells.Length) ci = Cells.Length - 1;
            if (ci < 0) ci = 0;
            return ci;
        }

    }
    public class EntityBatchGridCell : List<int>
    {
        public byte[] InstData;

        public void Build(byte[] idata, int isize)
        {
            InstData = new byte[Count * isize];
            for (int i = 0; i < Count; i++)
            {
                Buffer.BlockCopy(idata, this[i]*isize, InstData, i*isize, isize);
            }
        }

        public void UpdateInstance(byte[] idata, int isize, int i)
        {
            Buffer.BlockCopy(idata, this[i] * isize, InstData, i * isize, isize);
        }

    }
    public struct EntityBatchInstance1
    {
        public Matrix3x4 Matrix;
        public float ParamX;
        public float ParamY;
        public float ParamZ;
        public uint ParamW;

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
        public void SetTransform(in Matrix4x4 imat)
        {
            Matrix.Row1 = imat.Row1();
            Matrix.Row2 = imat.Row2();
            Matrix.Row3 = imat.Row3();
            Matrix.Translation = imat.Translation;
        }
    }
    public struct EntityBatchInstance2
    {
        public ushort PositionX;
        public ushort PositionY;
        public ushort PositionZ;
        public byte NormalX;
        public byte NormalY;
        public byte ColourR;
        public byte ColourG;
        public byte ColourB;
        public byte Scale;
        public byte ParamX;
        public byte ParamY;
        public byte ParamZ;
        public byte ParamW;

        public Vector3 GetPosition(in BoundingBox box)
        {
            var pos = new Vector3(PositionX, PositionY, PositionZ) / 65535.0f;
            return box.Minimum + (box.Size * pos);
        }
        public Matrix4x4 GetTransform(in BoundingBox box, float scmin, float scrng)
        {
            //TODO: fix this, and deal with normals alignment etc
            var pos = GetPosition(box);
            var ori = Quaternion.Identity;//TODO: use instance rotation matrix!
            var sca = new Vector3(scmin + (Scale / 255.0f) * scrng);
            var imat = Matrix4x4Ext.Transformation(sca, ori, pos);
            return imat;
        }
        public void SetTransform(in BoundingBox box, float scmin, float scrng, in Matrix4x4 imat)
        {
            //TODO: fix this, and deal with normals alignment etc
            imat.Decompose(out var scale, out var ori, out var pos);
            Scale = (byte)(FloatUtil.Saturate((scale.X - scmin) / scrng) * 255.0f);
            var pv = ((pos - box.Minimum) / box.Size).Saturate() * 65535.0f;
            PositionX = (ushort)pv.X;
            PositionY = (ushort)pv.Y;
            PositionZ = (ushort)pv.Z;
        }
    }
    public struct EntityBatchInstance3 //used by BillboardShader
    {
        public Vector4 Position;
        public Vector4 Extents;//xy=size, zw=offset
        public Vector4 Colour;
        public Vector4 Params;

        public Vector3 GetPosition()
        {
            return Position.XYZ();
        }
    }

    public class EntityBatchBVH
    {
        public EntityBatch Batch;
        public EntityBatchBVHInst[] Insts;
        public EntityBatchBVHNode[] Nodes;
        public int[] NodeInstInds;
        public BoundingBox Box;


        public EntityBatchBVH(EntityBatch batch)
        {
            Batch = batch;

            var piece = batch.Entity?.Piece;
            if (piece == null) return;

            var data = batch.Data;
            if (data == null) return;

            var count = batch.InstanceCount;
            if (count <= 0) return;

            var pcbox = piece.BoundingBox;

            var tmin = new Vector3(float.MaxValue);
            var tmax = new Vector3(float.MinValue);

            Insts = new EntityBatchBVHInst[count];
            for (int i = 0; i < count; i++)
            {
                var imat = batch.GetInstanceTransform(i);

                Insts[i].Box = pcbox.Transform(imat);
                Insts[i].TransformInv = Matrix4x4Ext.Invert(imat);

                tmin = Vector3.Min(tmin, Insts[i].Box.Minimum);
                tmax = Vector3.Max(tmax, Insts[i].Box.Maximum);
            }
            Box = new BoundingBox(tmin, tmax);



            var maxdepth = 8;
            var threshold = 10;
            var nodelist = new List<EntityBatchBVHNode>();
            var nodeinsts = new List<int>();
            var l1 = new List<int>();
            var l2 = new List<int>();
            var finalinsts = new List<int>();
            var root = new EntityBatchBVHNode() { InstIndex = 0, InstCount = count, Depth = maxdepth, Box = Box, ChildIndex1 = -1, ChildIndex2 = -1 };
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
                    var node1 = new EntityBatchBVHNode() { Box = b1, Depth = cdepth, InstIndex = nodeinsts.Count, InstCount = l1.Count, ChildIndex1 = -1, ChildIndex2 = -1 };
                    node.ChildIndex1 = nodelist.Count;
                    nodeinsts.AddRange(l1);
                    nodelist.Add(node1);
                }
                if (l2.Count > 0)
                {
                    var node2 = new EntityBatchBVHNode() { Box = b2, Depth = cdepth, InstIndex = nodeinsts.Count, InstCount = l2.Count, ChildIndex1 = -1, ChildIndex2 = -1 };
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
            var piece = Batch.Entity?.Piece;
            if (piece == null) return false;

            var node = Nodes[nodei];
            if (ri.Ray.Intersects(ref node.Box) == false) return false;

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
                        if (piece.RayIntersect(ri))
                        {
                            ri.CurrentHitInst = insti;
                            hit = true;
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


        public struct EntityBatchBVHNode
        {
            public int InstIndex;//index into NodeInstInds
            public int InstCount;
            public int ChildIndex1;
            public int ChildIndex2;
            public int Depth;
            public BoundingBox Box;
        }
        public struct EntityBatchBVHInst
        {
            public BoundingBox Box;
            public Matrix4x4 TransformInv;
        }

    }



    public class EntityBVH
    {
        public Entity[] Insts;
        public EntityBVHNode[] Nodes;
        public int[] NodeInstInds;


        public EntityBVH(Entity[] insts)
        {
            Insts = insts;
            if (insts == null) return;

            var count = insts.Length;
            if (count <= 0) return;

            var tmin = new Vector3(float.MaxValue);
            var tmax = new Vector3(float.MinValue);

            for (int i = 0; i < count; i++)
            {
                tmin = Vector3.Min(tmin, Insts[i].BoundingBox.Minimum);
                tmax = Vector3.Max(tmax, Insts[i].BoundingBox.Maximum);
            }




            var maxdepth = 8;
            var threshold = 10;
            var nodelist = new List<EntityBVHNode>();
            var nodeinsts = new List<int>();
            var l1 = new List<int>();
            var l2 = new List<int>();
            var finalinsts = new List<int>();
            var root = new EntityBVHNode() { InstIndex = 0, InstCount = count, Depth = maxdepth, Box = new BoundingBox(tmin, tmax), ChildIndex1 = -1, ChildIndex2 = -1 };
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
                    if (inst.BoundingBox.Contains(b1) != ContainmentType.Disjoint)
                    {
                        l1.Add(insti);
                    }
                    if (inst.BoundingBox.Contains(b2) != ContainmentType.Disjoint)
                    {
                        l2.Add(insti);
                    }
                }

                var cdepth = node.Depth - 1;
                if (l1.Count > 0)
                {
                    var node1 = new EntityBVHNode() { Box = b1, Depth = cdepth, InstIndex = nodeinsts.Count, InstCount = l1.Count, ChildIndex1 = -1, ChildIndex2 = -1 };
                    node.ChildIndex1 = nodelist.Count;
                    nodeinsts.AddRange(l1);
                    nodelist.Add(node1);
                }
                if (l2.Count > 0)
                {
                    var node2 = new EntityBVHNode() { Box = b2, Depth = cdepth, InstIndex = nodeinsts.Count, InstCount = l2.Count, ChildIndex1 = -1, ChildIndex2 = -1 };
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


        public HashSet<Entity> GetEntitiesInBox(BoundingBox box)
        {
            var result = new HashSet<Entity>();
            GetEntitiesInBox(ref box, result);
            return result;
        }
        public void GetEntitiesInBox(ref BoundingBox box, HashSet<Entity> result, int nodei = 0)
        {

            var node = Nodes[nodei];
            if (box.Intersects(ref node.Box) == false) return;

            var nii = node.InstIndex;
            var nic = node.InstCount;
            if (nic > 0)
            {
                for (int i = 0; i < nic; i++)
                {
                    var insti = NodeInstInds[nii + i];
                    var inst = Insts[insti];
                    if (box.Intersects(ref inst.BoundingBox))
                    {
                        result.Add(inst);
                    }
                }
            }
            if (node.ChildIndex1 >= 0)
            {
                GetEntitiesInBox(ref box, result, node.ChildIndex1);
            }
            if (node.ChildIndex2 >= 0)
            {
                GetEntitiesInBox(ref box, result, node.ChildIndex2);
            }

        }



        public struct EntityBVHNode
        {
            public int InstIndex;//index into NodeInstInds
            public int InstCount;
            public int ChildIndex1;
            public int ChildIndex2;
            public int Depth;
            public BoundingBox Box;
        }
    }

}
