using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.MP3.RPF4;
using CodeX.Games.MP3.RSC5;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Games.MP3.Files
{
    public class WdrFile : PiecePack
    {
        public Rsc5Drawable Drawable;
        public string Name;

        public WdrFile(Rpf4FileEntry file) : base(file)
        {
            Name = file.NameLower;
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf4FileEntry;
            var r = new Rsc5DataReader(e, data);

            Drawable = r.ReadBlock<Rsc5Drawable>();
            Piece = Drawable;
            Pieces = new Dictionary<JenkHash, Piece>();

            if (Drawable != null)
            {
                Pieces.Add(e.ShortNameHash, Drawable);
            }

        }

        public override byte[] Save()
        {
            return null;
        }

        public string WriteXml()
        {
            var sb = new StringBuilder();
            sb.AppendLine(Xml.Header);

            Xml.OpenTag(sb, 0, "Drawable");
            Xml.StringTag(sb, 1, "Name", Name.Replace(".xvd", ""));
            Drawable.WriteXml(sb, 1);
            Xml.CloseTag(sb, 0, "Drawable");

            var str = sb.ToString();
            return str;
        }
    }
}
