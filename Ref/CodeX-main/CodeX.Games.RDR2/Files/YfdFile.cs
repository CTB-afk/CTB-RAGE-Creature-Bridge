using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.RDR2.RPF8;
using CodeX.Games.RDR2.RSC8;

namespace CodeX.Games.RDR2.Files
{
    public class YfdFile : FilePack
    {
        public Rsc8FrameFilterDictionary FrameFilters;

        public YfdFile() { }
        public YfdFile(Rpf8FileEntry info) : base(info)
        {
        }
        public YfdFile(Rsc8FrameFilterDictionary filters) : base(null)
        {
            FrameFilters = filters;
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf8FileEntry;
            var r = new Rsc8DataReader(e, data);
            FrameFilters = r.ReadBlock<Rsc8FrameFilterDictionary>();
        }

        public override byte[] Save()
        {
            if (FrameFilters == null) return null;
            if (FrameFilters.BlockMap.Item == null) FrameFilters.BlockMap = new Rsc8Ptr<Rsc8BlockMap>(new());
            var w = new Rsc8DataWriter();
            w.WriteBlock(FrameFilters);
            var data = w.Build(5);
            return data;
        }
        public override void Read(MetaNodeReader reader)
        {
            FrameFilters = new();
            FrameFilters.Read(reader);
        }
        public override void Write(MetaNodeWriter writer)
        {
            FrameFilters?.Write(writer);
        }
    }
}
