using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.MP3.RPF4;
using CodeX.Games.MP3.RSC5;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Games.MP3.Files
{
    public class WbnFile : PiecePack
    {
        public Rsc5BoundsFile BoundsFile;

        public WbnFile(Rpf4FileEntry file) : base(file)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf4FileEntry;
            var r = new Rsc5DataReader(e, data);

            BoundsFile = r.ReadBlock<Rsc5BoundsFile>();
            Pieces = new Dictionary<JenkHash, Piece>();

            var b = BoundsFile?.Bounds.Item;
            if (b != null)
            {
                Piece = b;
                if (b is Rsc5BoundComposite bc)
                {
                    if (bc.Children.Items.Length > 0)
                    {
                        var idx = 1u;
                        foreach (var child in bc.Children.Items)
                        {
                            Pieces.Add(e.ShortNameHash + idx, child);
                            idx++;
                        }
                    }
                }
                else
                {
                    Pieces.Add(e.ShortNameHash, b);
                }
            }
        }

        public override byte[] Save()
        {
            return null;
        }
    }
}
