using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.RDR2.RPF8;
using CodeX.Games.RDR2.RSC8;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Games.RDR2.Files
{
    public class YddFile : PiecePack
    {
        public Rsc8DrawableDictionary DrawableDictionary;

        public YddFile() { }
        public YddFile(Rpf8FileEntry file) : base(file)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf8FileEntry;
            var r = new Rsc8DataReader(e, data);

            DrawableDictionary = r.ReadBlock<Rsc8DrawableDictionary>();

            Pieces = new Dictionary<JenkHash, Piece>();
            if ((DrawableDictionary?.Drawables.Items != null) && (DrawableDictionary?.Hashes.Items != null))
            {
                var drawables = DrawableDictionary.Drawables.Items;
                var hashes = DrawableDictionary.Hashes.Items;
                for (int i = 0; i < drawables.Length; i++)
                {
                    var drawable = drawables[i];
                    if (drawable != null)
                    {
                        drawable.FilePack = this;
                    }
                    var hash = (i < hashes.Length) ? hashes[i] : 0;
                    Pieces[hash] = drawable;
                }
            }

            //var analyzer = new BlockAnalyzer(r, FileInfo);
        }
        public override byte[] Save()
        {
            if (DrawableDictionary == null) return null;
            if (DrawableDictionary.BlockMap.Item == null) DrawableDictionary.BlockMap = new Rsc8Ptr<Rsc8BlockMap>(new());
            var w = new Rsc8DataWriter();
            w.WriteBlock(DrawableDictionary);
            var data = w.Build(162);
            return data;
        }
        public override void Read(MetaNodeReader reader)
        {
            DrawableDictionary = new();
            DrawableDictionary.Read(reader);
        }
        public override void Write(MetaNodeWriter writer)
        {
            DrawableDictionary?.Write(writer);
        }

    }
}
