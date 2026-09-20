using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Core.Engine
{
    public class Audio : BaseObject
    {
        //TODO!

    }

    public class AudioPack : FilePack
    {
        public Dictionary<string, Audio> Audios = new Dictionary<string, Audio>();

        public AudioPack(GameArchiveFileInfo info) : base(info)
        {
        }

        public override void Load(byte[] data)
        {
        }
        public override byte[] Save()
        {
            return null;
        }

        public override void Read(MetaNodeReader reader)
        {
        }
        public override void Write(MetaNodeWriter writer)
        {
        }
    }

}
