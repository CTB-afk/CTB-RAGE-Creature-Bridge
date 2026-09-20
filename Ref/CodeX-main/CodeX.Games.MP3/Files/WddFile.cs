using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.MP3.RPF4;
using CodeX.Games.MP3.RSC5;
using System.Collections.Generic;

namespace CodeX.Games.MP3.Files
{
    public class WddFile : PiecePack
    {
        public Rsc5DrawableDictionary<Rsc5Drawable> DrawableDictionary;

        public WddFile(Rpf4FileEntry file) : base(file)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf4FileEntry;
            var r = new Rsc5DataReader(e, data);

            DrawableDictionary = r.ReadBlock<Rsc5DrawableDictionary<Rsc5Drawable>>();

            Pieces = new Dictionary<JenkHash, Piece>();
            if ((DrawableDictionary?.Drawables.Items != null) && (DrawableDictionary?.Hashes.Items != null))
            {
                var drawables = DrawableDictionary.Drawables.Items;
                var hashes = DrawableDictionary.Hashes.Items;
                for (int i = 0; i < drawables.Length; i++)
                {
                    var drawable = drawables[i];
                    var hash = (i < hashes.Length) ? hashes[i] : 0;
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
