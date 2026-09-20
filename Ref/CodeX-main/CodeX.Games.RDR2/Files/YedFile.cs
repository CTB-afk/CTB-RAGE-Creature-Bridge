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
    public class YedFile : FilePack
    {
        public Rsc8ExpressionDictionary ExpressionDictionary;

        public YedFile() { }
        public YedFile(Rpf8FileEntry file) : base(file)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf8ResourceFileEntry;
            var r = new Rsc8DataReader(e, data);
            ExpressionDictionary = r.ReadBlock<Rsc8ExpressionDictionary>();
            //var analyzer = new BlockAnalyzer(r, e);
        }

        public override byte[] Save()
        {
            if (ExpressionDictionary == null) return null;
            if (ExpressionDictionary.BlockMap.Item == null) ExpressionDictionary.BlockMap = new Rsc8Ptr<Rsc8BlockMap>(new());
            var w = new Rsc8DataWriter();
            w.WriteBlock(ExpressionDictionary);
            var data = w.Build(25);
            return data;
        }
        public override void Read(MetaNodeReader reader)
        {
            ExpressionDictionary = new();
            ExpressionDictionary.Read(reader);
        }
        public override void Write(MetaNodeWriter writer)
        {
            ExpressionDictionary?.Write(writer);
        }

    }
}
