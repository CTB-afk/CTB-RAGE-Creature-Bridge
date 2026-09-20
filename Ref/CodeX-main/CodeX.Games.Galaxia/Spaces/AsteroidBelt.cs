using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using CodeX.Games.Galaxia.Core;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace CodeX.Games.Galaxia.Spaces
{
    public class AsteroidBelt : Space
    {
        public AsteroidBeltData Data;
        public Orbit Orbit;
        public StarSystem System;

        public AsteroidBelt(Space parent, in Seed seed) : base(SpaceType.AsteroidBelt, parent, false, false)
        {
            SetSeed(seed);
            Generate(seed, ref Data);
            SetSize((long)(Data.Base.SpaceSize * 1.0f));

            var shapevec = new Vector3(Data.Size.X, Data.Size.Y, Data.Thickness) * UnitsPerMeter;
            Shape = SpaceShape.Belt;
            ShapeVar = new Vector3L(shapevec);
            ExitShapeVar.X = (long)((double)ShapeVar.X * ExitDistScale); //outer exit rad
            ExitShapeVar.Y = (long)((double)ShapeVar.Y * EntryDistScale); //inner exit rad
            ExitShapeVar.Z = (long)((double)ShapeVar.Z * ExitDistScale); //thickness exit rad
        }
        public override void UpdateBounds()
        {
            //base.UpdateBounds();
            UpdateWorldTransform();
            var r = Data.Size.X;//*star.UnitsPerMeter
            BoundingSphere = new BoundingSphere(Vector3.Zero, r);
            BoundingBox = new BoundingBox(new Vector3(-r), new Vector3(r));
        }

        public static void Generate(in Seed seed, ref AsteroidBeltData d)
        {
            //var rnd = new Rand(seed);
            var beltSeed = new AsteroidBeltSeed(seed);

            float orad = beltSeed.SemiMajorMax;// (float)seed.Position.x; //outer rad
            float irad = beltSeed.SemiMajorMin;// (float)seed.Position.y; //inner rad
            //float thick = (float)seed.Position.z; //thickness var

            d.Size.X = orad;
            d.Size.Y = irad;
            d.Class.X = 0.0f;
            d.Class.Y = 0.0f;
            d.Thickness = beltSeed.Thickness;
            d.Density = beltSeed.Density;// Rnd.NextFloatPow(-3.0f, -1.0f);


            d.Base.PointColour = new ColourF(1.0f);
            d.Base.PointShine = 1.0f;
            d.Base.PointSize = d.Size.X;
            d.Base.Radius = d.Size.X;// V3FLength(V3FF(MMax(width, height)));
            d.Base.SpaceSize = d.Size.X;
            d.Base.Orientation = Quaternion.Identity;// d.Orientation;
            d.Base.Seed = seed;
        }
        public static void Generate(in Seed seed, byte[] data, int offset)
        {
            var d = new AsteroidBeltData();
            Generate(seed, ref d);
            BufferUtil.WriteStruct(data, offset, ref d);
        }

        public override void GetPrimaryLightSources(in Vector3L pos, out SpaceLightSource l1, out SpaceLightSource l2)
        {
            //for the local scene's lighting
            if (ParentSpace != null)
            {
                var ppos = TransformToParent(pos);
                ParentSpace.GetPrimaryLightSources(ppos, out l1, out l2);
                l1.Direction = OrientationInv.Multiply(l1.Direction);
                l2.Direction = OrientationInv.Multiply(l2.Direction);
            }
            else
            {
                base.GetPrimaryLightSources(pos, out l1, out l2);
            }
        }
    }

    public struct AsteroidBeltSeed
    {
        public Seed Seed;

        public float SemiMajorMin       //(Scale.0 x32)
        {
            get => BufferUtil.GetUintFloat((uint)(Seed.Scale & 0xFFFFFFFF));
            set => Seed.Scale = (long)(((ulong)Seed.Scale & 0xFFFFFFFF00000000) + BufferUtil.GetFloatUint(value));
        }
        public float SemiMajorMax       //(Scale.1 x32)
        {
            get => BufferUtil.GetUintFloat((uint)((Seed.Scale >> 32) & 0xFFFFFFFF));
            set => Seed.Scale = (long)(((ulong)Seed.Scale & 0x00000000FFFFFFFF) + ((ulong)BufferUtil.GetFloatUint(value) << 32));
        }
        public float Thickness          //(Position.X.0 x32)
        {
            get => BufferUtil.GetUintFloat((uint)(Seed.Position.X & 0xFFFFFFFF));
            set => Seed.Position.X = (long)(((ulong)Seed.Position.X & 0xFFFFFFFF00000000) + BufferUtil.GetFloatUint(value));
        }
        public float Density            //(Position.X.1 x32)
        {
            get => BufferUtil.GetUintFloat((uint)((Seed.Position.X >> 32) & 0xFFFFFFFF));
            set => Seed.Position.X = (long)(((ulong)Seed.Position.X & 0x00000000FFFFFFFF) + ((ulong)BufferUtil.GetFloatUint(value) << 32));
        }
        public ushort Index             //(Position.Y.0 x16)
        {
            get => (ushort)(Seed.Position.Y & 0xFFFF);
            set => Seed.Position.Y = (long)(((ulong)Seed.Position.Y & 0xFFFFFFFFFFFF0000) + value);
        }
        public ushort ParentIndex       //(Position.Y.1 x16)
        {
            get => (ushort)((Seed.Position.Y >> 16) & 0xFFFF);
            set => Seed.Position.Y = (long)(((ulong)Seed.Position.Y & 0xFFFFFFFF0000FFFF) + ((ulong)value << 16));
        }
        public uint Flags               //(Position.Y.2 x32)
        {
            get => (uint)((Seed.Position.Y >> 32) & 0xFFFFFFFF);
            set => Seed.Position.Y = (long)(((ulong)Seed.Position.Y & 0x00000000FFFFFFFF) + ((ulong)value << 32));
        }
        public ulong CompositionData    //(Position.Z x64)    //bit flags
        {
            get => (ulong)Seed.Position.Z;
            set => Seed.Position.Z = (long)value;
        }

        public AsteroidBeltSeed(in Seed seed)
        {
            Seed = seed;
        }
    }

    public struct AsteroidBeltData
    {
        public SpaceItemBase Base;
        public Vector2 Size; //x: outer radius; y: inner radius
        public Vector2 Class;
        public float Thickness;
        public float Density;
    }
}
