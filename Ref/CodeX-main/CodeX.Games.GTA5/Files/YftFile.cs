using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.GTA5.RPF7;
using CodeX.Games.GTA5.RSC7;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Games.GTA5.Files
{
    public class YftFile : PiecePack
    {
        public Rsc7Fragment Fragment;

        public YftFile() { }
        public YftFile(Rpf7FileEntry file) : base(file)
        {
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf7ResourceFileEntry;
            var r = new Rsc7DataReader(e, data);

            Fragment = r.ReadBlock<Rsc7Fragment>();

            Piece = Fragment?.Drawable.Item;

            if (Piece != null)
            {
                Piece.FilePack = this;
                Piece.Collider = Fragment?.PhysicsLODGroup.Item?.PhysicsLOD1.Item?.Bounds.Item ?? Piece.Collider;
            }

            //var bbmin = new Vector3(float.MaxValue);
            //var bbmax = new Vector3(float.MinValue);
            //var d = Fragment?.Drawable.Item;

            //Skeleton skel = null;//d.Skeleton;
            //var lodDistHigh = 100.0f;// Math.Max(d.LodDistHigh, 100.0f);
            //var lodDistMed = 300.0f;// Math.Max(d.LodDistMed, 300.0f);
            //var lodDistLow = 1000.0f;// Math.Max(d.LodDistLow, 1000.0f);
            //var lodDistVlow = 9999.0f;// Math.Max(d.LodDistVlow, 9999.0f);
            //var lodlists = new List<Model>[4];
            //for (int l = 0; l < 4; l++)
            //{
            //    lodlists[l] = new List<Model>();
            //}
            //if (d.Lods != null)
            //{
            //    for (int l = 0; l < 4; l++)
            //    {
            //        var lodlist = lodlists[l];
            //        var dlod = d.Lods[l];
            //        if (dlod == null) continue;
            //        lodlist.AddRange(dlod.Models);
            //    }
            //}
            //if (Fragment.children != null)
            //{
            //    for (int i = 0; i < Fragment.children.Length; i++)
            //    {
            //        var child = Fragment.children[i];
            //        if (child == null) continue;
            //        for (int l = 0; l < 4; l++)
            //        {
            //            var lodlist = lodlists[l];
            //            var d1 = child.drawable.Item;
            //            if (d1?.Lods != null)
            //            {
            //                bbmin = Vector3.Min(bbmin, d1.BoundingBoxMin.XYZ());
            //                bbmax = Vector3.Max(bbmax, d1.BoundingBoxMax.XYZ());
            //                d1.ShaderGroup = d.ShaderGroup;
            //                d1.AssignShaders();
            //                var dlod = d1.Lods[l];
            //                if (dlod == null) continue;
            //                lodlist.AddRange(dlod.Models);
            //            }
            //            //todo: show d2?
            //        }
            //    }
            //}
            //bbmin = Vector3.Zero;
            //bbmax = Vector3.Zero;


            //Piece = new Piece();
            //Piece.Lods = new PieceLod[4];
            //Piece.Lods[0] = new PieceLod() { LodDist = lodDistHigh, Models = lodlists[0].ToArray() };
            //Piece.Lods[1] = new PieceLod() { LodDist = lodDistMed, Models = lodlists[1].ToArray() };
            //Piece.Lods[2] = new PieceLod() { LodDist = lodDistLow, Models = lodlists[2].ToArray() };
            //Piece.Lods[3] = new PieceLod() { LodDist = lodDistVlow, Models = lodlists[3].ToArray() };
            //Piece.Skeleton = skel;
            //Piece.BoundingSphere = new BoundingSphere((bbmin + bbmax) * 0.5f, (bbmax - bbmin).Length() * 0.5f);
            //Piece.BoundingBox = new BoundingBox(bbmin, bbmax);
            //Piece.UpdateAllModels();


            Pieces = new Dictionary<JenkHash, Piece>();
            Pieces.Add(e.ShortNameHash, Piece);

        }

        public override byte[] Save()
        {
            return null;
        }

        public override void Read(MetaNodeReader reader)
        {
            //TODO
        }
        public override void Write(MetaNodeWriter writer)
        {
            //TODO
        }

    }
}
