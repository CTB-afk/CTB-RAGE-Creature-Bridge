using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.Engine
{
    public class Asset : BaseObject
    {
        //represents a template for an entity that can be spawned into a level
        //(for things that can appear in the asset browser)

        public Level Level;//source of this item
        public Piece Piece;
        public bool DelayLoad;
        public bool LoadRequested;



        public virtual Entity CreateEntity()
        {
            if (Piece != null)
            {
                return new Entity(Piece);
            }
            return null;
        }


        public virtual void DelayLoadPiece()
        {
            //override this as necessary to perform delayed loading
            LoadRequested = true;
        }
        public virtual void LoadPiece()
        {
            //override this as necessary to perform the actual load
        }
        public virtual void UnloadPiece()
        {
            //perhaps something might need to be removed from a cache here
            Piece = null;
            LoadRequested = false;
        }



        public static Asset[] BaseAssets;
        static Asset()
        {
            BaseAssets = new[]
            {
                CreateShapeAsset(Shape.CreateCube()),
                CreateShapeAsset(Shape.CreateSphere()),
                CreateShapeAsset(Shape.CreateCylinder(4, false, 0.25f, 1, true)),
                CreateShapeAsset(Shape.CreateCapsule(4, false, 0.5f, 1, true)),
                CreateShapeAsset(Shape.CreateCone(4, false, 0.5f, 1)),
                CreateShapeAsset(Shape.CreateTorus()),
                CreateShapeAsset(Shape.CreateArrow(16, 16, false, 1, 0.2f, 0.4f, 0.4f)),
                CreateShapeAsset(Shape.CreateTriPrism(Vector3.One))
            };
        }
        private static Asset CreateShapeAsset(Shape s)
        {
            var a = new Asset();
            a.Name = s.Name;
            a.Piece = new Piece(s);
            return a;
        }
        public static Asset GetBaseAsset(string name)
        {
            if (BaseAssets == null) return null;
            foreach (var asset in BaseAssets)
            {
                var cmp = string.Compare(asset.Name, name, StringComparison.InvariantCultureIgnoreCase);
                if (cmp == 0) return asset;
            }
            if (BaseAssets.Length == 0) return null;
            return BaseAssets[0];//default cube
        }
    }
}
