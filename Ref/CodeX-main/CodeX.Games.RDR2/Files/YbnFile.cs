using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.RDR2.RPF8;
using CodeX.Games.RDR2.RSC8;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Games.RDR2.Files
{
    public class YbnFile : PiecePack
    {
        public Rsc8Bounds Bounds;

        public YbnFile() { }
        public YbnFile(Rpf8FileEntry file) : base(file)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf8FileEntry;
            var r = new Rsc8DataReader(e, data);

            Bounds = r.ReadBlock(Rsc8Bounds.Create);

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

            //var analyzer = new BlockAnalyzer(r, FileInfo);
        }
        public override byte[] Save()
        {
            if (Bounds == null) return null;
            if (Bounds.BlockMap.Item == null) Bounds.BlockMap = new Rsc8Ptr<Rsc8BlockMap>(new());
            var w = new Rsc8DataWriter();
            w.WriteBlock(Bounds);
            var data = w.Build(47);
            return data;
        }
        public override void Read(MetaNodeReader reader)
        {
            Bounds = Rsc8Bounds.Create(reader.ReadString("@type"));
            Bounds.Read(reader);
        }
        public override void Write(MetaNodeWriter writer)
        {
            Bounds?.Write(writer);
        }

    }
}

