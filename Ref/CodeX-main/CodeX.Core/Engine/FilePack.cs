using CodeX.Core.Utilities;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Core.Engine
{
    [TC(typeof(EXP))]
    public abstract class FilePack : MetaNode
    {
        public GameArchiveFileInfo FileInfo { get; set; }
        public BaseObject EditorObject { get; set; }//optional object to provide an entry point for the editor to edit this pack

        public FilePack() { }
        public FilePack(GameArchiveFileInfo info)
        {
            FileInfo = info;
        }

        public abstract void Load(byte[] data); //subclasses should use this to load data
        public abstract byte[] Save(); //subclasses should use this to save data

        public abstract void Read(MetaNodeReader reader);//subclasses can use these to convert formats
        public abstract void Write(MetaNodeWriter writer);

        public override string ToString()
        {
            return FileInfo?.Path ?? "(unnamed)";
        }
    }
}
