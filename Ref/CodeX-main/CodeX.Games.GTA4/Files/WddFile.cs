using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.GTA4.IMG3;
using CodeX.Games.GTA4.RSC5;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Games.GTA4.Files
{
    public class WddFile : PiecePack
    {
        public Rsc5DrawableDictionary DrawableDictionary;

        public WddFile(Img3FileEntry file) : base(file)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Img3FileEntry;
            var r = new Rsc5DataReader(e, data);

            DrawableDictionary = r.ReadBlock<Rsc5DrawableDictionary>();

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
                    drawable.Name = hash.ToString();
                    Pieces[hash] = drawable;
                }
            }
        }

        public override byte[] Save()
        {
            return null;
        }

    }
}
