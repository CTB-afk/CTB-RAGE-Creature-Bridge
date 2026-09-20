using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.GTA4.IMG3;
using CodeX.Games.GTA4.RSC5;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Games.GTA4.Files
{
    public class WbdFile : PiecePack
    {
        public Rsc5BoundsDictionary BoundsDictionary;

        public WbdFile(Img3FileEntry file) : base(file)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Img3FileEntry;
            var r = new Rsc5DataReader(e, data);

            BoundsDictionary = r.ReadBlock<Rsc5BoundsDictionary>();

            Pieces = new Dictionary<JenkHash, Piece>();
            var items = BoundsDictionary?.Bounds.Items;
            var hashes = BoundsDictionary?.Hashes.Items;
            if ((items != null) && (hashes != null))
            {
                for (int i = 0; i < items.Length; i++)
                {
                    var b = items[i];
                    var h = hashes[i];
                    var p = new Piece();
                    p.Name = h.ToString();
                    p.FilePack = this;
                    p.Collider = b;
                    p.UpdateBounds();
                    Pieces.Add(h, p);
                }
            }
        }

        public override byte[] Save()
        {
            return null;
        }

    }
}
