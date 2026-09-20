using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.GTA5.RPF7;
using CodeX.Games.GTA5.RSC7;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Games.GTA5.Files
{
    public class YdrFile : PiecePack
    {
        public Rsc7Drawable Drawable;

        public YdrFile() { }
        public YdrFile(Rpf7FileEntry file) : base(file)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf7ResourceFileEntry;
            if (e == null) return;//no resource header..

            var r = new Rsc7DataReader(e, data);

            Drawable = r.ReadBlock<Rsc7Drawable>();

            Piece = Drawable;
            Pieces = new Dictionary<JenkHash, Piece>();
            if (Piece != null)
            {
                Piece.FilePack = this;
                Pieces.Add(e.ShortNameHash, Piece);
            }

        }

        public override byte[] Save()
        {
            if (Drawable == null) return null;
            if (Drawable.BlockMap.Item == null) Drawable.BlockMap = new Rsc7Ptr<Rsc7BlockMap>(new());
            var w = new Rsc7DataWriter();
            w.WriteBlock(Drawable);
            var data = w.Build(165);
            return data;
        }

        public override void Read(MetaNodeReader reader)
        {
            Drawable = new();
            Drawable.Read(reader);
        }
        public override void Write(MetaNodeWriter writer)
        {
            Drawable?.Write(writer);
        }

    }
}
