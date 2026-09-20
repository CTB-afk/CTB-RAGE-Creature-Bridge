using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using CodeX.Games.GTA4.IMG3;
using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.GTA4.Files
{
    [TC(typeof(EXP))] public class WplFile
    {
        public string Path { get; set; }
        public Img3FileEntry FileEntry { get; set; }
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

        public BoundingBox BoundingBox { get; set; }
        public BoundingBox StreamingBox { get; set; }
        public List<WplEntity> RootEntities { get; set; }

        public WplFile(string path)
        {
            Path = path;
            Name = System.IO.Path.GetFileName(Path);
            Hash = JenkHash.GenHash(System.IO.Path.GetFileNameWithoutExtension(Path).ToLowerInvariant());
        }
        public WplFile(Img3FileEntry e)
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

                if (inst > 0)
                {
                    Insts = new WplEntity[inst];
                    for (int i = 0; i < inst; i++)
                    {
                        Insts[i] = new WplEntity(br, this);
                    }
                }
                if (unk1 > 0)
                { }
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
                if (unk5 > 0)
                { }
                if (unk6 > 0)
                { }
                if (unk7 > 0)
                { }
                if (mlop > 0)
                {
                    MloPortals = new WplMloPortal[mlop];
                    for (int i = 0; i < mlop; i++)
                    {
                        MloPortals[i] = new WplMloPortal(br);
                    }
                }
                if (unkb > 0)
                { }
                if (unkc > 0)
                { }
                if (unkd > 0)
                { }
                if (unke > 0)
                { }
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


                if (ms.Position != data.Length)
                { }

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


        public void InitLods()
        {
            if (Insts != null)
            {
                if (RootEntities == null)
                {
                    RootEntities = new List<WplEntity>();
                }
                foreach (var inst in Insts)
                {
                    if (inst.ParentIndex >= 0)
                    {
                        if (Parent != null)
                        {
                            if (Parent.Insts != null)
                            {
                                if (inst.ParentIndex < Parent.Insts.Length)
                                {
                                    inst.LodParent = Parent.Insts[inst.ParentIndex];
                                }
                                else
                                { }
                            }
                            else
                            { }
                        }
                        else
                        {
                            if (inst.ParentIndex < Insts.Length)
                            {
                                inst.LodParent = Insts[inst.ParentIndex];
                            }
                            else
                            { }
                        }
                    }
                    if (inst.LodParent != null)
                    {
                        inst.LodParent.AddLodChild(inst);
                    }
                    else
                    {
                        RootEntities.Add(inst);
                    }
                }
            }
        }
        public void InitChildLodDists()
        {
            if (Insts != null)
            {
                foreach (var inst in Insts)
                {
                    inst.UpdateChildLodDist();
                }
            }
        }

        public void UpdateExtents()
        {
            var bbmin = new Vector3(float.MaxValue);
            var bbmax = new Vector3(float.MinValue);
            var semin = new Vector3(float.MaxValue);
            var semax = new Vector3(float.MinValue);
            if (Insts != null)
            {
                foreach (var inst in Insts)
                {
                    if (inst.Archetype != null)
                    {
                        bbmin = Vector3.Min(bbmin, inst.BoundingBox.Minimum);
                        bbmax = Vector3.Max(bbmax, inst.BoundingBox.Maximum);
                        semin = Vector3.Min(semin, inst.BoundingBox.Minimum - new Vector3(inst.LodDistMax));
                        semax = Vector3.Max(semax, inst.BoundingBox.Maximum + new Vector3(inst.LodDistMax));
                    }
                    else
                    { }
                }
            }
            if (MloPortals != null)
            {
                foreach (var inst in MloPortals)
                {
                    if (inst.DoorArchetype != null)
                    {
                        bbmin = Vector3.Min(bbmin, inst.BoundingBox.Minimum);
                        bbmax = Vector3.Max(bbmax, inst.BoundingBox.Maximum);
                        semin = Vector3.Min(semin, inst.BoundingBox.Minimum - new Vector3(inst.LodDistMax));
                        semax = Vector3.Max(semax, inst.BoundingBox.Maximum + new Vector3(inst.LodDistMax));
                    }
                    else
                    { }
                }
            }
            if (CarGens != null)
            {
                foreach (var cargen in CarGens)
                {
                    bbmin = Vector3.Min(bbmin, cargen.Position);
                    bbmax = Vector3.Max(bbmax, cargen.Position);
                    semin = Vector3.Min(semin, cargen.Position - new Vector3(100.0f));
                    semax = Vector3.Max(semax, cargen.Position + new Vector3(100.0f));
                }
            }
            if (Garages != null)
            {
                foreach (var garage in Garages)
                {
                    bbmin = Vector3.Min(bbmin, garage.Min);
                    bbmax = Vector3.Max(bbmax, garage.Max);
                    semin = Vector3.Min(semin, garage.Min - new Vector3(100.0f));
                    semax = Vector3.Max(semax, garage.Max + new Vector3(100.0f));
                }
            }
            if (SlowZones != null)
            {
                foreach (var slowZone in SlowZones)
                {
                    bbmin = Vector3.Min(bbmin, slowZone.Min);
                    bbmax = Vector3.Max(bbmax, slowZone.Max);
                    semin = Vector3.Min(semin, slowZone.Min - new Vector3(100.0f));
                    semax = Vector3.Max(semax, slowZone.Max + new Vector3(100.0f));
                }
            }
            if (LodMappings != null)
            {
                foreach (var lodMapping in LodMappings)
                {
                    bbmin = Vector3.Min(bbmin, lodMapping.Min);
                    bbmax = Vector3.Max(bbmax, lodMapping.Max);
                    semin = Vector3.Min(semin, lodMapping.Min - new Vector3(100.0f));
                    semax = Vector3.Max(semax, lodMapping.Max + new Vector3(100.0f));
                }
            }
            if (bbmin.X != float.MaxValue)
            {
                BoundingBox = new BoundingBox(bbmin, bbmax);
                StreamingBox = new BoundingBox(semin, semax);
            }
            else
            { }
        }



        public override string ToString()
        {
            return Name;
        }
    }



    [TC(typeof(EXP))] public class WplEntity : Entity
    {
        public WplFile Wpl { get; private set; }
        public JenkHash ModelName { get; set; }
        public uint Flags { get; set; }
        public int Unk1 { get; set; }
        public float LodDist { get; set; }

        public BaseArchetype Archetype { get; set; }
        public MloInstance MloInstance;//when this entity's archetype is an MloArchetype
        public WplEntity MloParent { get; set; }//parent MLO object when this entity is in an MLO
        public Quaternion OrientationOrig;//original value loaded from file, or orientation relative to MLO
        public Vector3 PositionOrig;//original value loaded from file, or position relative to MLO


        public WplEntity()
        { }
        public WplEntity(DataReader r, WplFile wpl)
        {
            Wpl = wpl;
            PositionOrig = r.ReadVector3();
            Position = PositionOrig;
            OrientationOrig = r.ReadVector4().ToQuaternion();
            OrientationInv = OrientationOrig;
            Orientation = Quaternion.Inverse(OrientationInv);
            ModelName = r.ReadUInt32();
            Flags = r.ReadUInt32();
            ParentIndex = r.ReadInt32();
            Unk1 = r.ReadInt32();
            LodDist = r.ReadSingle();
            Name = ModelName.ToString();
        }
        public WplEntity(Entity mloInst, MloEntity mloEnt)
        {
            var mloi = mloInst as WplEntity;
            if (mloi == null) return;
            if (mloEnt == null) return;
            var mloo = mloi.OrientationOrig;
            Wpl = mloi.Wpl;
            PositionOrig = mloEnt.Position;
            Position = mloi.Position + mloo.Multiply(mloEnt.Position);
            OrientationOrig = mloEnt.Orientation;
            Orientation = Quaternion.Normalize(mloo * mloEnt.Orientation);
            OrientationInv = Quaternion.Inverse(Orientation);
            ModelName = JenkHash.GenHash(mloEnt.Name);
            Flags = mloEnt.Flags;
            LodLevel = mloEnt.LodLevel;
            LodDist = -1.0f;//use archetype value for this?
            Name = mloEnt.Name;
            MloParent = mloi;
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


        public override void UpdateBounds()
        {
            if (Archetype != null)
            {
                UpdateBoundsFromLocal(Archetype.BoundingSphere, Archetype.BoundingBox);
            }
            else
            {
                base.UpdateBounds();
            }
        }

        public void SetArchetype(BaseArchetype arch)
        {
            Archetype = arch;
            if (arch == null) return;
            if (LodDist <= 0)
            {
                LodDistMax = Archetype.DrawDistance;
            }
            else
            {
                LodDistMax = LodDist;
            }

            if (arch is MloArchetype mloa)
            {
                MloInstance = new MloInstance(this, mloa);
                Orientation = OrientationOrig;//for some reason, MLO instance orientations are inverse of usual entities
                OrientationInv = Quaternion.Inverse(Orientation);
            }

            UpdateBounds();
        }

        public void UpdateChildLodDist()
        {
            if (LodChildren != null)
            {
                var cloddist = 0.0f;
                foreach (var child in LodChildren)
                {
                    cloddist = Math.Max(cloddist, child.LodDistMax);
                }
                LodDistMin = cloddist;
                if (LodDistMin > LodDistMax)
                { }
            }
        }


        public override string ToString()
        {
            return ModelName.ToString();//$"{ModelName} : {Flags} : {ParentIndex} : {Unk1} : {LodDist}";
        }
    }
    [TC(typeof(EXP))] public class WplGarage
    {
        public Vector3 Min { get; set; }
        public float FrontX { get; set; }
        public float FrontY { get; set; }
        public Vector3 Max { get; set; }
        public uint DoorType { get; set; }
        public uint GarageType { get; set; }
        public string GarageName { get; set; }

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
    [TC(typeof(EXP))] public class WplCarGen
    {
        public Vector3 Position { get; set; }
        public float Unk1 { get; set; }
        public float RotationX { get; set; }
        public float RotationY { get; set; }
        public JenkHash ModelName { get; set; }
        public uint Colour1 { get; set; }
        public uint Colour2 { get; set; }
        public uint Colour3 { get; set; }
        public uint ColourSpec { get; set; }
        public uint Flags { get; set; }
        public int Alarm { get; set; }
        public int Unk2 { get; set; }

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
    [TC(typeof(EXP))] public class WplTimecycleMod
    {
        public Vector3 Min { get; set; }
        public Vector3 Max { get; set; }
        public float Unk1 { get; set; }
        public float Unk2 { get; set; }
        public uint Unk3 { get; set; }
        public uint Unk4 { get; set; }
        public JenkHash Name { get; set; }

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
    [TC(typeof(EXP))] public class WplMloPortal : Entity
    {
        public string ModelName { get; set; }
        public uint Flags { get; set; }
        public uint InteriorIndex { get; set; }
        public uint Unk { get; set; }

        public BaseArchetype DoorArchetype { get; set; }
        public MloArchetype Archetype { get; set; }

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

        public override void UpdateBounds()
        {
            if (DoorArchetype != null)
            {
                UpdateWorldTransform();
                UpdateBoundsFromLocal(DoorArchetype.BoundingSphere, DoorArchetype.BoundingBox);
            }
            else
            {
                base.UpdateBounds();
            }
        }

        public void SetDoorArchetype(BaseArchetype arch)
        {
            DoorArchetype = arch;
            LodDistMax = arch.DrawDistance;

            UpdateBounds();
        }

        public override string ToString()
        {
            return ModelName;
        }
    }
    [TC(typeof(EXP))] public class WplLodMapping
    {
        public Vector3 Min { get; set; }
        public Vector3 Max { get; set; }
        public uint CountFlags { get; set; }
        public JenkHash[] Hashes { get; set; }
        public string[] Names { get; set; }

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
    [TC(typeof(EXP))] public class WplSlowZone
    {
        public Vector3 Min { get; set; }
        public Vector3 Max { get; set; }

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
    [TC(typeof(EXP))] public class WplBlok
    {
        public uint Unk0 { get; set; }
        public byte[] TextBytes { get; set; }
        public string Text { get; set; }
        public uint Unk1 { get; set; }
        public Vector2 Vec1 { get; set; }
        public Vector2 Vec2 { get; set; }
        public Vector2 Vec3 { get; set; }
        public Vector2 Vec4 { get; set; }

        public WplBlok()
        { }
        public WplBlok(DataReader r)
        {
            Unk0 = r.ReadUInt32();
            TextBytes = r.ReadBytes(92);//some interesting garbage in here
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
