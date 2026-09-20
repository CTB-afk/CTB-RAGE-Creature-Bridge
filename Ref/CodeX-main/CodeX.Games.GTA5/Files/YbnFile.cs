using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.GTA5.RPF7;
using CodeX.Games.GTA5.RSC7;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Games.GTA5.Files
{
    public class YbnFile : PiecePack
    {
        public Rsc7Bounds Bounds;

        public YbnFile() { }
        public YbnFile(Rpf7FileEntry file) : base(file)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf7ResourceFileEntry;
            var r = new Rsc7DataReader(e, data);

            Bounds = r.ReadBlock(Rsc7Bounds.Create);

            Pieces = new Dictionary<JenkHash, Piece>();
            var b = Bounds;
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
            if (Bounds == null) return null;
            if (Bounds.BlockMap.Item == null) Bounds.BlockMap = new Rsc7Ptr<Rsc7BlockMap>(new());
            var w = new Rsc7DataWriter();
            w.WriteBlock(Bounds);
            var data = w.Build(43);
            return data;
        }

        public override void Read(MetaNodeReader reader)
        {
            Bounds = Rsc7Bounds.Create(reader.ReadString("@type"));
            Bounds.Read(reader);
        }
        public override void Write(MetaNodeWriter writer)
        {
            Bounds?.Write(writer);
        }

    }
}
