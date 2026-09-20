using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Core.Engine
{

    public enum EditablePartShape
    {
        None,
        Box,
        Sphere,
        Capsule,
        Cylinder,
        ConeLight,
        Cone,
        TriMesh,
        PolyMesh,//TODO: need PolyMesh subclass of Mesh for this
        PathMesh,//TODO: need PathMesh subclass of Mesh for this
    }
    [TC(typeof(EXP))] public class EditablePart : BaseObject, MetaNode
    {
        public object PartOwner;
        public EditablePart[] PartChildren;
        public EditablePartShape PartShape;
        public Vector3 PartSize;
        public Mesh PartMesh;
        public Matrix3x4 PartTransform = Matrix3x4.Identity;
        public ModelBatchInstance[] PartInstances;
        public int BoneIndex = -1;
        public ColourF PartColour = ColourF.White;
        public BoundingBox BoundingBox;


        public Vector3 Scale
        {
            get
            {
                return PartTransform.Scale;
            }
            set
            {
                var m = PartTransform;
                m.Scale = value;
                PartTransform = m;
            }
        }
        public Vector3 Position
        {
            get
            {
                return PartTransform.Translation;
            }
            set
            {
                var m = PartTransform;
                m.Translation = value;
                PartTransform = m;
            }
        }
        public Quaternion Orientation
        {
            get
            {
                return PartTransform.Orientation;
            }
            set
            {
                var m = PartTransform;
                m.Orientation = value;
                PartTransform = m;
            }
        }


        public void UpdateBounds()
        {
            var b = new BoundingBox();
            var bset = false;
            if (PartInstances != null)
            {
                b = new BoundingBox(new Vector3(float.MaxValue), new Vector3(float.MinValue));
                var dbox = new BoundingBox();
                for (int i = 0; i < PartInstances.Length; i++)
                {
                    var inst = PartInstances[i];
                    var ibox = inst.GetBounds(dbox);
                    b.Minimum = Vector3.Min(b.Minimum, ibox.Minimum);
                    b.Maximum = Vector3.Max(b.Maximum, ibox.Maximum);
                }
                if (PartInstances.Length == 0)
                {
                    b = new BoundingBox();
                }
            }
            else
            {
                var s = PartSize;
                switch (PartShape)
                {
                    case EditablePartShape.Box:
                        b = new BoundingBox(s * -0.5f, s * 0.5f);
                        bset = true;
                        break;
                    case EditablePartShape.Sphere:
                        b = new BoundingBox(new Vector3(-s.X), new Vector3(s.X));
                        bset = true;
                        break;
                    case EditablePartShape.Capsule:
                        s = new Vector3(s.X, s.X + s.Y * 0.5f, s.X);
                        b = new BoundingBox(-s, s);
                        bset = true;
                        break;
                    case EditablePartShape.Cylinder:
                        s = new Vector3(s.X, s.Y * 0.5f, s.X);
                        b = new BoundingBox(-s, s);
                        bset = true;
                        break;
                    case EditablePartShape.ConeLight:
                        s = new Vector3(s.X, s.X, (s.Y + s.X) * 0.5f);
                        b = new BoundingBox(-s, s);
                        bset = true;
                        break;
                    case EditablePartShape.Cone:
                        s = new Vector3(s.X, s.X, s.Y * 0.5f);
                        b = new BoundingBox(-s, s);
                        bset = true;
                        break;

                    case EditablePartShape.TriMesh:
                    case EditablePartShape.PolyMesh:
                    case EditablePartShape.PathMesh:
                        if (PartMesh != null)
                        {
                            b = PartMesh.BoundingBox;
                            bset = true;
                        }
                        break;
                    case EditablePartShape.None:
                        break;
                }
                if ((PartChildren != null) && (PartChildren.Length > 0))
                {
                    if (bset == false)
                    {
                        b.Minimum = new Vector3(float.MaxValue);
                        b.Maximum = new Vector3(float.MinValue);
                    }
                    foreach (var child in PartChildren)
                    {
                        if (child == null) continue;
                        b.Minimum = Vector3.Min(b.Minimum, child.BoundingBox.Minimum);
                        b.Maximum = Vector3.Max(b.Maximum, child.BoundingBox.Maximum);
                    }
                    if (b.Minimum.X == float.MaxValue)
                    {
                        b = new BoundingBox();
                    }
                }
            }
            BoundingBox = b.Transform(PartTransform.To4x4());
        }


        public virtual void Read(MetaNodeReader reader)
        {
            Name = reader.ReadString("Name");
            BoneIndex = reader.ReadInt32("BoneIndex", -1);
            BoundingBox = reader.ReadStruct("BoundingBox", new BoundingBox());
            PartColour = reader.ReadColourF("PartColour", ColourF.White);
            PartShape = reader.ReadEnum("PartShape", EditablePartShape.None);
            PartSize = reader.ReadVector3("PartSize");
            PartTransform = reader.ReadMatrix3x4("PartTransform", Matrix3x4.Identity);
            PartInstances = reader.ReadStructArray<ModelBatchInstance>("PartInstances");
            PartMesh = reader.ReadNode<Mesh>("PartMesh");
            PartChildren = reader.ReadNodeArray<EditablePart>("PartChildren");
        }
        public virtual void Write(MetaNodeWriter writer)
        {
            if (string.IsNullOrEmpty(Name) == false) writer.WriteString("Name", Name);
            if (BoneIndex != -1) writer.WriteInt32("BoneIndex", BoneIndex);
            if (BoundingBox != default) writer.WriteStruct("BoundingBox", BoundingBox);
            if (PartColour != ColourF.White) writer.WriteColourF("PartColour", PartColour);
            if (PartShape != EditablePartShape.None) writer.WriteEnum("PartShape", PartShape);
            if (PartSize != Vector3.Zero) writer.WriteVector3("PartSize", PartSize);
            if (PartTransform.IsIdentity() == false) writer.WriteMatrix3x4("PartTransform", PartTransform);
            if (PartInstances != null) writer.WriteStructArray("PartInstances", PartInstances);
            if (PartMesh != null) writer.WriteNode("PartMesh", PartMesh);
            if (PartChildren != null) writer.WriteNodeArray("PartChildren", PartChildren);
        }

    }

}
