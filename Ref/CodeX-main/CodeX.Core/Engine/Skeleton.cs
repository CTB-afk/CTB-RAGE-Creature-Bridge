using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace CodeX.Core.Engine
{

    public class Skeleton : BaseObject, MetaNode
    {
        public Bone[] Bones { get; set; }
        public bool AnimateRenderables;//set true to update renderables each frame
        public Matrix3x4[] BoneTransforms; //for rendering
        public Matrix3x4[] SkinTransforms; //for rendering
        public Dictionary<string, Bone> BonesDictionary { get; set; } //for convenience finding bones

        public void BuildBonesDictionary()
        {
            if (Bones == null)
            {
                BonesDictionary = null;
                return;
            }
            var bd = new Dictionary<string, Bone>(Bones.Length);
            foreach (var bone in Bones)
            {
                bd[bone.Name] = bone;
            }
            BonesDictionary = bd;
        }




        public void ResetBoneTransforms()
        {
            if (Bones == null) return;
            for (int i = 0; i < Bones.Length; i++)
            {
                Bones[i].ResetAnimTransform();
            }
            UpdateBoneTransforms();
        }
        public void UpdateBoneTransforms(bool updateAnimTransforms = true)
        {
            if (Bones == null) return;
            if ((BoneTransforms == null) || (BoneTransforms.Length != Bones.Length))
            {
                BoneTransforms = new Matrix3x4[Bones.Length];
                SkinTransforms = new Matrix3x4[Bones.Length];
            }
            if (updateAnimTransforms)
            {
                for (int i = 0; i < Bones.Length; i++)
                {
                    var bone = Bones[i];
                    bone.UpdateAnimTransform();
                    bone.UpdateSkinTransform();
                }
            }
            for (int i = 0; i < Bones.Length; i++)
            {
                var bone = Bones[i];
                var b = bone.AnimTransform;
                var s = bone.SkinTransform;
                BoneTransforms[i] = new Matrix3x4(b.Column1(), b.Column2(), b.Column3());
                SkinTransforms[i] = new Matrix3x4(s.Column1(), s.Column2(), s.Column3());
            }
        }




        public Bone GetBone(int index)
        {
            if (Bones == null) return null;
            if (index < 0) return null;
            if (index >= Bones.Length) return null;
            return Bones[index];
        }






        public virtual void Read(MetaNodeReader reader)
        {
            Bones = reader.ReadNodeArray<Bone>("Bones");
            ResetBoneTransforms();
        }
        public virtual void Write(MetaNodeWriter writer)
        {
            writer.WriteNodeArray("Bones", Bones);
        }


        public static Skeleton Create(Matrix3x4[] xforms)
        {
            var s = new Skeleton();
            var bc = (xforms?.Length ?? 0) + 1;
            var bones = new Bone[bc];
            var root = new Bone() { Name = "root" };
            bones[0] = root;
            for (int i = 1; i < bc; i++)
            {
                ref var xform = ref xforms[i - 1];
                var bone = new Bone();
                bone.Name = "part" + i.ToString();
                bone.Parent = root;
                bone.Position = xform.Translation;
                bone.Rotation = xform.Orientation;
                bones[i] = bone;
            }
            s.Bones = bones;
            s.BuildBonesDictionary();
            s.ResetBoneTransforms();
            return s;
        }

    }

    public class SkeletonRig
    {
        //a subset of bones (and/or other rigging info), used to rig meshes for drawing
        public Skeleton Skeleton;//source skeleton for posing
        public bool IsSkin;//whether to use SkinTransforms or BoneTransforms
        public int[] BoneIndexes;//optional remapping of bone indexes
        public HashSet<int> DisableBoneIndexes;//optional (skeleton) bone indexes to set scale to 0 when remapping
        public Vector4[] ClothVertices;//optional cloth vertices
        public bool UpdateThisFrame;//signal to the renderer to update buffers

        public SkeletonRig(Skeleton skeleton, bool isSkin = false, int[] boneIndexes = null, Vector4[] clothVertices = null)
        {
            Skeleton = skeleton;
            IsSkin = isSkin;
            BoneIndexes = boneIndexes;
            UpdateThisFrame = true;
            ClothVertices = clothVertices;
        }
    }

    public class Bone : BaseObject, MetaNode
    {
        public int BoneIndex => Index;//for display purposes
        public Bone Parent { get; set; }
        public Vector3 Scale { get; set; } = Vector3.One;
        public Vector3 Position { get; set; } = Vector3.Zero;
        public Quaternion Rotation { get; set; } = Quaternion.Identity;
        public Matrix4x4 LocalTransform { get; set; } = Matrix4x4.Identity;
        public BoneLimit PhysicsLimit { get; set; }
        public Vector4 DisplaySize;//used when drawing skeletons - will be auto-calculated if zero (XYZ=axis*length, W=width) 


        //used for animating skeletons.
        public Quaternion AnimRotation = Quaternion.Identity;//relative to parent
        public Vector3 AnimTranslation = Vector3.Zero;//relative to parent
        public Vector3 AnimScale = Vector3.One;
        public Matrix4x4 AnimTransform = Matrix4x4.Identity;//absolute entity-relative transform, animated
        public Matrix4x4 AnimTransformInv = Matrix4x4.Identity;//inverse of above
        public Matrix4x4 BindTransformInv = Matrix4x4.Identity;//inverse of bind pose transform
        public Matrix4x4 SkinTransform = Matrix4x4.Identity;//transform to use for skin meshes
        public Matrix4x4 AbsTransform = Matrix4x4.Identity;//original absolute transform from loaded file, calculated from bones hierarchy
        public Quaternion PhysicsRotation = Quaternion.Identity;//world transform immediately updated by physics system, and propagated to AnimTransform
        public Vector3 PhysicsTranslation = Vector3.Zero;






        public void ResetAnimTransform()
        {
            AnimRotation = Rotation;
            AnimTranslation = Position;
            AnimScale = Scale;
            UpdateAnimTransform();
            UpdateSkinTransform();
        }
        public void UpdateAnimTransform()
        {
            AnimTransform = Matrix4x4Ext.Transformation(AnimScale, AnimRotation, AnimTranslation);
            if (Parent != null)
            {
                AnimTransform = AnimTransform * Parent.AnimTransform;
            }

            ////AnimTransform = Matrix.AffineTransformation(1.0f, AnimRotation, AnimTranslation);//(local transform)

            //var pos = AnimTranslation;
            //var ori = AnimRotation;
            //var sca = AnimScale;
            //var pbone = Parent;
            //while (pbone != null)
            //{
            //    pos = pbone.AnimRotation.Multiply(pos /** pbone.AnimScale*/) + pbone.AnimTranslation;
            //    ori = pbone.AnimRotation * ori;
            //    pbone = pbone.Parent;
            //}
            //AnimTransform = Matrix.AffineTransformation(1.0f, ori, pos);//(global transform)
            //AnimTransform.ScaleVector *= sca;

            Matrix4x4.Invert(AnimTransform, out AnimTransformInv);
        }
        public void UpdateSkinTransform()
        {
            SkinTransform = BindTransformInv * AnimTransform;
            //SkinTransform = Matrix.Identity;//(for testing)
        }




        public virtual void Read(MetaNodeReader reader)
        {
            Index = reader.ReadInt32("Index");
            Scale = reader.ReadVector3("Scale");
            Position = reader.ReadVector3("Position");
            Rotation = reader.ReadVector4("Rotation").ToQuaternion();
            ResetAnimTransform();
            //TODO: handle Parent
            //TODO: handle PhysicsLimit
        }
        public virtual void Write(MetaNodeWriter writer)
        {
            writer.WriteInt32("Index", Index);
            writer.WriteVector3("Scale", Scale);
            writer.WriteVector3("Position", Position);
            writer.WriteVector4("Rotation", Rotation.ToVector4());
            //TODO: handle Parent
            //TODO: handle PhysicsLimit
        }
    }

    public class BoneLimit : BaseObject
    {
        public Matrix4x4 Min { get; set; }
        public Matrix4x4 Max { get; set; }


    }

}
