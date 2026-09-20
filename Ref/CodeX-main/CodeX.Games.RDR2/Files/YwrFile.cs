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
    public class YwrFile : FilePack
    {
        public Rsc8WaypointRecordList Records;

        public YwrFile() { }
        public YwrFile(Rpf8FileEntry info) : base(info)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf8FileEntry;
            var r = new Rsc8DataReader(e, data);
            Records = r.ReadBlock<Rsc8WaypointRecordList>();
            //var analyzer = new BlockAnalyzer(r, FileInfo);
        }
        public override byte[] Save()
        {
            if (Records == null) return null;
            if (Records.BlockMap.Item == null) Records.BlockMap = new Rsc8Ptr<Rsc8BlockMap>(new());
            var w = new Rsc8DataWriter();
            w.WriteBlock(Records);
            var data = w.Build(1);
            return data;
        }
        public override void Read(MetaNodeReader reader)
        {
            Records = new();
            Records.Read(reader);
        }
        public override void Write(MetaNodeWriter writer)
        {
            Records?.Write(writer);
        }
    }
}
