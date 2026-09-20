using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using CodeX.Games.Galaxia.Core;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace CodeX.Games.Galaxia.Spaces
{
    public class Nebula : Space
    {
        public NebulaData Data;

        public Nebula(Space parent, in Seed seed) : base(SpaceType.Nebula, parent, true, false)
        {
            SetSeed(seed);
            Generate(seed, ref Data);
            SetSize((long)(Data.Base.SpaceSize * 10000.0f));
        }


        public static void Generate(in Seed seed, ref NebulaData d)
        {
            //generate the nebula data.

            //nebula types:
            //-HII region - large diffuse(emission/reflection/dark) nebula - lit up by many stars
            //-Supernova remnant - centered on a neutron star, black hole, or white dwarf w/ companion
            //-Planetary/protoplanetary nebula - centered on intermediate mass star



            //to be implemented:
            //-star birth nebula (herbig-haro object) - lots of surrounding dust being lit up at center (may contain jets)
            //-planetary nebula - expanding jets/streams/shells, emissive and dust
            //-supernova - expanding single explosion



            var rnd = new Rand(seed);
            //var ph = seed.Parent;
            var ninfo = new NebulaSeedInfo(seed.Scale);
            //var nt = ninfo.NebulaType;
            var ss = (1L << (ninfo.NodeScale));
            var sf = (float)ss;
            var scale = sf * 0.0015f * 1e14f;
            var width = rnd.NextFloat(scale * 0.1f, scale * 10.0f);
            var height = rnd.NextFloat(width * 0.4f, width);


            d.Size = new Vector2(width, height);
            d.Class = new Vector2(0.0f, 0.0f); //TODO: determine Nebula class
            d.Orientation = rnd.NextQuaternion();
            d.OrientationInv = Quaternion.Normalize(Quaternion.Inverse(d.Orientation));

            //d.Variation = rnd.NextFloat(0.01f, 0.06f);
            //d.VariationNoise = rnd.NextFloat(0.2f, 5.0f);
            //d.DustAmount = rnd.NextFloat(0.5f, 1.0f);
            //d.DustNoise = rnd.NextFloat(20.0f, 50.0f);
            d.DustParticleSeed = rnd.NextFloat(0, 100000.0f);
            d.DustParticleSize = width * rnd.NextFloat(0.01f, 0.025f);//  0.0175f;
            d.DustType = (uint)rnd.NextFloat(0.0f, 5.0f);
            d.DustParticleCount = (uint)rnd.NextFloat(100.0f, 16383.0f);//16384
            //d.DustColour = rnd.NextVector4(C4F(0.4f, 0.2f, 0.08f, 1.0f), C4F(0.5f, 0.3f, 0.17f, 1.0f));
            //d.EmissionColour1 = rnd.NextVector4(C4F(0.13f, 0.10f, 0.06f, 1.0f), C4F(0.16f, 0.13f, 0.09f, 1.0f));
            //d.EmissionColour2 = rnd.NextVector4(C4F(0.11f, 0.13f, 0.13f, 0.1f), C4F(0.15f, 0.19f, 0.19f, 0.2f));
            d.ShellCount = (uint)rnd.NextFloat(0.0f, 5.0f);
            d.ShellSeed = (uint)rnd.NextFloat(0.0f, 100000.0f);
            d.ShellPad1 = (uint)rnd.NextFloat(0.0f, 10.0f);
            d.ShellPad2 = (uint)rnd.NextFloat(0.0f, 10.0f);


            d.Base.PointColour = new ColourF(3.0f, 0.15f, 0.9f, 0.9f);//TODO: FIX THIS SILLY PLACEHOLDER COLOUR
            d.Base.PointShine = 0.008f;// * d.Size.x / 200000.0f;// (d.BulgeSize.x / d.Size.x);
            d.Base.PointSize = d.Size.X * 3.0f;
            d.Base.Radius = new Vector3(Math.Max(d.Size.X, d.Size.Y)).Length(); // d.Size.x;// //BUG? which scale to use??
            d.Base.SpaceSize = d.Size.X; //not used since nebulae aren't subspaces
            d.Base.Orientation = d.Orientation;
            d.Base.Seed = seed;
        }
        public static void Generate(in Seed seed, byte[] data, int offset)
        {
            var d = new NebulaData();
            Generate(seed, ref d);
            BufferUtil.WriteStruct(data, offset, ref d);
        }


    }



    public struct NebulaData
    {
        public SpaceItemBase Base;
        public Quaternion Orientation; //how this nebula is oriented in the galaxy
        public Quaternion OrientationInv; //inverse orientation...
        public Vector2 Size;
        public Vector2 Class;
        //public float Variation;
        //public float VariationNoise;
        //public float DustAmount;
        //public float DustNoise;
        public float DustParticleSeed;
        public float DustParticleSize;
        public uint DustType;
        public uint DustParticleCount;
        //public Color4 DustColour;
        //public Color4 EmissionColour1;
        //public Color4 EmissionColour2;
        public uint ShellCount;
        public uint ShellSeed;
        public uint ShellPad1;
        public uint ShellPad2;
    }

    public enum NebulaType : byte
    {
        Supernova = 0, //expanding single star explosion
        Planetary = 1, //expanding jets/streams/shells, emissive and dust
        StarBirth = 2, //(herbig-haro object) - lots of surrounding dust being lit up at center (may contain jets)
        None = 255,
    }
    public enum NebulaSeedFlags : byte
    {
        None = 0,
        InCluster = 1,
    }
    public struct NebulaSeedInfo
    {
        public ulong Value;
        public long ScaleValue
        {
            get => (long)Value;
            set => Value = (ulong)value;
        }
        public byte NodeScale               //0x00000000000000FF - node scale, power of 2
        {
            get => GetByte(0);
            set => SetByte(0, value);
        }
        public NebulaType NebulaType        //0x000000000000FF00 - nebula type
        {
            get => (NebulaType)GetByte(8);
            set => SetByte(8, (byte)value);
        }
        public StarType NebulaStarType      //0x0000000000FF0000 - nebula star type
        {
            get => (StarType)GetByte(16);
            set => SetByte(16, (byte)value);
        }
        public NebulaSeedFlags Flags        //0x00000000FF000000 - flags
        {
            get => (NebulaSeedFlags)GetByte(24);
            set => SetByte(24, (byte)value);
        }
        public ushort Dust                  //0x0000FFFF00000000 - surrounding dust amount
        {
            get => GetUShort(32);
            set => SetUShort(32, value);
        }
        public ushort Age                   //0xFFFF000000000000 - age range, Myr
        {
            get => GetUShort(48);
            set => SetUShort(48, value);
        }


        public NebulaSeedInfo(ulong value)
        {
            Value = value;
        }
        public NebulaSeedInfo(long value)
        {
            Value = (ulong)value;
        }


        private byte GetByte(int offset)
        {
            return (byte)((Value >> offset) & 0xFF);
        }
        private void SetByte(int offset, byte value)
        {
            var mask = ~(0xFFul << offset);
            Value = (Value & mask) + (((ulong)value) << offset);
        }
        private ushort GetUShort(int offset)
        {
            return (ushort)((Value >> offset) & 0xFFFF);
        }
        private void SetUShort(int offset, ushort value)
        {
            var mask = ~(0xFFFFul << offset);
            Value = (Value & mask) + (((ulong)value) << offset);
        }
    }



}
