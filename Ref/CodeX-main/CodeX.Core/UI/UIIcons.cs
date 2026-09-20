using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using System;
using System.Numerics;

namespace CodeX.Core.UI
{
    public class UIIcons
    {

        public class DropdownArrow : Texture
        {
            public static Texture Up = new DropdownArrow(14, Direction.Up);
            public static Texture Down = new DropdownArrow(14, Direction.Down);
            public static Texture Left = new DropdownArrow(14, Direction.Left);
            public static Texture Right = new DropdownArrow(14, Direction.Right);

            public DropdownArrow(ushort size, Direction dir = Direction.Down)
            {
                var ds = 0.25f * size;//distance field spread
                var ds2 = ds * 2.0f;
                var bs = size / 14f;
                var p1 = new Vector2(3f, 6.5f) * bs;
                var p2 = new Vector2(6.5f, 10.5f) * bs;
                var p3 = new Vector2(10f, 6.5f) * bs;
                switch (dir)
                {
                    case Direction.Up:
                        p1 = new Vector2(10f, 9.5f) * bs;
                        p2 = new Vector2(6.5f, 5.5f) * bs;
                        p3 = new Vector2(3f, 9.5f) * bs;
                        break;
                    case Direction.Left:
                        p1 = new Vector2(9.5f, 4f) * bs;
                        p2 = new Vector2(5.5f, 7.5f) * bs;
                        p3 = new Vector2(9.5f, 11f) * bs;
                        break;
                    case Direction.Right:
                        p1 = new Vector2(6.5f, 11f) * bs;
                        p2 = new Vector2(10.5f, 7.5f) * bs;
                        p3 = new Vector2(6.5f, 4f) * bs;
                        break;
                }
                var dc = size * size;
                var data = new byte[dc];
                for (int i = 0; i < dc; i++)
                {
                    var x = i % size;
                    var y = i / size;
                    var v = new Vector2(x, y);
                    var d1 = LineMath.DistanceFieldTest(v, p1, p2, out var w1);
                    var d2 = LineMath.DistanceFieldTest(v, p2, p3, out var w2);
                    var d3 = LineMath.DistanceFieldTest(v, p3, p1, out var w3);
                    var d = Math.Min(Math.Min(d1, d2), d3);
                    var w = w1 + w2 + w3;
                    d = (w != 0) ? d : -d;
                    var dn = FloatUtil.Saturate((d + ds) / ds2);
                    data[i] = (byte)(dn * 255.0f);
                }

                Sampler = TextureSampler.LinearClamp;
                Format = TextureFormat.A8;
                Width = size;
                Height = size;
                Stride = size;
                MipLevels = 1;
                Data = data;
                Name = "DropdownArrow";
                ImmediateLoad = true;
            }


            public enum Direction
            {
                Up,
                Down,
                Left,
                Right,
            }

        }
        public class CheckMark : Texture
        {
            public static Texture Default = new CheckMark(14);

            public CheckMark(ushort size)
            {
                var th = 0.08f * size;//thickness
                var ds = 0.25f * size;//distance field spread
                var ds2 = ds * 2.0f;
                var bs = size / 14f;
                var p1 = new Vector2(2f, 7f) * bs;
                var p2 = new Vector2(5f, 10f) * bs;
                var p3 = new Vector2(11f, 3f) * bs;
                var dc = size * size;
                var data = new byte[dc];
                for (int i = 0; i < dc; i++)
                {
                    var x = i % size;
                    var y = i / size;
                    var v = new Vector2(x, y);
                    var d1 = LineMath.PointSegmentDistance(v, p1, p2);
                    var d2 = LineMath.PointSegmentDistance(v, p2, p3);
                    var d = th - Math.Min(d1, d2);
                    var dn = FloatUtil.Saturate((d + ds) / ds2);
                    data[i] = (byte)(dn * 255.0f);
                }

                Sampler = TextureSampler.LinearClamp;
                Format = TextureFormat.A8;
                Width = size;
                Height = size;
                Stride = size;
                MipLevels = 1;
                Data = data;
                Name = "CheckMark";
                ImmediateLoad = true;
            }
        }

        public class CloseButton : Texture
        {
            public static Texture Default = new CloseButton(14);

            public CloseButton(ushort size)
            {
                var th = 0.08f * size;//thickness
                var ds = 0.25f * size;//distance field spread
                var ds2 = ds * 2.0f;
                var bs = size / 14f;
                var p1 = new Vector2(3f, 3f) * bs;
                var p2 = new Vector2(11f, 11f) * bs;
                var p3 = new Vector2(11f, 3f) * bs;
                var p4 = new Vector2(3f, 11f) * bs;
                var dc = size * size;
                var data = new byte[dc];
                for (int i = 0; i < dc; i++)
                {
                    var x = i % size;
                    var y = i / size;
                    var v = new Vector2(x, y);
                    var d1 = LineMath.PointSegmentDistance(v, p1, p2);
                    var d2 = LineMath.PointSegmentDistance(v, p3, p4);
                    var d = th - Math.Min(d1, d2);
                    var dn = FloatUtil.Saturate((d + ds) / ds2);
                    data[i] = (byte)(dn * 255.0f);
                }

                Sampler = TextureSampler.LinearClamp;
                Format = TextureFormat.A8;
                Width = size;
                Height = size;
                Stride = size;
                MipLevels = 1;
                Data = data;
                Name = "CloseButton";
                ImmediateLoad = true;
            }
        }
        public class MinimiseButton : Texture
        {
            public static Texture Default = new MinimiseButton(14);

            public MinimiseButton(ushort size)
            {
                var th = 0.08f * size;//thickness
                var ds = 0.25f * size;//distance field spread
                var ds2 = ds * 2.0f;
                var bs = size / 14f;
                var p1 = new Vector2(3f, 9f) * bs;
                var p2 = new Vector2(7f, 5f) * bs;
                var p3 = new Vector2(7f, 5f) * bs;
                var p4 = new Vector2(11f, 9f) * bs;
                var dc = size * size;
                var data = new byte[dc];
                for (int i = 0; i < dc; i++)
                {
                    var x = i % size;
                    var y = i / size;
                    var v = new Vector2(x, y);
                    var d1 = LineMath.PointSegmentDistance(v, p1, p2);
                    var d2 = LineMath.PointSegmentDistance(v, p3, p4);
                    var d = th - Math.Min(d1, d2);
                    var dn = FloatUtil.Saturate((d + ds) / ds2);
                    data[i] = (byte)(dn * 255.0f);
                }

                Sampler = TextureSampler.LinearClamp;
                Format = TextureFormat.A8;
                Width = size;
                Height = size;
                Stride = size;
                MipLevels = 1;
                Data = data;
                Name = "MinimiseButton";
                ImmediateLoad = true;
            }
        }

    }
}
