using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

//ported from:
// https://github.com/niftools/niflib
// https://github.com/ousnius/nifly
// https://github.com/Elvyria/nifhacks

namespace CodeX.Core.Formats.Nif
{
    public class NiFile : PiecePack
    {
        public NiHeader Header;
        public NiFooter Footer;
        public NiObject[] Blocks;
        public NiObject[] Roots;
        public byte[] ExtraData;


        public NiFile(GameArchiveFileInfo file) : base(file)
        {
        }

        public override void Load(byte[] data)
        {
            using (var ms = new MemoryStream(data))
            {
                var r = new NifReader(ms, this);
                Read(r);
            }
        }
        public override byte[] Save()
        {
            return null;
        }


        private void Read(NifReader r)
        {
            Header = new NiHeader(r);

            if (Header.IsValid == false)
            { return; }

            var version = Header.Version;
            var objlist = new List<NiObject>();
            var objmap = new Dictionary<uint, NiObject>();
            uint i = 0;
            var startpos = r.Position;
            var nextpos = startpos;
            while (true)
            {

                if (version >= NiFileVersion.V20_3_0_3)// Check if the size information matches in version 20.3 and greater
                {
                    if (nextpos != r.Position)
                    {
                        r.Position = nextpos;
                    }
                    nextpos += Header.GetBlockSize(i);
                }
                if (r.Position == r.Length) throw new Exception("Unexpected end of file!");

                var objpos = r.Position;
                var objtype = "";
                var objsize = 0u;
                var checkval = 0u;
                if (version >= NiFileVersion.V5_0_0_1)
                {
                    if (version <= NiFileVersion.V10_1_0_106)
                    {
                        checkval = r.ReadUInt32();
                        if (checkval != 0)
                        {
                            if (version <= NiFileVersion.V10_1_0_0)
                            {
                                if (checkval > 0x100)
                                { }
                            }
                            else
                            {
                                throw new Exception("Unexpected data found instead of start block value!");
                            }
                        }
                    }
                    objtype = Header.GetBlockType(i);
                    objsize = Header.GetBlockSize(i);
                }
                else
                {
                    objtype = r.ReadString4bLen();
                    if (objtype == null) throw new Exception("Unable to read object type!");
                    if ((objtype.Length < 6) || (objtype.Length > 30)) throw new Exception("Error reading object type!");
                }
                if (version < NiFileVersion.V3_3_0_13)
                {
                    if (objtype == "Top Level Object") continue;
                    if (objtype == "End Of File") break;
                }

                var obj = NiObject.Create(objtype, objsize);
                if (obj == null) throw new Exception("Unable to create object of type " + objtype);

                var index = i;
                if (version < NiFileVersion.V3_3_0_13)
                {
                    index = r.ReadUInt32();
                }

                obj.File = this;
                obj.BlockID = i;
                obj.Read(r);

                objlist.Add(obj);
                objmap[index] = obj;

                if (version >= NiFileVersion.V20_3_0_3)
                {
                    var calcsize = r.Position - objpos;
                    if (calcsize != objsize)
                    { } //probably a problem, but continue reading anyway
                }

                if (version >= NiFileVersion.V3_3_0_13)
                {
                    i++;
                    if (i >= Header.NumBlocks) break;
                }

                if (obj is NiUnknown)
                { var x = objtype; }
            }

            Blocks = objlist.ToArray();

            if (r.Position >= r.Length)
            { }

            Footer = new NiFooter(r);

            if (Footer.Roots != null)
            {
                Roots = new NiObject[Footer.Roots.Length];
                for (var n = 0; n < Roots.Length; n++)
                {
                    Roots[n] = Blocks[Footer.Roots[n]];
                }
            }
            else if (Blocks.Length > 0)
            {
                Roots = new[] { Blocks[0] };
            }

            r.ResolvePtrs(objmap);


            if (r.Position != r.Length)
            {
                ExtraData = r.ReadBytes((int)(r.Length - r.Position));
            }

            BuildPieces();
        }


        private void BuildPieces()
        {
            if (Roots == null) return;

            var fname = Path.GetFileName(FileInfo?.Path ?? "");
            Pieces = new Dictionary<JenkHash, Piece>();
            for (var i = 0; i < Roots.Length; i++)
            {
                var obj = Roots[i];
                var objn = obj as NiObjectNET;
                var piece = new NiPiece(obj);
                var name = objn?.name ?? fname + i.ToString();
                var hash = JenkHash.GenHash(name);
                JenkIndex.Ensure(name, "NIF");
                Pieces[hash] = piece;
                if (Piece == null) Piece = piece;
            }

        }


    }


    public enum NiFileVersion : uint
    {
        V2_3 = 0x02030000,
        V3_0 = 0x03000000,
        V3_03 = 0x03000300,
        V3_1 = 0x03010000,
        V3_3_0_13 = 0x0303000D,
        V4_0_0_0 = 0x04000000,
        V4_0_0_2 = 0x04000002,
        V4_1_0_1 = 0x04010001,
        V4_1_0_12 = 0x0401000C,
        V4_2_0_2 = 0x04020002,
        V4_2_1_0 = 0x04020100,
        V4_2_2_0 = 0x04020200,
        V5_0_0_1 = 0x05000001,
        V5_0_0_6 = 0x05000006,
        V10_0_0_0 = 0x0A000000,
        V10_0_1_0 = 0x0A000100,
        V10_0_1_2 = 0x0A000102,
        V10_0_1_3 = 0x0A000103,
        V10_0_1_8 = 0x0A000108,
        V10_1_0_0 = 0x0A010000,
        V10_1_0_101 = 0x0A010065,
        V10_1_0_103 = 0x0A010067,
        V10_1_0_104 = 0x0A010068,
        V10_1_0_106 = 0x0A01006A,
        V10_1_0_108 = 0x0A01006C,
        V10_1_0_109 = 0x0A01006D,
        V10_1_0_112 = 0x0A010070,
        V10_1_0_114 = 0x0A010072,
        V10_2_0_0 = 0x0A020000,
        V10_2_0_1 = 0x0A020001,
        V10_3_0_1 = 0x0A030001,
        V10_4_0_1 = 0x0A040001,
        V20_0_0_3 = 0x14000003,
        V20_0_0_4 = 0x14000004,
        V20_0_0_5 = 0x14000005,
        V20_1_0_1 = 0x14010001,
        V20_1_0_2 = 0x14010002,
        V20_1_0_3 = 0x14010003,
        V20_2_0_5 = 0x14020005,
        V20_2_0_7 = 0x14020007,
        V20_2_0_8 = 0x14020008,
        V20_3_0_1 = 0x14030001,
        V20_3_0_2 = 0x14030002,
        V20_3_0_3 = 0x14030003,
        V20_3_0_6 = 0x14030006,
        V20_3_0_9 = 0x14030009,
        V20_5_0_0 = 0x14050000,
        V20_6_0_0 = 0x14060000,
        V20_6_5_0 = 0x14060500,
        V30_0_0_2 = 0x1E000002,
        V30_1_0_3 = 0x1E010003,
        UNKNOWN = 0xFFFFFFFF,
    }
    public enum NiEndianness : byte
    {
        BigEndian = 0,
        LittleEndian = 1,
    }


    public class NiHeader
    {
        public string VersionStr;
        public NiFileVersion Version;
        public string Copyright1;
        public string Copyright2;
        public string Copyright3;
        public NiEndianness Endianness;
        public uint UserVersion;
        public uint UserVersion2;
        public uint NumBlocks;
        public uint Unknown0;
        public uint Unknown1;
        public string Creator;
        public string ExportInfo1;
        public string ExportInfo2;
        public string ExportInfo3;
        public ushort NumBlockTypes;
        public string[] BlockTypes;
        public ushort[] BlockTypeIndices;
        public uint[] BlockSizes;
        public uint NumStrings;
        public uint MaxStringLen;
        public string[] Strings;
        public uint NumGroups;
        public uint[] GroupSizes;
        public bool IsValid;
        public bool IsNDS;
        public bool IsGamebryo;
        public bool IsNetImmerse;
        public uint Unknown2;

        public NiHeader(NifReader r)
        {
            r.Header = this;
            VersionStr = r.ReadLine();
            IsNDS = VersionStr?.StartsWith("NDSNIF....@....@....") ?? false;
            IsGamebryo = VersionStr?.StartsWith("Gamebryo File Format") ?? false;
            IsNetImmerse = VersionStr?.StartsWith("NetImmerse File Format") ?? false;
            if (!(IsNDS || IsGamebryo || IsNetImmerse))
            { return; }

            var ver = NiFileVersion.UNKNOWN;
            int vidx = VersionStr.IndexOf(", Version ");
            if (vidx > 0)
            {
                var verstr = VersionStr.Substring(vidx + 10);
                var matches = System.Text.RegularExpressions.Regex.Matches(verstr, "25[0-5]|2[0-4][0-9]|1[0-9][0-9]|[1-9]?[0-9]");
                var m = new byte[4];
                for (int i = 0; i < 4; i++)
                {
                    var match = (i < matches.Count) ? matches[i] : null;
                    if (match == null)
                    { break; }
                    if (!byte.TryParse(match.Value, out m[i]))
                    { break; }
                }
                ver = (NiFileVersion)(((uint)m[0] << 24) + ((uint)m[1] << 16) + ((uint)m[2] << 8) + m[3]);
            }


            Version = ver;
            if (Version <= (NiFileVersion)0x03010000)
            {
                Copyright1 = r.ReadLine();
                Copyright2 = r.ReadLine();
                Copyright3 = r.ReadLine();
            }
            if (Version >= (NiFileVersion)0x0303000D)
            {
                Version = (NiFileVersion)r.ReadUInt32();
                if (Version != ver)
                { }
            }
            if (Version >= (NiFileVersion)0x14000004)
            {
                Endianness = (NiEndianness)r.ReadByte();
            }
            if (Version >= (NiFileVersion)0x0A010000)
            {
                UserVersion = r.ReadUInt32();
            }
            if (Version >= (NiFileVersion)0x0303000D)
            {
                NumBlocks = r.ReadUInt32();
            }
            if (Version >= (NiFileVersion)0x0A010000)
            {
                if (((UserVersion >= 10) || ((UserVersion == 1) && (Version != (NiFileVersion)0x0A020000))))
                {
                    UserVersion2 = r.ReadUInt32();
                }
            }
            if (Version >= (NiFileVersion)0x1E000002)
            {
                Unknown0 = r.ReadUInt32();
            }
            if ((Version >= (NiFileVersion)0x0A000102) && (Version <= (NiFileVersion)0x0A000102))
            {
                if (Version <= (NiFileVersion)0x0A000102)
                {
                    Unknown1 = r.ReadUInt32();
                }
                Creator = r.ReadString1bLen();
                ExportInfo1 = r.ReadString1bLen();
                ExportInfo2 = r.ReadString1bLen();
            }
            if (Version >= (NiFileVersion)0x0A010000)
            {
                if (((UserVersion >= 10) || ((UserVersion == 1) && (Version != (NiFileVersion)0x0A020000))))
                {
                    if (Version <= (NiFileVersion)0x0A000102)
                    {
                        Unknown1 = r.ReadUInt32();
                    }
                    Creator = r.ReadString1bLen();

                    if (UserVersion2 > 130)
                    {
                        Unknown2 = r.ReadUInt32();
                    }

                    ExportInfo1 = r.ReadString1bLen();
                    ExportInfo2 = r.ReadString1bLen();

                    if (UserVersion2 == 130)
                    {
                        ExportInfo3 = r.ReadString1bLen();
                    }
                }
            }

            r.Endianess = (Endianness == NiEndianness.BigEndian) ? DataEndianess.BigEndian : DataEndianess.LittleEndian;

            if (Version >= (NiFileVersion)0x0A000100)
            {
                NumBlockTypes = r.ReadUInt16();
                BlockTypes = r.ReadString4bArr(NumBlockTypes);
                BlockTypeIndices = r.ReadUshorts(NumBlocks);
            }
            if (Version >= (NiFileVersion)0x14020007)
            {
                BlockSizes = r.ReadUints(NumBlocks);
            }
            if (Version >= (NiFileVersion)0x14010003)
            {
                NumStrings = r.ReadUInt32();
                MaxStringLen = r.ReadUInt32();
                Strings = r.ReadString4bArr(NumStrings);
            }
            if (Version >= (NiFileVersion)0x0A000100)
            {
                NumGroups = r.ReadUInt32();
                GroupSizes = r.ReadUints(NumGroups);
            }

            r.Version = Version;
            r.UserVersion = UserVersion;
            r.UserVersion2 = UserVersion2;
            IsValid = true;

            switch (VersionStr)//(used by oblivion)
            {
                case "NetImmerse File Format, Version 3.3.0.13":
                case "NetImmerse File Format, Version 4.0.0.2":
                case "NetImmerse File Format, Version 4.2.1.0":
                case "NetImmerse File Format, Version 10.0.1.0":
                case "NetImmerse File Format, Version 10.0.1.2":
                case "Gamebryo File Format, Version 10.1.0.101":
                case "Gamebryo File Format, Version 10.1.0.106":
                case "Gamebryo File Format, Version 10.2.0.0":
                case "Gamebryo File Format, Version 20.0.0.4":
                case "Gamebryo File Format, Version 20.0.0.5":
                    break;
                default:
                    break;
            }
            switch (VersionStr)//(used by skyrim SE)
            {
                case "Gamebryo File Format, Version 20.2.0.7":
                    break;
                default:
                    break;
            }

        }



            public string GetString(uint i)
        {
            if (Strings == null) return null;
            if (Strings.Length <= i) return null;
            return Strings[i];
        }
        public string GetBlockType(uint i)
        {
            if (BlockTypeIndices == null) return null;
            if (BlockTypes == null) return null;
            if (i < 0) return null;
            if (i >= BlockTypeIndices.Length) return null;
            var typind = BlockTypeIndices[i];
            if (typind < 0) return null;
            if (typind >= BlockTypes.Length) return null;
            return BlockTypes[typind];
        }
        public uint GetBlockSize(uint i)
        {
            if (BlockSizes == null) return 0;
            if (i < 0) return 0;
            if (i >= BlockSizes.Length) return 0;
            return BlockSizes[i];
        }


        public override string ToString()
        {
            return VersionStr;
        }
    }
    public class NiFooter
    {
        public uint NumRoots;
        public uint[] Roots;

        public NiFooter(NifReader r)
        {
            if (r.Version >= NiFileVersion.V3_3_0_13)
            {
                NumRoots = r.ReadUInt32();
                Roots = r.ReadUints(NumRoots);
            }
        }

    }




}
