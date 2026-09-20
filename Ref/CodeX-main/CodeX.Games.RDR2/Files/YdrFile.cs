using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.RDR2.RPF8;
using CodeX.Games.RDR2.RSC8;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Games.RDR2.Files
{
    public class YdrFile : PiecePack
    {
        public Rsc8Drawable Drawable;

        public YdrFile() { }
        public YdrFile(Rpf8FileEntry file) : base(file)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf8FileEntry;
            var r = new Rsc8DataReader(e, data);

            Drawable = r.ReadBlock<Rsc8Drawable>();

            Piece = Drawable;
            Pieces = new Dictionary<JenkHash, Piece>();
            if (Piece != null)
            {
                Piece.FilePack = this;
                Pieces.Add(e.ShortNameHash, Piece);

                /*
                if (Drawable.SamplerDictionary != null)
                {
                    var dictionary = Drawable.SamplerDictionary;

                    for (int i = 0; i < dictionary.Samplers.Count; i++)
                    {
                        var drawable = dictionary.Samplers[i];

                        if (drawable.Drawable.Item != null)
                        {
                            var hashName = dictionary.Hashes[i];
                            Pieces.Add(hashName, drawable.Drawable.Item);
                        }
                    }
                }
                */
            }

            //var analyzer = new BlockAnalyzer(r, FileInfo);
        }
        public override byte[] Save()
        {
            if (Drawable == null) return null;
            if (Drawable.BlockMap.Item == null) Drawable.BlockMap = new Rsc8Ptr<Rsc8BlockMap>(new());
            var w = new Rsc8DataWriter();
            w.WriteBlock(Drawable);
            var data = w.Build(162);
            return data;
        }
        public override void Read(MetaNodeReader reader)
        {
            Drawable = new();
            Drawable.Read(reader);
        }
        public override void Write(MetaNodeWriter writer)
        {
            Drawable?.Write(writer);
        }

    }
}
