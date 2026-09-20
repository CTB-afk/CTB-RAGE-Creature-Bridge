using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CodeX.Games.Galaxia.Core
{
    public struct Seed : IEquatable<Seed>
    {
        public Vector3L Position;
        public long Scale;
        public long Parent;
        public long Type;

        public SpaceType SpaceType  => (SpaceType)(Type & 0xFFFF);


        public bool Equals(Seed other)
        {
            return (Position == other.Position) && (Scale == other.Scale) && (Parent == other.Parent) && (Type == other.Type);
        }
        public override bool Equals(object obj)
        {
            if (obj is Seed s)
            {
                return (Position == s.Position) && (Scale == s.Scale) && (Parent == s.Parent) && (Type == s.Type);
            }
            return false;
        }
        public override int GetHashCode()
        {
            return (Position.X, Position.Y, Position.Z, Scale, Parent, Type).GetHashCode();
        }
        public static bool operator ==(Seed a, Seed b)
        {
            return (a.Position == b.Position) && (a.Scale == b.Scale) && (a.Parent == b.Parent) && (a.Type == b.Type);
        }
        public static bool operator !=(Seed a, Seed b)
        {
            return (a.Position != b.Position) || (a.Scale != b.Scale) || (a.Parent != b.Parent) || (a.Type != b.Type);
        }


        public long Hash64()
	    {
            ulong h = 2996785023445004651UL;//random 64bit prime
		    h = (h * 31UL) + (ulong)Position.X;
            h = (h * 31UL) + (ulong)Position.Y;
            h = (h * 31UL) + (ulong)Position.Z;
		    h = (h * 31UL) + (ulong)Scale;
		    h = (h * 31UL) + (ulong)Parent;
		    h = (h * 31UL) + (ulong)Type;
            return (long)h;
	    }


        public static Seed Parse(string str)
        {
            if (string.IsNullOrEmpty(str)) return default;
            var parts = str.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length != 6) return default;
            var c = CultureInfo.InvariantCulture;
            var s = new Seed();
            long.TryParse(parts[0], c, out s.Position.X);
            long.TryParse(parts[1], c, out s.Position.Y);
            long.TryParse(parts[2], c, out s.Position.Z);
            long.TryParse(parts[3], c, out s.Scale);
            long.TryParse(parts[4], c, out s.Parent);
            long.TryParse(parts[5], c, out s.Type);
            return s;
        }
        public string SerialString()
        {
            var c = CultureInfo.InvariantCulture;
            return string.Format(c, "{0},{1},{2},{3},{4},{5}", Position.X, Position.Y, Position.Z, Scale, Parent, Type);
        }

        public override string ToString()
        {
            return $"{SpaceType} {Position}, {Scale}, {Parent}, {Type}";
        }

    }
}
