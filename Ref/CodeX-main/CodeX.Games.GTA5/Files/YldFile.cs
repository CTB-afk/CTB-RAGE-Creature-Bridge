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
    public class YldFile : FilePack
    {
        public Rsc7ClothDictionary ClothDictionary;
        public Dictionary<JenkHash, Rsc7CharacterCloth> Clothes;

        public YldFile() { }
        public YldFile(Rpf7FileEntry file) : base(file)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf7ResourceFileEntry;
            var r = new Rsc7DataReader(e, data);
            ClothDictionary = r.ReadBlock<Rsc7ClothDictionary>();
            BuildDict();
            //var analyzer = new BlockAnalyzer(r, FileInfo);
        }
        public override byte[] Save()
        {
            if (ClothDictionary == null) return null;
            if (ClothDictionary.BlockMap.Item == null) ClothDictionary.BlockMap = new Rsc7Ptr<Rsc7BlockMap>(new());
            var w = new Rsc7DataWriter();
            w.WriteBlock(ClothDictionary);
            var data = w.Build(8);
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
            Clothes = new Dictionary<JenkHash, Rsc7CharacterCloth>();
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
