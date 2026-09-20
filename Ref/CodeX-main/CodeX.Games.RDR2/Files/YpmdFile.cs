using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.RDR2.RPF8;
using CodeX.Games.RDR2.RSC8;

namespace CodeX.Games.RDR2.Files
{
    public class YpmdFile : FilePack
    {
        public Rsc8PoseMatcherDictionary PoseMatchers;

        public YpmdFile() { }
        public YpmdFile(Rpf8FileEntry info) : base(info)
        {
        }
        public YpmdFile(Rsc8PoseMatcherDictionary matchers) : base(null)
        {
            PoseMatchers = matchers;
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf8FileEntry;
            var r = new Rsc8DataReader(e, data);
            PoseMatchers = r.ReadBlock<Rsc8PoseMatcherDictionary>();
        }

        public override byte[] Save()
        {
            if (PoseMatchers == null) return null;
            if (PoseMatchers.BlockMap.Item == null) PoseMatchers.BlockMap = new Rsc8Ptr<Rsc8BlockMap>(new());
            var w = new Rsc8DataWriter();
            w.WriteBlock(PoseMatchers);
            var data = w.Build(11);
            return data;
        }
        public override void Read(MetaNodeReader reader)
        {
            PoseMatchers = new();
            PoseMatchers.Read(reader);
        }
        public override void Write(MetaNodeWriter writer)
        {
            PoseMatchers?.Write(writer);
        }
    }
}
