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
    public class YldFile : FilePack
    {
        public Rsc8ClothDictionary ClothDictionary;
        public Dictionary<JenkHash, Rsc8CharacterCloth> Clothes;

        public YldFile() { }
        public YldFile(Rpf8FileEntry file) : base(file)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf8ResourceFileEntry;
            var r = new Rsc8DataReader(e, data);
            ClothDictionary = r.ReadBlock<Rsc8ClothDictionary>();
            BuildDict();
            //var analyzer = new BlockAnalyzer(r, FileInfo);
            //if (analyzer.UnknownBlocksCount > 1)
            //{ }
        }
        public override byte[] Save()
        {
            if (ClothDictionary == null) return null;
            if (ClothDictionary.BlockMap.Item == null) ClothDictionary.BlockMap = new Rsc8Ptr<Rsc8BlockMap>(new());
            var w = new Rsc8DataWriter();
            w.WriteBlock(ClothDictionary);
            var data = w.Build(11);
            return data;
        }
        public override void Read(MetaNodeReader reader)
        {
            ClothDictionary = new();
            ClothDictionary.Read(reader);
        }
        public override void Write(MetaNodeWriter writer)
        {
            ClothDictionary?.Write(writer);
        }


        public void BuildDict()
        {
            Clothes = new Dictionary<JenkHash, Rsc8CharacterCloth>();
            if ((ClothDictionary?.Clothes.Items != null) && (ClothDictionary?.Hashes.Items != null))
            {
                var clothes = ClothDictionary.Clothes.Items;
                var hashes = ClothDictionary.Hashes.Items;
                for (int i = 0; i < clothes.Length; i++)
                {
                    var cloth = clothes[i];
                    var hash = (i < hashes.Length) ? hashes[i] : 0;
                    Clothes[hash] = cloth;
                }
            }

        }

    }
}
