using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.GTA5.RPF7;
using CodeX.Games.GTA5.RSC7;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Games.GTA5.Files
{
    public class YtdFile : TexturePack
    {
        public Rsc7TextureDictionary TextureDictionary;

        public YtdFile() { }
        public YtdFile(Rpf7FileEntry file) : base(file)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf7ResourceFileEntry;
            var r = new Rsc7DataReader(e, data);

            TextureDictionary = r.ReadBlock<Rsc7TextureDictionary>();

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
            if (TextureDictionary == null) return null;
            if (TextureDictionary.BlockMap.Item == null) TextureDictionary.BlockMap = new Rsc7Ptr<Rsc7BlockMap>(new());
            var w = new Rsc7DataWriter();
            w.WriteBlock(TextureDictionary);
            var data = w.Build(13);
            return data;
        }
        public override void Read(MetaNodeReader reader)
        {
            TextureDictionary = new();
            TextureDictionary.Read(reader);
        }
        public override void Write(MetaNodeWriter writer)
        {
            TextureDictionary?.Write(writer);
        }

        public override void BuildFromTextureList(List<Texture> textures)
        {
            var newtexs = new List<Texture>();
            var newtexs2 = new List<Rsc7Texture>();
            var hashes = new List<JenkHash>();

            textures.Sort((a, b) =>
            {
                return JenkHash.GenHash(a.Name).CompareTo(JenkHash.GenHash(b.Name));//ouch
            });

            foreach (var tex in textures)
            {
                var rtex = tex as Rsc7Texture;
                if (rtex == null)
                {
                    rtex = Rsc7Texture.Create(tex);
                }
                newtexs.Add(rtex);
                newtexs2.Add(rtex);
                hashes.Add(JenkHash.GenHash(rtex.Name.ToLowerInvariant()));
            }
            if (TextureDictionary == null)
            {
                TextureDictionary = new Rsc7TextureDictionary();
                //TODO: create new txd
            }

            TextureDictionary.Textures = new Rsc7PtrArr<Rsc7Texture>(newtexs2.ToArray());
            TextureDictionary.Hashes = new Rsc7Arr<JenkHash>(hashes.ToArray());

            base.BuildFromTextureList(newtexs);
        }
    }
}
