using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.RDR2.RPF8;
using CodeX.Games.RDR2.RSC8;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Games.RDR2.Files
{
    public class YadFile : FilePack
    {
        public Rsc8AnimDictionary Anims;

        public YadFile() { }
        public YadFile(Rpf8FileEntry info) : base(info)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf8FileEntry;
            var r = new Rsc8DataReader(e, data);
            Anims = r.ReadBlock<Rsc8AnimDictionary>();
            //var analyzer = new BlockAnalyzer(r, FileInfo);
            //if (analyzer.UnknownBlocksCount > 1)
            //{ }
        }
        public override byte[] Save()
        {
            if (Anims == null) return null;
            if (Anims.BlockMap.Item == null) Anims.BlockMap = new Rsc8Ptr<Rsc8BlockMap>(new());
            var w = new Rsc8DataWriter();
            w.WriteBlock(Anims);
            var data = w.Build(35);
            return data;
        }
        public override void Read(MetaNodeReader reader)
        {
            Anims = new();
            Anims.Read(reader);
        }
        public override void Write(MetaNodeWriter writer)
        {
            Anims?.Write(writer);
        }
    }
}
