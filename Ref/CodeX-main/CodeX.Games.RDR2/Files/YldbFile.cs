using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.RDR2.RPF8;
using CodeX.Games.RDR2.RSC8;

namespace CodeX.Games.RDR2.Files
{
    internal class YldbFile : FilePack
    {
        public Rsc8LanguageDatabase Database;

        public YldbFile() { }
        public YldbFile(Rpf8FileEntry info) : base(info)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf8FileEntry;
            var r = new Rsc8DataReader(e, data);
            Database = r.ReadBlock<Rsc8LanguageDatabase>();
            //var analyzer = new BlockAnalyzer(r, FileInfo);
        }

        public override byte[] Save()
        {
            if (Database == null) return null;
            if (Database.BlockMap.Item == null) Database.BlockMap = new Rsc8Ptr<Rsc8BlockMap>(new());
            var w = new Rsc8DataWriter();
            w.WriteBlock(Database);
            var data = w.Build(5);
            return data;
        }
        public override void Read(MetaNodeReader reader)
        {
            Database = new();
            Database.Read(reader);
        }
        public override void Write(MetaNodeWriter writer)
        {
            Database?.Write(writer);
        }
    }
}