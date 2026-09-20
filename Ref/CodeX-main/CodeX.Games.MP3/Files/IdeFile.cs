using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace CodeX.Games.MP3.Files
{
    public class IdeFile
    {
        public string[] AllLines { get; set; }
        public List<BaseArchetype> Archetypes { get; set; } = new List<BaseArchetype>();
        public Dictionary<string, BaseArchetype> ArchetypeDict { get; set; } = new Dictionary<string, BaseArchetype>();
        public List<Base2DFX> Effects { get; set; } = new List<Base2DFX>();
        public List<TextureDependency> TextureDependencies { get; set; } = new List<TextureDependency>();

        public void Load(byte[] data)
        {
            var text = Encoding.UTF8.GetString(data);
            var lines = text.Split('\n');
            Load(lines);
        }

        public byte[] Save()
        {
            return null;
        }

        public void Load(string[] lines)
        {
            AllLines = lines;
            string section = "";

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                string tline = line.Trim();
                bool insomething = !string.IsNullOrEmpty(section);

                if (string.IsNullOrEmpty(tline))
                    continue; //blank line
                if (tline.StartsWith("#"))
                    continue; //commented out

                if (!insomething)
                {
                    section = tline;
                    continue;
                }
                if (tline.StartsWith("end") && insomething)
                {
                    section = "";
                    continue;
                }

                switch (section)
                {
                    case "objs": //objects
                        {
                            BaseArchetype arch = new BaseArchetype();
                            arch.Load(tline);
                            Archetypes.Add(arch);
                            ArchetypeDict[arch.Name] = arch;
                        }
                        break;
                    case "tobj": //timed objects
                        {
                            TimeArchetype tarch = new TimeArchetype();
                            tarch.Load(tline);
                            Archetypes.Add(tarch);
                            ArchetypeDict[tarch.Name] = tarch;
                        }
                        break;
                    case "anim": //anim objects
                        {
                            AnimArchetype arch = new AnimArchetype();
                            arch.Load(tline);
                            Archetypes.Add(arch);
                            ArchetypeDict[arch.Name] = arch;
                        }
                        break;
                    case "mlo": //mlo
                        {
                            MloArchetype march = new MloArchetype();
                            i = march.LoadMLO(lines, i);
                            Archetypes.Add(march);
                            ArchetypeDict[march.Name] = march;
                        }
                        break;
                    case "2dfx":
                        {
                            Base2DFX basefx = Base2DFX.Create(tline);
                            Effects.Add(basefx);
                            BaseArchetype ownerArch;

                            if (ArchetypeDict.TryGetValue(basefx.ObjectID, out ownerArch))
                                ownerArch.AddEffect(basefx);
                        }
                        break;
                    case "txdp": //texture dict dependencies / parents
                        {
                            TextureDependency txd = new TextureDependency();
                            txd.Load(tline);
                            TextureDependencies.Add(txd);
                        }
                        break;
                    case "tanm"://timed animation archetypes
                        {
                            TimeAnimArchetype arch = new TimeAnimArchetype();
                            arch.Load(tline);
                            Archetypes.Add(arch);
                            ArchetypeDict[arch.Name] = arch;
                        }
                        break;
                    case "weap"://TODO: weapon archetypes
                    case "hier"://TODO
                    case "amat"://TODO
                    case "cars"://TODO
                    case "peds"://TODO
                    case "agrps"://TODO (ped model audio groups)
                        break;
                    default:
                        break;
                }
            }
        }
    }

    public class BaseArchetype
    {
        public string Name { get; set; }
        public string TxdName { get; set; }
        public float DrawDistance { get; set; }
        public int Flags { get; set; }
        public float Unknown1 { get; set; }
        public BoundingBox BoundingBox { get; set; }
        public BoundingSphere BoundingSphere { get; set; }
        public string LODModel { get; set; }
        public List<Base2DFX> Effects { get; set; }

        public void Load(string objstr)
        {
            string[] parts = objstr.Split(',');
            Load(parts);
        }

        public virtual void Load(string[] parts)
        {
            Name = parts[0].Trim().ToLowerInvariant();
            TxdName = parts[1].Trim().ToLowerInvariant();
            DrawDistance = FloatUtil.Parse(parts[2].Trim());
            Flags = int.Parse(parts[3].Trim());

            if (parts.Length < 5) return;

            Unknown1 = FloatUtil.Parse(parts[4].Trim());
            BoundingBox = new BoundingBox(
                new Vector3(
                    FloatUtil.Parse(parts[5].Trim()),
                    FloatUtil.Parse(parts[6].Trim()),
                    FloatUtil.Parse(parts[7].Trim())
                ), new Vector3(
                    FloatUtil.Parse(parts[8].Trim()),
                    FloatUtil.Parse(parts[9].Trim()),
                    FloatUtil.Parse(parts[10].Trim())
                ));
            BoundingSphere = new BoundingSphere(
                new Vector3(
                    FloatUtil.Parse(parts[11].Trim()),
                    FloatUtil.Parse(parts[12].Trim()),
                    FloatUtil.Parse(parts[13].Trim())
                ),
                FloatUtil.Parse(parts[14].Trim())
                );
            LODModel = parts[15].Trim().ToLowerInvariant();
        }

        public void AddEffect(Base2DFX effect)
        {
            if (Effects == null) Effects = new List<Base2DFX>();
            Effects.Add(effect);
        }

        public override string ToString()
        {
            return "Base: " + Name;
        }
    }

    public class AnimArchetype : BaseArchetype
    {
        public string ClipDictionary { get; set; }

        public override void Load(string[] parts)
        {
            Name = parts[0].Trim().ToLowerInvariant();
            TxdName = parts[1].Trim().ToLowerInvariant();
            ClipDictionary = parts[2].Trim().ToLowerInvariant();
            DrawDistance = FloatUtil.Parse(parts[3].Trim());
            Flags = int.Parse(parts[4].Trim());
            Unknown1 = FloatUtil.Parse(parts[5].Trim());
            BoundingBox = new BoundingBox(
                new Vector3(
                    FloatUtil.Parse(parts[6].Trim()),
                    FloatUtil.Parse(parts[7].Trim()),
                    FloatUtil.Parse(parts[8].Trim())
                ), new Vector3(
                    FloatUtil.Parse(parts[9].Trim()),
                    FloatUtil.Parse(parts[10].Trim()),
                    FloatUtil.Parse(parts[11].Trim())
                ));
            BoundingSphere = new BoundingSphere(
                new Vector3(
                    FloatUtil.Parse(parts[12].Trim()),
                    FloatUtil.Parse(parts[13].Trim()),
                    FloatUtil.Parse(parts[14].Trim())
                ),
                FloatUtil.Parse(parts[15].Trim())
                );
            LODModel = parts[16].Trim().ToLowerInvariant();
        }

        public override string ToString()
        {
            return "Anim: " + Name;
        }
    }
    public class TimeArchetype : BaseArchetype
    {
        public int TimeFlags { get; set; }

        public override void Load(string[] parts)
        {
            base.Load(parts);

            TimeFlags = int.Parse(parts[16].Trim());
        }

        public override string ToString()
        {
            return "Time: " + Name;
        }
    }

    public class TimeAnimArchetype : AnimArchetype
    {
        public int TimeFlags { get; set; }

        public override void Load(string[] parts)
        {
            base.Load(parts);

            TimeFlags = int.Parse(parts[17].Trim());
        }

        public override string ToString()
        {
            return "TimeAnim: " + Name;
        }
    }

    public class MloArchetype : BaseArchetype
    {
        public int RoomCount { get; set; }
        public int PortalCount { get; set; }
        public int EntityCountHD { get; set; }
        public float LodDist1 { get; set; }
        public float LodDist2 { get; set; }
        public float LodDist3 { get; set; }

        public List<MloEntity> Entities { get; set; } = new List<MloEntity>();
        public List<MloRoom> Rooms { get; set; } = new List<MloRoom>();
        public List<MloLightInst> Lights { get; set; } = new List<MloLightInst>();
        public List<MloPortal> Portals { get; set; } = new List<MloPortal>();

        public override void Load(string[] parts)
        {
            //base.Load(parts);
        }

        public int LoadMLO(string[] lines, int i)
        {
            //name, flags, roomcount, portalcount, entitycountHD, loddist1, loddist2, loddist3?
            string[] parts = lines[i].Split(',');
            Name = parts[0].Trim().ToLowerInvariant();
            Flags = int.Parse(parts[1].Trim());
            RoomCount = int.Parse(parts[2].Trim());
            PortalCount = int.Parse(parts[3].Trim());
            EntityCountHD = int.Parse(parts[4].Trim());
            LodDist1 = FloatUtil.Parse(parts[5].Trim());
            LodDist2 = FloatUtil.Parse(parts[6].Trim());
            LodDist3 = FloatUtil.Parse(parts[7].Trim());
            DrawDistance = (LodDist1 > 0) ? LodDist1 : 100;

            bool inmlo = true;
            bool inents = true; //MLO starts with entity list
            bool inrooms = false;
            bool inlightinsts = false;
            bool inportals = false;

            while (inmlo && (i < lines.Length))
            {
                i++;
                string tline = lines[i].Trim();
                tline = tline.Replace("\t", "");

                if (string.IsNullOrEmpty(tline))
                    continue;

                if (tline == "mloend")
                {
                    inmlo = false;
                }
                else if (tline == "mloroomstart")
                {
                    inents = false;
                    inrooms = true;
                    inlightinsts = false;
                    inportals = false;
                }
                else if (tline == "mloportalstart")
                {
                    inents = false;
                    inrooms = false;
                    inlightinsts = false;
                    inportals = true;
                }
                else if (tline == "mlolightinst")
                {
                    inents = false;
                    inrooms = false;
                    inlightinsts = true;
                    inportals = false;
                }
                else if (inents)
                {
                    MloEntity ent = new MloEntity();
                    ent.Load(tline);
                    Entities.Add(ent);
                }
                else if (inrooms)
                {
                    MloRoom room = new MloRoom();
                    i = room.Load(lines, i);
                    Rooms.Add(room);
                }
                else if (inlightinsts)
                {
                    MloLightInst inst = new MloLightInst();
                    inst.Load(tline);
                    Lights.Add(inst);
                }
                else if (inportals)
                {
                    MloPortal portal = new MloPortal();
                    portal.Load(tline);
                    Portals.Add(portal);
                }
            }
            return i;
        }

        public override string ToString()
        {
            return "MLO: " + Name;
        }
    }

    public class MloEntity
    {
        public string Name { get; set; }
        public float PosX { get; set; }
        public float PosY { get; set; }
        public float PosZ { get; set; }
        public float RotX { get; set; }
        public float RotY { get; set; }
        public float RotZ { get; set; }
        public float RotW { get; set; }
        public int LodLevel { get; set; }
        public uint Flags { get; set; }

        public void Load(string line)
        {
            //name, posX, posY, posZ, rotX, rotY, rotZ, rotW, lodLevel, flags
            string[] parts = line.Split(',');
            Name = parts[0].Trim().ToLowerInvariant();
            PosX = FloatUtil.Parse(parts[1].Trim());
            PosY = FloatUtil.Parse(parts[2].Trim());
            PosZ = FloatUtil.Parse(parts[3].Trim());
            RotX = FloatUtil.Parse(parts[4].Trim());
            RotY = FloatUtil.Parse(parts[5].Trim());
            RotZ = FloatUtil.Parse(parts[6].Trim());
            RotW = FloatUtil.Parse(parts[7].Trim());
            LodLevel = int.Parse(parts[8].Trim());
            Flags = uint.Parse(parts[9].Trim());
        }
    }

    public class MloLightInst
    {
        public uint Unk1 { get; set; }
        public uint Unk2 { get; set; }
        public float Unk3 { get; set; }
        public float Unk4 { get; set; }
        public float Unk5 { get; set; }
        public uint Unk6 { get; set; }
        public float Unk7 { get; set; }
        public float Unk8 { get; set; }
        public float Unk9 { get; set; }
        public float Unk10 { get; set; }
        public uint Unk11 { get; set; }
        public uint Unk12 { get; set; }
        public uint Unk13 { get; set; }
        public uint Unk14 { get; set; }
        public uint Unk15 { get; set; }
        public string Name1 { get; set; }
        public string Name2 { get; set; }
        public int Unk17 { get; set; }
        public uint Unk18 { get; set; }
        public float Unk19 { get; set; }
        public uint Unk20 { get; set; }
        public uint Unk21 { get; set; }
        public uint Unk22 { get; set; }
        public uint Unk23 { get; set; }
        public uint Unk24 { get; set; }
        public uint Unk25 { get; set; }
        public uint Unk26 { get; set; }
        public uint Unk27 { get; set; }
        public float Unk28 { get; set; }
        public float Unk29 { get; set; }
        public float Unk30 { get; set; }
        public float Unk31 { get; set; }
        public float Unk32 { get; set; }
        public float Unk33 { get; set; }
        public float Unk34 { get; set; }
        public float Unk35 { get; set; }
        public float Unk36 { get; set; }
        public float Unk37 { get; set; }
        public float Unk38 { get; set; }
        public float Unk39 { get; set; }
        public float Unk40 { get; set; }
        public float Unk41 { get; set; }
        public float Unk42 { get; set; }
        public float Unk43 { get; set; }
        public float Unk44 { get; set; }
        public float Unk45 { get; set; }

        public void Load(string line)
        {
            string[] parts = line.Split(',');
            Unk1 = uint.Parse(parts[0].Trim().ToLowerInvariant());
            Unk2 = uint.Parse(parts[1].Trim());
            Unk3 = FloatUtil.Parse(parts[2].Trim());
            Unk4 = FloatUtil.Parse(parts[3].Trim());
            Unk5 = FloatUtil.Parse(parts[4].Trim());
            Unk6 = uint.Parse(parts[5].Trim());
            Unk7 = FloatUtil.Parse(parts[6].Trim());
            Unk8 = FloatUtil.Parse(parts[7].Trim());
            Unk9 = FloatUtil.Parse(parts[8].Trim());
            Unk10 = FloatUtil.Parse(parts[9].Trim());
            Unk11 = uint.Parse(parts[10].Trim());
            Unk12 = uint.Parse(parts[11].Trim());
            Unk13 = uint.Parse(parts[12].Trim());
            Unk14 = uint.Parse(parts[13].Trim());
            Unk15 = uint.Parse(parts[14].Trim());
            Name1 = parts[15].Trim().Replace("\"", "").ToLowerInvariant();
            Name2 = parts[16].Trim().Replace("\"", "").ToLowerInvariant();
            Unk17 = int.Parse(parts[17].Trim());
            Unk18 = uint.Parse(parts[18].Trim());
            Unk19 = FloatUtil.Parse(parts[19].Trim());
            Unk20 = uint.Parse(parts[20].Trim());
            Unk21 = uint.Parse(parts[21].Trim());
            Unk22 = uint.Parse(parts[22].Trim());
            Unk23 = uint.Parse(parts[23].Trim());
            Unk24 = uint.Parse(parts[24].Trim());
            Unk25 = uint.Parse(parts[25].Trim());
            Unk26 = uint.Parse(parts[26].Trim());
            Unk27 = uint.Parse(parts[27].Trim());
            Unk28 = FloatUtil.Parse(parts[28].Trim());
            Unk29 = FloatUtil.Parse(parts[29].Trim());
            Unk30 = FloatUtil.Parse(parts[30].Trim());
            Unk31 = FloatUtil.Parse(parts[31].Trim());
            Unk32 = FloatUtil.Parse(parts[32].Trim());
            Unk33 = FloatUtil.Parse(parts[33].Trim());
            Unk34 = FloatUtil.Parse(parts[34].Trim());
            Unk35 = FloatUtil.Parse(parts[35].Trim());
            Unk36 = FloatUtil.Parse(parts[36].Trim());
            Unk37 = FloatUtil.Parse(parts[37].Trim());
            Unk38 = FloatUtil.Parse(parts[38].Trim());
            Unk39 = FloatUtil.Parse(parts[39].Trim());
            Unk40 = FloatUtil.Parse(parts[40].Trim());
            Unk41 = FloatUtil.Parse(parts[41].Trim());
            Unk42 = FloatUtil.Parse(parts[42].Trim());
            Unk43 = FloatUtil.Parse(parts[43].Trim());
            Unk44 = FloatUtil.Parse(parts[44].Trim());
            Unk45 = FloatUtil.Parse(parts[45].Trim());
        }
    }

    public class MloRoom
    {
        public string Name { get; set; }
        public int EntityCount { get; set; }
        public int PortalCount { get; set; }
        public float MaxX { get; set; }
        public float MaxY { get; set; }
        public float MaxZ { get; set; }
        public float MinX { get; set; }
        public float MinY { get; set; }
        public float MinZ { get; set; }
        public float Blend { get; set; }
        public uint TimeCycle { get; set; }
        public uint Flags { get; set; }
        public List<int> EntityIDs { get; set; } = new List<int>();

        public int Load(string[] lines, int i)
        {
            string[] parts = lines[i].Split(',');

            //name, entitycount, portalcount, maxX, maxY, maxZ, minX, minY, minZ, blend(float?), timecycle, flags
            Name = parts[0].Trim().ToLowerInvariant();
            EntityCount = int.Parse(parts[1].Trim());
            PortalCount = int.Parse(parts[2].Trim());
            MaxX = FloatUtil.Parse(parts[3].Trim());
            MaxY = FloatUtil.Parse(parts[4].Trim());
            MaxZ = FloatUtil.Parse(parts[5].Trim());
            MinX = FloatUtil.Parse(parts[6].Trim());
            MinY = FloatUtil.Parse(parts[7].Trim());
            MinZ = FloatUtil.Parse(parts[8].Trim());
            Blend = FloatUtil.Parse(parts[9].Trim());
            TimeCycle = uint.Parse(parts[10].Trim()); //0, 2327134064 - hash
            Flags = uint.Parse(parts[11].Trim()); //0, 96

            bool inroom = true;
            while (inroom && (i < lines.Length))
            {
                i++;
                string tline = lines[i].Trim();
                if (tline == "roomend")
                {
                    inroom = false;
                }
                else
                {
                    string[] idstrs = tline.Split(',');
                    //entity indexes... 16 per row (but maybe not all used, depending on entitycount)
                    for (int n = 0; n < idstrs.Length; n++)
                    {
                        string idstr = idstrs[n].Trim();
                        if (string.IsNullOrEmpty(idstr)) continue;
                        int id = int.Parse(idstr);
                        if (id >= 0)
                        {
                            EntityIDs.Add(id);
                        }
                        else break;
                    }
                }
            }
            return i;
        }
    }

    public class MloPortal
    {
        public int RoomFrom { get; set; }
        public int RoomTo { get; set; }
        public float Corner1X { get; set; }
        public float Corner1Y { get; set; }
        public float Corner1Z { get; set; }
        public float Corner2X { get; set; }
        public float Corner2Y { get; set; }
        public float Corner2Z { get; set; }
        public float Corner3X { get; set; }
        public float Corner3Y { get; set; }
        public float Corner3Z { get; set; }
        public float Corner4X { get; set; }
        public float Corner4Y { get; set; }
        public float Corner4Z { get; set; }
        public int Entity1 { get; set; }
        public int Entity2 { get; set; }
        public int Entity3 { get; set; }
        public int Entity4 { get; set; }
        public uint Flags { get; set; }
        public uint Times { get; set; }
        public uint Unk { get; set; }

        public void Load(string line)
        {
            string[] parts = line.Split(',');

            RoomFrom = int.Parse(parts[0].Trim());
            RoomTo = int.Parse(parts[1].Trim());
            Corner1X = FloatUtil.Parse(parts[2].Trim());
            Corner1Y = FloatUtil.Parse(parts[3].Trim());
            Corner1Z = FloatUtil.Parse(parts[4].Trim());
            Corner2X = FloatUtil.Parse(parts[5].Trim());
            Corner2Y = FloatUtil.Parse(parts[6].Trim());
            Corner2Z = FloatUtil.Parse(parts[7].Trim());
            Corner3X = FloatUtil.Parse(parts[8].Trim());
            Corner3Y = FloatUtil.Parse(parts[9].Trim());
            Corner3Z = FloatUtil.Parse(parts[10].Trim());
            Corner4X = FloatUtil.Parse(parts[11].Trim());
            Corner4Y = FloatUtil.Parse(parts[12].Trim());
            Corner4Z = FloatUtil.Parse(parts[13].Trim());
            Entity1 = int.Parse(parts[14].Trim());
            Entity2 = int.Parse(parts[15].Trim());
            Entity3 = int.Parse(parts[16].Trim());
            Entity4 = int.Parse(parts[17].Trim());

            if (parts.Length > 21)
            {
                Flags = 196;
                Times = 1677721;
                Unk = 1;
            }
            else
            {
                Flags = uint.Parse(parts[18].Trim());
                Times = uint.Parse(parts[19].Trim());
                Unk = uint.Parse(parts[20].Trim());
            }
        }
    }


    public class Base2DFX
    {
        public string[] FXParts { get; set; }
        public string ObjectID { get; set; }
        public float PosX { get; set; }
        public float PosY { get; set; }
        public float PosZ { get; set; }
        public int Type { get; set; }



        public virtual void Load(string fxstr)
        {
            FXParts = fxstr.Split(',');
            ObjectID = FXParts[0].Trim().ToLowerInvariant();
            PosX = FloatUtil.Parse(FXParts[1].Trim());
            PosY = FloatUtil.Parse(FXParts[2].Trim());
            PosZ = FloatUtil.Parse(FXParts[3].Trim());
            Type = int.Parse(FXParts[4].Trim());
        }

        public static Base2DFX Create(string fxstr)
        {
            var basefx = new Base2DFX();
            basefx.Load(fxstr);
            bool isbase = false;
            switch (basefx.Type)
            {
                case 1: //particles
                    basefx = new Particle2DFX();
                    break;
                case 14: //ladder
                    basefx = new Ladder2DFX();
                    break;
                case 17: //spawn point
                    basefx = new SpawnPoint2DFX();
                    break;
                case 18: //light shaft
                    basefx = new LightShaft2DFX();
                    break;
                default:
                    isbase = true;
                    break;
            }
            if (!isbase)
            {
                basefx.Load(fxstr);
            }
            return basefx;
        }

        public override string ToString()
        {
            return ObjectID + ": " + Type.ToString();
        }
    }
    public class Particle2DFX : Base2DFX
    {
        public float RotationX { get; set; }
        public float RotationY { get; set; }
        public float RotationZ { get; set; }
        public float RotationW { get; set; }
        public string FXName { get; set; }
        public int FXType { get; set; }
        public int Unk1 { get; set; }
        public float Size { get; set; }
        public float LodDist { get; set; }
        public int Unk2 { get; set; }
        public uint ColourR { get; set; }
        public uint ColourG { get; set; }
        public uint ColourB { get; set; }

        public override void Load(string fxstr)
        {
            base.Load(fxstr);

            RotationX = FloatUtil.Parse(FXParts[5].Trim());
            RotationY = FloatUtil.Parse(FXParts[6].Trim());
            RotationZ = FloatUtil.Parse(FXParts[7].Trim());
            RotationW = FloatUtil.Parse(FXParts[8].Trim());
            FXName = FXParts[9].Trim();
            FXType = int.Parse(FXParts[10].Trim());
            Unk1 = int.Parse(FXParts[11].Trim());
            Size = FloatUtil.Parse(FXParts[12].Trim());
            LodDist = FloatUtil.Parse(FXParts[13].Trim());
            Unk2 = int.Parse(FXParts[14].Trim());
            ColourR = uint.Parse(FXParts[15].Trim());
            ColourG = uint.Parse(FXParts[16].Trim());
            ColourB = uint.Parse(FXParts[17].Trim());


            switch (FXType)
            {
                case 0: //AMB
                case 1: //COL
                case 2: //SHT
                case 3: //BRK
                case 4: //DST
                    break;
                default:
                    break;
            }
        }
    }

    public class Ladder2DFX : Base2DFX
    {
        public float RotationX { get; set; }
        public float RotationY { get; set; }
        public float RotationZ { get; set; }
        public float RotationW { get; set; }
        public float StartX { get; set; }
        public float StartY { get; set; }
        public float StartZ { get; set; }
        public float EndX { get; set; }
        public float EndY { get; set; }
        public float EndZ { get; set; }
        public float DirX { get; set; }
        public float DirY { get; set; }
        public float DirZ { get; set; }
        public int Flags { get; set; }

        public override void Load(string fxstr)
        {
            base.Load(fxstr);

            RotationX = FloatUtil.Parse(FXParts[5].Trim());
            RotationY = FloatUtil.Parse(FXParts[6].Trim());
            RotationZ = FloatUtil.Parse(FXParts[7].Trim());
            RotationW = FloatUtil.Parse(FXParts[8].Trim());
            StartX = FloatUtil.Parse(FXParts[9].Trim());
            StartY = FloatUtil.Parse(FXParts[10].Trim());
            StartZ = FloatUtil.Parse(FXParts[11].Trim());
            EndX = FloatUtil.Parse(FXParts[12].Trim());
            EndY = FloatUtil.Parse(FXParts[13].Trim());
            EndZ = FloatUtil.Parse(FXParts[14].Trim());
            DirX = FloatUtil.Parse(FXParts[15].Trim());
            DirY = FloatUtil.Parse(FXParts[16].Trim());
            DirZ = FloatUtil.Parse(FXParts[17].Trim());
            Flags = int.Parse(FXParts[18].Trim());
        }
    }

    public class SpawnPoint2DFX : Base2DFX
    {
        public float RotationX { get; set; }
        public float RotationY { get; set; }
        public float RotationZ { get; set; }
        public float RotationW { get; set; }
        public uint SpawnType { get; set; }
        public uint PedType { get; set; }
        public uint Flags1 { get; set; }
        public uint Flags2 { get; set; }

        public override void Load(string fxstr)
        {
            base.Load(fxstr);

            RotationX = FloatUtil.Parse(FXParts[5].Trim());
            RotationY = FloatUtil.Parse(FXParts[6].Trim());
            RotationZ = FloatUtil.Parse(FXParts[7].Trim());
            RotationW = FloatUtil.Parse(FXParts[8].Trim());
            SpawnType = uint.Parse(FXParts[9].Trim());
            PedType = uint.Parse(FXParts[10].Trim());
            Flags1 = uint.Parse(FXParts[11].Trim());
            Flags2 = uint.Parse(FXParts[12].Trim());

        }
    }

    public class LightShaft2DFX : Base2DFX
    {
        public float RotationX { get; set; }
        public float RotationY { get; set; }
        public float RotationZ { get; set; }
        public float RotationW { get; set; }
        public float CornerAX { get; set; }
        public float CornerAY { get; set; }
        public float CornerAZ { get; set; }
        public float CornerBX { get; set; }
        public float CornerBY { get; set; }
        public float CornerBZ { get; set; }
        public float CornerCX { get; set; }
        public float CornerCY { get; set; }
        public float CornerCZ { get; set; }
        public float CornerDX { get; set; }
        public float CornerDY { get; set; }
        public float CornerDZ { get; set; }
        public int ShaftType { get; set; }
        public float ShaftLength { get; set; }
        public float Unk1 { get; set; }

        public override void Load(string fxstr)
        {
            base.Load(fxstr);
            RotationX = FloatUtil.Parse(FXParts[5].Trim());
            RotationY = FloatUtil.Parse(FXParts[6].Trim());
            RotationZ = FloatUtil.Parse(FXParts[7].Trim());
            RotationW = FloatUtil.Parse(FXParts[8].Trim());
            CornerAX = FloatUtil.Parse(FXParts[9].Trim());
            CornerAY = FloatUtil.Parse(FXParts[10].Trim());
            CornerAZ = FloatUtil.Parse(FXParts[11].Trim());
            CornerBX = FloatUtil.Parse(FXParts[12].Trim());
            CornerBY = FloatUtil.Parse(FXParts[13].Trim());
            CornerBZ = FloatUtil.Parse(FXParts[14].Trim());
            CornerCX = FloatUtil.Parse(FXParts[15].Trim());
            CornerCY = FloatUtil.Parse(FXParts[16].Trim());
            CornerCZ = FloatUtil.Parse(FXParts[17].Trim());
            CornerDX = FloatUtil.Parse(FXParts[18].Trim());
            CornerDY = FloatUtil.Parse(FXParts[19].Trim());
            CornerDZ = FloatUtil.Parse(FXParts[20].Trim());
            ShaftType = int.Parse(FXParts[21].Trim());
            ShaftLength = FloatUtil.Parse(FXParts[22].Trim());
            Unk1 = FloatUtil.Parse(FXParts[23].Trim());
        }
    }

    public class TextureDependency
    {
        public string Child { get; set; }
        public string Parent { get; set; }

        public void Load(string txdpstr)
        {
            string[] parts;

            if (txdpstr.Contains(","))
                parts = txdpstr.Split(',');
            else
                parts = txdpstr.Split('\t');
      
            Child = parts[0].Trim().ToLowerInvariant();
            Parent = (string.IsNullOrEmpty(parts[1]) && parts.Length > 2) ? parts[2] : parts[1].Trim().Replace("\t", "").ToLowerInvariant();
        }

        public override string ToString()
        {
            return Parent + ": " + Child;
        }
    }
}
