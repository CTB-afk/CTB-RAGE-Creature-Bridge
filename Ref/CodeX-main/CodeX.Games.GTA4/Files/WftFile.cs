using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using CodeX.Games.GTA4.IMG3;
using CodeX.Games.GTA4.RSC5;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Games.GTA4.Files
{
    public class WftFile : PiecePack
    {
        public Rsc5Fragment Fragment;

        public WftFile(Img3FileEntry file) : base(file)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Img3FileEntry;
            var r = new Rsc5DataReader(e, data);

            Fragment = r.ReadBlock<Rsc5Fragment>();

            Pieces = new Dictionary<JenkHash, Piece>();

            Piece = Fragment;
            if (Piece != null)
            {
                Piece.Name = e.Name;
                Piece.FilePack = this;
                Pieces[e.ShortNameHash] = Piece;
            }

        }

        public override byte[] Save()
        {
            return null;
        }

    }
}
