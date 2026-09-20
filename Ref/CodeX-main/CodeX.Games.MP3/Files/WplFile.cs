using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using CodeX.Games.MP3.RPF4;
using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text;

namespace CodeX.Games.MP3.Files
{
    public class WplFile
    {
        public string Path { get; set; }
        public Rpf4FileEntry FileEntry { get; set; }
        public string Name { get; set; }
        public JenkHash Hash { get; set; }
        public WplFile Parent { get; set; }
        public WplEntity[] Insts { get; set; }
        public WplGarage[] Garages { get; set; }
        public WplCarGen[] CarGens { get; set; }
        public WplTimecycleMod[] TimecycleMods { get; set; }
        public WplMloPortal[] MloPortals { get; set; }
        public WplLodMapping[] LodMappings { get; set; }
        public WplSlowZone[] SlowZones { get; set; }
        public WplBlok[] Bloks { get; set; }

        public BoundingBox BoundingBox;
        public BoundingBox StreamingBox;
        public List<WplEntity> RootEntities;

        public WplFile(string path)
        {
            Path = path;
            Name = System.IO.Path.GetFileName(Path);
            Hash = JenkHash.GenHash(System.IO.Path.GetFileNameWithoutExtension(Path).ToLowerInvariant());
        }

        public WplFile(Rpf4FileEntry e)
        {
            FileEntry = e;
            if (FileEntry != null)
            {
                Name = FileEntry.Name;
                Hash = FileEntry.ShortNameHash;
            }
        }

        public void Load(byte[] data)
        {
            using (var ms = new MemoryStream(data))
            {
                var br = new DataReader(ms);
                var vers = br.ReadUInt32();
                var inst = br.ReadUInt32();
                var unk1 = br.ReadUInt32();
                var grge = br.ReadUInt32();
                var cars = br.ReadUInt32();
                var tcyc = br.ReadUInt32();
                var unk5 = br.ReadUInt32();
                var unk6 = br.ReadUInt32();
                var unk7 = br.ReadUInt32();
                var mlop = br.ReadUInt32();
                var lodm = br.ReadUInt32();
                var slow = br.ReadUInt32();
                var unkb = br.ReadUInt32();
                var unkc = br.ReadUInt32();
                var unkd = br.ReadUInt32();
                var unke = br.ReadUInt32();
                var blok = br.ReadUInt32();

                _ = br.ReadUInt32();
                _ = br.ReadUInt32();

                if (inst > 0)
                {
                    Insts = new WplEntity[inst];
                    for (int i = 0; i < inst; i++)
                    {
                        Insts[i] = new WplEntity(br, this);
                    }
                }
                if (grge > 0)
                {
                    Garages = new WplGarage[grge];
                    for (int i = 0; i < grge; i++)
                    {
                        Garages[i] = new WplGarage(br);
                    }
                }
                if (cars > 0)
                {
                    CarGens = new WplCarGen[cars];
                    for (int i = 0; i < cars; i++)
                    {
                        CarGens[i] = new WplCarGen(br);
                    }
                }
                if (tcyc > 0)
                {
                    TimecycleMods = new WplTimecycleMod[tcyc];
                    for (int i = 0; i < tcyc; i++)
                    {
                        TimecycleMods[i] = new WplTimecycleMod(br);
                    }
                }
                if (mlop > 0)
                {
                    MloPortals = new WplMloPortal[mlop];
                    for (int i = 0; i < mlop; i++)
                    {
                        MloPortals[i] = new WplMloPortal(br);
                    }
                }
                if (blok > 0)
                {
                    Bloks = new WplBlok[blok];
                    for (int i = 0; i < blok; i++)
                    {
                        Bloks[i] = new WplBlok(br);
                    }
                }
                if (lodm > 0)//why are these at the end? probably added as an afterthought
                {
                    LodMappings = new WplLodMapping[lodm];
                    for (int i = 0; i < lodm; i++)
                    {
                        LodMappings[i] = new WplLodMapping(br);
                    }
                }
                if (slow > 0)//why are these at the end? probably added as an afterthought
                {
                    SlowZones = new WplSlowZone[slow];
                    for (int i = 0; i < slow; i++)
                    {
                        SlowZones[i] = new WplSlowZone(br);
                    }
                }
            }
        }

        public static string GetString(byte[] b)
        {
            var s = Encoding.ASCII.GetString(b);
            var i = s.IndexOf('\0');
            if (i > 0)
            {
                s = s.Substring(0, i);
            }
            else if (i == 0)
            {
                s = "";
            }
            return s;
        }

        public byte[] Save()
        {
            return null;
        }

        public override string ToString()
        {
            return Name;
        }
    }

    public class WplEntity : Entity
    {
        public WplFile Wpl { get; private set; }
        public JenkHash ModelName;
        public uint Flags;
        public int Unk1;
        public float LodDist;
        public int EntityCount;
        public int Unk2;
        public BaseArchetype Archetype;
        public new string Name => ModelName.ToString();

        public WplEntity()
        {

        }

        public WplEntity(DataReader r, WplFile wpl)
        {
            Wpl = wpl;
            Position = r.ReadVector3();
            Orientation = Quaternion.Inverse(r.ReadVector4().ToQuaternion());
            ModelName = r.ReadUInt32();
            Flags = r.ReadUInt32();
            ParentIndex = r.ReadInt32();
            Unk1 = r.ReadInt32();
            LodDist = r.ReadSingle();
            EntityCount = r.ReadInt32();
            Unk2 = r.ReadInt32();
        }

        public bool IsActive(int h)
        {
            if ((h < 0) || (h > 23)) return true;

            if (Archetype is TimeArchetype ta)
            {
                var tf = ta.TimeFlags;
                return ((tf >> h) & 1) == 1;
            }
            if (Archetype is TimeAnimArchetype taa)
            {
                var tf = taa.TimeFlags;
                return ((tf >> h) & 1) == 1;
            }
            return true;
        }

        public override string ToString()
        {
            return ModelName.ToString();//$"{ModelName} : {Flags} : {ParentIndex} : {Unk1} : {LodDist}";
        }
    }

    public class WplGarage
    {
        public Vector3 Min;
        public float FrontX;
        public float FrontY;
        public Vector3 Max;
        public uint DoorType;
        public uint GarageType;
        public string GarageName;

        public WplGarage()
        { }
        public WplGarage(DataReader r)
        {
            Min = r.ReadVector3();
            FrontX = r.ReadSingle();
            FrontY = r.ReadSingle();
            Max = r.ReadVector3();
            DoorType = r.ReadUInt32();
            GarageType = r.ReadUInt32();
            GarageName = WplFile.GetString(r.ReadBytes(8));
        }

        public override string ToString()
        {
            return GarageName;
        }
    }
    public class WplCarGen
    {
        public Vector3 Position;
        public float Unk1;
        public float RotationX;
        public float RotationY;
        public JenkHash ModelName;
        public uint Colour1;
        public uint Colour2;
        public uint Colour3;
        public uint ColourSpec;
        public uint Flags;
        public int Alarm;
        public int Unk2;

        public WplCarGen()
        { }
        public WplCarGen(DataReader r)
        {
            Position = r.ReadVector3();
            Unk1 = r.ReadSingle();
            RotationX = r.ReadSingle();
            RotationY = r.ReadSingle();
            ModelName = r.ReadUInt32();
            Colour1 = r.ReadUInt32();
            Colour2 = r.ReadUInt32();
            Colour3 = r.ReadUInt32();
            ColourSpec = r.ReadUInt32();
            Flags = r.ReadUInt32();
            Alarm = r.ReadInt32();
            Unk2 = r.ReadInt32();
        }

        public override string ToString()
        {
            return ModelName.ToString();
        }
    }
    public class WplTimecycleMod
    {
        public Vector3 Min;
        public Vector3 Max;
        public float Unk1;
        public float Unk2;
        public uint Unk3;
        public uint Unk4;
        public JenkHash Name;

        public WplTimecycleMod()
        { }
        public WplTimecycleMod(DataReader r)
        {
            Min = r.ReadVector3();
            Max = r.ReadVector3();
            Unk1 = r.ReadSingle();
            Unk2 = r.ReadSingle();
            Unk3 = r.ReadUInt32();
            Unk4 = r.ReadUInt32();
            Name = r.ReadUInt32();
        }

        public override string ToString()
        {
            return Name.ToString();
        }
    }
    public class WplMloPortal : Entity
    {
        public string ModelName;
        public uint Flags;
        public uint InteriorIndex;
        public uint Unk;

        public BaseArchetype DoorArchetype;
        public MloArchetype Archetype;

        public WplMloPortal()
        { }
        public WplMloPortal(DataReader r)
        {
            ModelName = WplFile.GetString(r.ReadBytes(24));
            Flags = r.ReadUInt32();
            InteriorIndex = r.ReadUInt32();
            Unk = r.ReadUInt32();
            Position = r.ReadVector3();
            Orientation = r.ReadVector4().ToQuaternion();
        }

        public override string ToString()
        {
            return ModelName;
        }
    }
    public class WplLodMapping
    {
        public Vector3 Min;
        public Vector3 Max;
        public uint CountFlags;
        public JenkHash[] Hashes;
        public string[] Names;

        public uint Count
        {
            get
            {
                return CountFlags & 0xFFFF;
            }
        }
        public uint Flags
        {
            get
            {
                return (CountFlags >> 24) & 0xFF;
            }
        }

        public WplLodMapping()
        { }
        public WplLodMapping(DataReader r)
        {
            Min = r.ReadVector3();
            Max = r.ReadVector3();
            CountFlags = r.ReadUInt32();
            Hashes = new JenkHash[10];
            for (int i = 0; i < 10; i++)
            {
                Hashes[i] = r.ReadUInt32();
            }
            Names = new string[10];
            for (int i = 0; i < 10; i++)
            {
                Names[i] = WplFile.GetString(r.ReadBytes(32));
                JenkIndex.Ensure(Names[i].ToLowerInvariant(), "GTA4");
            }
            if (Count != 10)
            { }
        }

        public override string ToString()
        {
            return Count.ToString() + ": " + Flags.ToString() + ": " + Min.ToString() + " - " + Max.ToString();
        }
    }

    public class WplSlowZone
    {
        public Vector3 Min;
        public Vector3 Max;

        public WplSlowZone()
        { }
        public WplSlowZone(DataReader r)
        {
            Min = r.ReadVector3();
            Max = r.ReadVector3();
        }

        public override string ToString()
        {
            return Min.ToString() + " - " + Max.ToString();
        }
    }

    public class WplBlok
    {
        public uint Unk0;
        public byte[] TextBytes;
        public string Text;
        public uint Unk1;
        public Vector2 Vec1;
        public Vector2 Vec2;
        public Vector2 Vec3;
        public Vector2 Vec4;

        public WplBlok()
        {

        }

        public WplBlok(DataReader r)
        {
            Unk0 = r.ReadUInt32();
            TextBytes = r.ReadBytes(92); //some interesting garbage in here
            Text = WplFile.GetString(TextBytes);
            Unk1 = r.ReadUInt32();
            Vec1 = r.ReadVector2();
            Vec2 = r.ReadVector2();
            Vec3 = r.ReadVector2();
            Vec4 = r.ReadVector2();
        }

        public override string ToString()
        {
            return Text;
        }
    }
}