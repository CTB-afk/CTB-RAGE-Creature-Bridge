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
    public class YedFile : FilePack
    {
        public Rsc7ExpressionDictionary ExpressionDictionary;
        public Dictionary<JenkHash, Rsc7Expression> Expressions;

        public YedFile() { }
        public YedFile(Rpf7FileEntry file) : base(file)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf7ResourceFileEntry;
            var r = new Rsc7DataReader(e, data);
            ExpressionDictionary = r.ReadBlock<Rsc7ExpressionDictionary>();
            BuildDict();
        }
        public override byte[] Save()
        {
            if (ExpressionDictionary == null) return null;
            if (ExpressionDictionary.BlockMap.Item == null) ExpressionDictionary.BlockMap = new Rsc7Ptr<Rsc7BlockMap>(new());
            var w = new Rsc7DataWriter();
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


        public void BuildDict()
        {
            Expressions = new Dictionary<JenkHash, Rsc7Expression>();
            if ((ExpressionDictionary?.Expressions.Items != null) && (ExpressionDictionary?.Hashes.Items != null))
            {
                var expressions = ExpressionDictionary.Expressions.Items;
                var hashes = ExpressionDictionary.Hashes.Items;
                for (int i = 0; i < expressions.Length; i++)
                {
                    var expression = expressions[i];
                    var hash = (i < hashes.Length) ? hashes[i] : 0;
                    Expressions[hash] = expression;
                }
            }

        }
    }
}
