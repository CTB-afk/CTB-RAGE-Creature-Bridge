using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Numerics;
using System.Text;

namespace CodeX.Core.Engine
{
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class BaseObject
    {
        public virtual string Name { get; set; }
        public bool Enabled { get; set; } = true;
        public FilePack FilePack { get; set; }
        public int Index;//index of this object in the container - this is a field so as to not be editable in property grids


        public virtual BaseAction[] GetActions() { return null; }//actions to be invoked from UI
        public virtual BaseField[] GetFields() { return null; }//fields for UI editing

        public virtual BaseObject GetContainer() { return null; }//parent object that this object is created in
        public virtual BaseObject[] GetChildObjects() { return null; }//children of this object for hierarchy display etc
        public virtual BaseCreateType[] GetCreateTypes() { return null; }//options for types of child objects to create
        public virtual BaseObject CreateObject(BaseCreateArgs args) { return null; }//create an object in this container
        public virtual int AddObjectInstance(BaseCreateArgs args, int id = -1) { return -1; }//create an instanced object in this container, optionally insert at given index
        public virtual void AddObject(BaseObject obj, int id = -1) { }//add a previously created/deleted object to this container, optionally insert at given index
        public virtual void DeleteObject(BaseObject obj) { }//delete an object from this container
        public virtual void DeleteObjectInstance(int id) { }//delete an instanced object from this container


        public virtual FilePack GetProjectFilePack() { return FilePack; }//override this to specify the FilePack for the project system
        public virtual FilePack[] GetExtraFilePacks() { return null; }//override this to add extra FilePacks to the project with this one, and pin them in streaming system etc.
        public virtual void ApplyTransforms() { }//override this to propagate transform changes to any underlying FilePack data
        public virtual void PreSaveUpdate() { }//override this to perform actions prior to the project FilePack being saved


        public override string ToString()
        {
            return Name ?? base.ToString();
        }
    }




    public class BaseAction
    {
        public string Name;
        public string Title;
        public string Category;
        //TODO: action parameters

        public virtual void Invoke(BaseObject obj) { }
    }

    public class BaseField
    {
        public string Name;
        public string Title;
        public string Category;
        public BaseFieldType Type;
        public BaseField ParentField;
        public bool HideFieldName;
        public bool UnsignedNumber;

        public BaseField() { }
        public BaseField(BaseFieldType type, string name, string title = null, string category = null)
        {
            Type = type;
            Name = name;
            Title = title ?? name;
            Category = category;
        }
        public virtual void GetOptions(BaseObject obj, out object[] options)
        {
            options = null;
        }
        public virtual void GetValue(BaseObject obj, out object value)
        {
            dynamic o = obj;
            value = o[Name];
        }
        public virtual void SetValue(BaseObject obj, object value)
        {
            dynamic o = obj;
            o[Name] = value;
        }
        public virtual void SetChildEnabled(BaseObject obj, BaseObject child, bool enabled)
        {
            if (child == null) return;
            child.Enabled = enabled;
        }
    }

    public enum BaseFieldType
    {
        None,
        String,
        Object,
        ObjectArray,
        //Colour,
        //Integer,
        //Float,
        //Float2,
        //Float3,
        //Float4,
        //Quaternion,
        //Boolean,
        //BooleanList,//Flags?
        //Texture,
        //Asset,
    }

    public struct BaseCreateType
    {
        public string Name;//title for option display eg Entity
        public string Mode;//editor selection mode filter, eg Entity
        public bool IsInstanced;//flag to create instances
        public bool NeedsAsset;//flag to require asset selection before create
        public bool NeedsTransform;//flag to require transform selection before create ???????

        public BaseCreateType(string name, string mode, bool isInstanced, bool needsAsset, bool needsTransform)
        {
            Name = name;
            Mode = mode;
            IsInstanced = isInstanced;
            NeedsAsset = needsAsset;
            NeedsTransform = needsTransform;
        }

        public static BaseCreateType Entity = new BaseCreateType("Entity", "Entity", false, true, true);//default type for creating entities
    }

    public struct BaseCreateArgs
    {
        public BaseCreateType Type;//type of object to create
        public string Asset;//asset to use on create, if required
        public Vector3 Scale;//optional transform
        public Vector3 Position;//optional transform
        public Quaternion Rotation;//optional transform

        public BaseCreateArgs(Vector3 pos, Quaternion ori, Vector3 sca, bool inst)
        {
            Position = pos;
            Rotation = ori;
            Scale = sca;
            Type.IsInstanced = inst;
        }
    }
}
