using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.RDR2.RPF8;
using CodeX.Games.RDR2.RSC8;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Games.RDR2.Files
{
    public class YftFile : PiecePack
    {
        public Rsc8Fragment Fragment;

        public YftFile() { }
        public YftFile(Rpf8FileEntry file) : base(file)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf8FileEntry;
            var r = new Rsc8DataReader(e, data);

            Fragment = r.ReadBlock<Rsc8Fragment>();

            Piece = Fragment?.Drawable.Item;
            Pieces = new Dictionary<JenkHash, Piece>();
            if (Piece != null)
            {
                Piece.FilePack = this;
                Pieces.Add(e.ShortNameHash, Piece);
            }

            //var analyzer = new BlockAnalyzer(r, FileInfo);
        }
        public override byte[] Save()
        {
            if (Fragment == null) return null;
            if (Fragment.BlockMap.Item == null) Fragment.BlockMap = new Rsc8Ptr<Rsc8BlockMap>(new());
            var w = new Rsc8DataWriter();
            w.WriteBlock(Fragment);
            var data = w.Build(186);
            return data;
        }
        public override void Read(MetaNodeReader reader)
        {
            Fragment = new();
            Fragment.Read(reader);
        }
        public override void Write(MetaNodeWriter writer)
        {
            Fragment?.Write(writer);
        }
    }
}
