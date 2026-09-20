using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.RDR2.RPF8;
using CodeX.Games.RDR2.RSC8;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Games.RDR2.Files
{
    public class YtdFile : TexturePack
    {
        public Rsc8TextureDictionary TextureDictionary;
        public Dictionary<JenkHash, Rsc8Texture> TextureLookup;

        public YtdFile() { }
        public YtdFile(Rpf8FileEntry file) : base(file)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf8FileEntry;
            var r = new Rsc8DataReader(e, data);

            TextureDictionary = r.ReadBlock<Rsc8TextureDictionary>();

            Textures = new Dictionary<string, Texture>();
            TextureLookup = new Dictionary<JenkHash, Rsc8Texture>();
            if (TextureDictionary?.Textures.Items != null)
            {
                foreach (var tex in TextureDictionary.Textures.Items)
                {
                    Textures[tex.Name] = tex;
                    TextureLookup[new JenkHash(tex.Name)] = tex;
                    tex.Pack = this;
                }
            }

            //if (Textures.Count > 4)
            //{
            //    var analyzer = new BlockAnalyzer(r, FileInfo);
            //}
        }
        public override byte[] Save()
        {
            if (TextureDictionary == null) return null;
            if (TextureDictionary.BlockMap.Item == null) TextureDictionary.BlockMap = new Rsc8Ptr<Rsc8BlockMap>(new());
            var w = new Rsc8DataWriter();
            w.WriteBlock(TextureDictionary);
            var data = w.Build(2);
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
            var newtexs2 = new List<Rsc8Texture>();

            foreach (var tex in textures)
            {
                var rtex = tex as Rsc8Texture;
                if (rtex == null)
                {
                    rtex = Rsc8Texture.Create(tex);
                }
                newtexs.Add(rtex);
                newtexs2.Add(rtex);
            }
            if (TextureDictionary == null)
            {
                TextureDictionary = new Rsc8TextureDictionary();
            }

            TextureDictionary.Build(newtexs2);

            base.BuildFromTextureList(newtexs);

            TextureLookup = new Dictionary<JenkHash, Rsc8Texture>();
            if (TextureDictionary?.Textures.Items != null)
            {
                foreach (var tex in TextureDictionary.Textures.Items)
                {
                    TextureLookup[new JenkHash(tex.Name)] = tex;
                }
            }

        }
    }
}
