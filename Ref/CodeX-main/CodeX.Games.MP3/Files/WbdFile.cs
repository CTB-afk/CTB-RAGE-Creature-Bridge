using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.MP3.RPF4;
using CodeX.Games.MP3.RSC5;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Games.MP3.Files
{
    public class WbdFile : PiecePack
    {
        public Rsc5BoundsDictionary BoundsDictionary;

        public WbdFile(Rpf4FileEntry file) : base(file)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf4FileEntry;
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
                    if (b is Rsc5BoundComposite bc)
                    {
                        if (bc.Children.Items.Length > 0)
                        {
                            int c = 0;
                            foreach (var child in bc.Children.Items)
                            {
                                Pieces.Add(JenkHash.GenHash($"{i}_{c++}"), child);
                            }
                        }
                    }
                    else
                    {
                        Pieces.Add(h, b);
                    }
                }
            }
        }

        public override byte[] Save()
        {
            return null;
        }

    }
}
