using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Games.TES5.Files
{
    public class StringsFile
    {
        public GameArchiveFileInfo FileInfo;
        public bool IsLongStrings;
        public Dictionary<uint, string> Strings = new Dictionary<uint, string>();  


        public StringsFile(GameArchiveFileInfo f)
        {
            FileInfo = f;
            if (f?.NameLower != null)
            {
                if (f.NameLower.EndsWith("lstrings"))
                {
                    IsLongStrings = true;
                }
            }
        }


        public void Load(byte[] data)
        {
            var nstrs = BufferUtil.ReadUint(data, 0);
            var dsize = BufferUtil.ReadUint(data, 4);
            var hlen = 8 + nstrs * 8;
            for (var i = 0; i < nstrs; i++)
            {
                var strnum = BufferUtil.ReadUint(data, 8 + (i * 8));
                var offset = BufferUtil.ReadUint(data, 12 + (i * 8));
                var o = (int)(hlen + offset);
                if (o >= data.Length)
                { continue; }
                var str = "";
                if (IsLongStrings)
                {
                    var strlen = (int)BufferUtil.ReadUint(data, o);
                    if (o + 4 + strlen > data.Length)
                    { continue; }
                    str = Encoding.ASCII.GetString(data, o + 4, strlen);
                }
                else
                {
                    byte c = 0xFF;
                    var strbeg = o;
                    while (c != 0)
                    {
                        if (o >= data.Length)
                        { break; }
                        c = data[o++];
                    }
                    var strlen = o - strbeg;
                    str = Encoding.ASCII.GetString(data, strbeg, strlen-1);
                }
                if (Strings.ContainsKey(strnum))
                { }
                Strings[strnum] = str;
            }


        }


    }
}
