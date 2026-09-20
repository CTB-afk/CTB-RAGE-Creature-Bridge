using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.GTA4.IMG3;
using CodeX.Games.GTA4.RSC5;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Games.GTA4.Files
{
    public class WdrFile : PiecePack
    {
        public Rsc5Drawable Drawable;

        public WdrFile(Img3FileEntry file) : base(file)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Img3FileEntry;
            var r = new Rsc5DataReader(e, data);

            Drawable = r.ReadBlock<Rsc5Drawable>();

            Piece = Drawable;
            Pieces = new Dictionary<JenkHash, Piece>();
            if (Piece != null)
            {
                Piece.Name = e.Name;
                Piece.FilePack = this;
                Pieces.Add(e.ShortNameHash, Piece);
            }

        }

        public override byte[] Save()
        {
            return null;
        }

    }
}
