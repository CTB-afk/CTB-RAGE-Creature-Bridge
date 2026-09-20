using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.GTA4.IMG3;
using CodeX.Games.GTA4.RSC5;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Games.GTA4.Files
{
    public class WbnFile : PiecePack
    {
        public Rsc5BoundsFile BoundsFile;

        public WbnFile(Img3FileEntry file) : base(file)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Img3FileEntry;
            var r = new Rsc5DataReader(e, data);

            BoundsFile = r.ReadBlock<Rsc5BoundsFile>();

            Pieces = new Dictionary<JenkHash, Piece>();
            var b = BoundsFile?.Bounds.Item;
            if (b != null)
            {
                Piece = new Piece();
                Piece.Name = e.Name;
                Piece.FilePack = this;
                Piece.Collider = b;
                Piece.UpdateBounds();
                Pieces.Add(e.ShortNameHash, Piece);
            }
        }

        public override byte[] Save()
        {
            return null;
        }

    }
}
