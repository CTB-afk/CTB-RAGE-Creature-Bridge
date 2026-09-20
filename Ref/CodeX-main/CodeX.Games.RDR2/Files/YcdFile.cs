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
    public class YcdFile : FilePack
    {
        public Rsc8ClipDictionary Clips;

        public YcdFile() { }
        public YcdFile(Rpf8FileEntry info) : base(info)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf8FileEntry;
            var r = new Rsc8DataReader(e, data);
            Clips = r.ReadBlock<Rsc8ClipDictionary>();
            //var analyzer = new BlockAnalyzer(r, FileInfo);
            //if (analyzer.UnknownBlocksCount > 1)
            //{ }
        }
        public override byte[] Save()
        {
            if (Clips == null) return null;
            if (Clips.BlockMap.Item == null) Clips.BlockMap = new Rsc8Ptr<Rsc8BlockMap>(new());
            var w = new Rsc8DataWriter();
            w.WriteBlock(Clips);
            var data = w.Build(58);
            return data;
        }
        public override void Read(MetaNodeReader reader)
        {
            Clips = new();
            Clips.Read(reader);
        }
        public override void Write(MetaNodeWriter writer)
        {
            Clips?.Write(writer);
        }
    }
}
