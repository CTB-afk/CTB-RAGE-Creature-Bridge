using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.GTA5.RPF7;
using CodeX.Games.GTA5.RSC7;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Games.GTA5.Files
{
    public class YcdFile : FilePack
    {
        public Rsc7ClipDictionary Clips;

        public YcdFile() { }
        public YcdFile(Rpf7FileEntry info) : base(info)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf7ResourceFileEntry;
            var r = new Rsc7DataReader(e, data);
            Clips = r.ReadBlock<Rsc7ClipDictionary>();
            //var analyzer = new BlockAnalyzer(r, FileInfo);
        }
        public override byte[] Save()
        {
            if (Clips == null) return null;
            if (Clips.BlockMap.Item == null) Clips.BlockMap = new Rsc7Ptr<Rsc7BlockMap>(new());
            var w = new Rsc7DataWriter();
            w.WriteBlock(Clips);
            var data = w.Build(46);
            return data;
        }
        public override void Read(MetaNodeReader reader)
        {
            Clips = new Rsc7ClipDictionary();
            Clips.Read(reader);
        }
        public override void Write(MetaNodeWriter writer)
        {
            Clips?.Write(writer);
        }
    }
}
