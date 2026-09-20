using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.Engine
{
    public abstract class Prefab
    {
        public string Name;
        public string Type;
        public PrefabSlot[] Slots;
        //file list? (for project)





        public abstract Entity CreateInstance(string preset = null);


    }

    public abstract class PrefabManager
    {
        public Game Game;

        public abstract bool Init();
        public abstract string[] GetTypeList();
        public abstract string[] GetPrefabList(string type);
        public abstract Prefab GetPrefab(string type, string id);

    }

    public interface PrefabInstance //prefab entity should use this
    {
        Prefab GetPrefab();
        void GetSlotOptions(PrefabSlot slot, out object[] options, out object defaultOption);
        void SetSlotOption(PrefabSlot slot, object option);
    }


    public class PrefabSlot
    {
        public string Name;
        public PrefabSlotType Type;
        public PrefabSlot DependentOnSlot;
        public string Group;
        public bool ShowFieldName = true;

        public PrefabSlot(string name, PrefabSlotType type, string group = null, bool showFieldName = true)
        {
            Name = name;
            Type = type;
            Group = group;
            ShowFieldName = showFieldName;
        }

        public override string ToString()
        {
            return $"{Name} ({Group})";
        }
    }

    public enum PrefabSlotType
    {
        Category = 0,
        String = 1,
        Model = 2,
        Colour = 3,
        Texture = 4,
        Integer = 5,
        Float = 6,
    }

}
