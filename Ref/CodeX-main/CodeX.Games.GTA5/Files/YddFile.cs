using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.GTA5.RPF7;
using CodeX.Games.GTA5.RSC7;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Games.GTA5.Files
{
    public class YddFile : PiecePack
    {
        public Rsc7DrawableDictionary<Rsc7Drawable> DrawableDictionary;

        public YddFile() { }
        public YddFile(Rpf7FileEntry file) : base(file)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf7ResourceFileEntry;
            if (e == null) return;//no resource header..

            var r = new Rsc7DataReader(e, data);

            DrawableDictionary = r.ReadBlock<Rsc7DrawableDictionary<Rsc7Drawable>>();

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
        }

        public override byte[] Save()
        {
            if (DrawableDictionary == null) return null;
            if (DrawableDictionary.BlockMap.Item == null) DrawableDictionary.BlockMap = new Rsc7Ptr<Rsc7BlockMap>(new());
            var w = new Rsc7DataWriter();
            w.WriteBlock(DrawableDictionary);
            var data = w.Build(165);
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
