using CodeX.Core.Engine;
using CodeX.Games.MP3.RPF4;
using CodeX.Games.MP3.RSC5;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Games.MP3.Files
{
    public class WtdFile : TexturePack
    {
        public Rsc5TextureDictionary TextureDictionary;

        public WtdFile(Rpf4FileEntry file) : base(file)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf4FileEntry;
            var r = new Rsc5DataReader(e, data);

            TextureDictionary = r.ReadBlock<Rsc5TextureDictionary>();

            Textures = new Dictionary<string, Texture>();
            if (TextureDictionary?.Textures.Items != null)
            {
                foreach (var tex in TextureDictionary.Textures.Items)
                {
                    Textures[tex.Name] = tex;
                    tex.Pack = this;
                }
            }
        }

        public override byte[] Save()
        {
            return null;
        }

        public override void BuildFromTextureList(List<Texture> textures)
        {
            //TODO: build TextureDictionary object
            base.BuildFromTextureList(textures);
        }
    }
}
