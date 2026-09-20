using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using CodeX.Games.Galaxia.Spaces;
using System;
using System.Numerics;

namespace CodeX.Games.Galaxia
{
    public class GalaxiaGame : Game
    {
        public override string Name => "Galaxia";
        public override string ShortName => "Galaxia";
        public override bool EnableMapView => true;

        public override Scene GetScene(SceneManager sceneMan)
        {
            var universe = new Universe(this);
            var scene = new Scene(sceneMan);
            scene.Game = this;
            scene.Name = "Galaxia Scene";
            scene.DefaultAmbientLight = Light.CreateAmbient(true, new Vector3(0.001f, 0.001f, 0.001f), new Vector3(0.001f, 0.001f, 0.001f), new Vector3(0.001f, 0.001f, 0.001f), new Vector3(0.001f, 0.001f, 0.001f), 1.0f);
            scene.DefaultDirectionalLight = Light.CreateDirectional(new Vector3(0.2593434f, 0.4794255f, -0.8383867f), new Vector3(0.1f, 0.1f, 0.1f), new Vector3(0, 0, 0), 0.0f);
            scene.Player = new GalaxiaPlayer(scene, universe);//scene.CreateDefaultPlayer();
            scene.CreateDefaultCamera();
            scene.CreateDefaultWeather();
            scene.Camera.ZFar = 1000000000000.0f;//default 10000000000.0f; - extra distance needed for drawing planets
            scene.AddFixedLevel(universe);
            return scene;//base.GetScene();
        }
        public override Level GetMapLevel()
        {
            //return Space.CreateTestSpace();
            return new Universe(this);
            //return null;
            //var g = new Space(SpaceType.Galaxy, u, null, 0, true, false);
            //var s = new Space(SpaceType.Star, g, null, 0, true, false);
            //var p = new Space(SpaceType.Planet, s, null, 0, true, false);
            //var a = Atmosphere.CreateEarthLike(5000000.0f, 5100000.0f);
            //         //var om = Shape.CreateSphere(6, false, 5000000.0f); //"ocean" sphere
            //         //var ocol = new Color(0.1f, 0.2f, 0.6f, 1.0f);
            //         //var opar = new Color(0.0f, 0.0f, 0.0f, 1.0f);
            //         //om.SetDefaultTextures(Texture.CreateOnePx(ocol), null, Texture.CreateOnePx(opar));
            //         //var o = new Model() { Meshes = new[] { om }, Name = "Ocean" };
            //         var l = new PieceLod() { Models = new[] { a, /*o*/ }, LodDist = 100000000000000.0f };
            //p.Piece = new Piece() { Lods = new[] { l }, Name = "Planet" };
            //p.BoundingSphere = new BoundingSphere(Vector3.Zero, 5100000.0f);
            //u.Add(g);
            //g.Add(s);
            //s.Add(p);
        }
    }

    public class GalaxiaFileManager : FileManager
    {
        //this is currently just a placeholder type to use with StreamingLevel

        public override string ArchiveTypeName => throw new NotImplementedException();
        public override string ArchiveExtension => throw new NotImplementedException();

        public GalaxiaFileManager(GalaxiaGame game) : base(game)
        {
        }

        public override byte[] ConvertFromText(string text, string filename)
        {
            throw new NotImplementedException();
        }
        public override byte[] ConvertFromXml(string xml, string filename, string folder = "")
        {
            throw new NotImplementedException();
        }
        public override string ConvertToText(GameArchiveFileInfo file, byte[] data, out string newfilename)
        {
            throw new NotImplementedException();
        }
        public override string ConvertToXml(GameArchiveFileInfo file, byte[] data, out string newfilename, out object infoObject, string folder = "")
        {
            throw new NotImplementedException();
        }
        public override string GetXmlFormatName(string filename, out int trimlength)
        {
            throw new NotImplementedException();
        }
        public override bool IsArchive(string filename)
        {
            throw new NotImplementedException();
        }
        public override GameArchive GetArchive(string path, string relpath)
        {
            throw new NotImplementedException();
        }
        public override GameArchive CreateArchive(string gamefolder, string relpath)
        {
            throw new NotImplementedException();
        }
        public override GameArchive CreateArchive(GameArchiveDirectory dir, string name)
        {
            throw new NotImplementedException();
        }
        public override GameArchiveDirectory CreateDirectory(GameArchiveDirectory dir, string name)
        {
            throw new NotImplementedException();
        }
        public override GameArchiveFileInfo CreateFile(GameArchiveDirectory dir, string name, byte[] data, bool overwrite = true)
        {
            throw new NotImplementedException();
        }
        public override GameArchiveFileInfo CreateFileEntry(string name, string path, ref byte[] data)
        {
            throw new NotImplementedException();
        }
        public override void Defragment(GameArchive file, Action<string, float> progress = null)
        {
            throw new NotImplementedException();
        }
        public override void DeleteEntry(GameArchiveEntry entry)
        {
            throw new NotImplementedException();
        }
        public override void RenameArchive(GameArchive file, string newname)
        {
            throw new NotImplementedException();
        }
        public override void RenameEntry(GameArchiveEntry entry, string newname)
        {
            throw new NotImplementedException();
        }
        public override bool Init()
        {
            throw new NotImplementedException();
        }
        public override void InitArchives(string[] files)
        {
            throw new NotImplementedException();
        }
        public override void InitArchivesComplete()
        {
            throw new NotImplementedException();
        }
        public override void InitCreateInfos()
        {
            throw new NotImplementedException();
        }
        public override void InitFileTypes()
        {
            throw new NotImplementedException();
        }
        public override AudioPack LoadAudioPack(GameArchiveFileInfo file, byte[] data = null)
        {
            throw new NotImplementedException();
        }
        public override DataBagPack LoadDataBagPack(GameArchiveFileInfo file, byte[] data = null)
        {
            throw new NotImplementedException();
        }
        public override T LoadMetaNode<T>(GameArchiveFileInfo file, byte[] data = null)
        {
            throw new NotImplementedException();
        }
        public override PiecePack LoadPiecePack(GameArchiveFileInfo file, byte[] data = null, bool loadDependencies = false)
        {
            throw new NotImplementedException();
        }
        public override TexturePack LoadTexturePack(GameArchiveFileInfo file, byte[] data = null)
        {
            throw new NotImplementedException();
        }
        public override void LoadStartupCache()
        {
            throw new NotImplementedException();
        }
        public override void SaveStartupCache()
        {
            throw new NotImplementedException();
        }
    }
}
