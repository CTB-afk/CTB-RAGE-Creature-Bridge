using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CodeX.Games.FO4.Files
{
    public class FO4File
    {
        public string Path;
        public byte[] Data;
        public FO4Record Root;
        public List<FO4Group> TopGroups = new List<FO4Group>();
        public Dictionary<uint, FO4Record> RecordMap = new Dictionary<uint, FO4Record>();
        public StringsFile StringsFile;

        public FO4File(string path)
        {
            Path = path;
        }

        public void Load(byte[] data)
        {
            Data = data;
            using (var ms = new MemoryStream(data))
            {
                var r = new DataReader(ms);

                while (ms.Position != ms.Length)
                {
                    var record = new FO4Record();
                    record.ReadHeader(r);

                    if (record.TypeStr == "GRUP")
                    {
                        var group = new FO4Group(record, this);
                        group.ReadGroup(r);
                        TopGroups.Add(group);
                        BuildRecordMap(group);
                    }
                    else
                    {
                        record.ReadRecord(r);
                        record.ReadFields(r);
                        Root = record;
                    }

                }

            }


        }

        public byte[] Save()
        {
            return null;
        }



        private void BuildRecordMap(FO4Group g)
        {
            if (g.LabelIsParentID)
            {
                if (RecordMap.TryGetValue(g.Label, out var r))
                {
                    r.AddGroup(g);
                }
                else
                { }
            }

            if (g.Records != null)
            {
                foreach (var r in g.Records)
                {
                    if (r.FormID == 0)
                    { }
                    if (RecordMap.ContainsKey(r.FormID))
                    { }
                    RecordMap[r.FormID] = r;
                }
            }
            if (g.Groups != null)
            {
                foreach (var s in g.Groups)
                {
                    BuildRecordMap(s);
                }
            }
        }

        public FO4Group GetTopGroup(string type)
        {
            var t = BufferUtil.GetStringUint(type);
            foreach (var g in TopGroups)
            {
                if (g.Label == t)
                {
                    return g;
                }
            }
            return null;
        }
        public FO4Record GetRecord(uint formid)
        {
            if (RecordMap.TryGetValue(formid, out var r))
            {
                if (r.Fields == null)
                {
                    using (var ms = new MemoryStream(Data))
                    {
                        var dr = new DataReader(ms);
                        r.ReadFields(dr);
                    }
                }
                return r;
            }
            return null;
        }
        public string GetString(uint id)
        {
            if (StringsFile != null)
            {
                if (StringsFile.Strings.TryGetValue(id, out var r))
                {
                    return r;
                }
            }
            return null;
        }

    }

    public class FO4Record
    {
        public long DataOffset;
        public uint Type;
        public uint Size;
        public FO4RecordFlags Flags;
        public uint FormID;
        public ushort Timestamp;
        public ushort VersionControlInfo;
        public ushort VersionInternal;
        public ushort Unknown1;
        public uint DecompressedSize;
        public List<FO4Field> Fields;
        public List<FO4Group> Groups;
        public string TypeStr => BufferUtil.GetUintString(Type);
        public bool Flag(FO4RecordFlags f)
        {
            return (Flags & f) != 0;
        }

        public void ReadHeader(DataReader r)
        {
            Type = r.ReadUInt32();
            Size = r.ReadUInt32();
        }
        public void ReadRecord(DataReader r)
        {
            Flags = (FO4RecordFlags)r.ReadUInt32();
            FormID = r.ReadUInt32();
            Timestamp = r.ReadUInt16();
            VersionControlInfo = r.ReadUInt16();
            VersionInternal = r.ReadUInt16();
            Unknown1 = r.ReadUInt16();
            DataOffset = r.Position;
            r.Position += Size;
            //ReadFields(r);
        }
        public void ReadFields(DataReader r)
        {
            r.Position = DataOffset;
            byte[] data;
            if (Flag(FO4RecordFlags.Compressed))
            {
                DecompressedSize = r.ReadUInt32();
                var ctyp = r.ReadUInt16();//0x9c78
                var rdata = r.ReadBytes((int)Size - 6);
                data = BufferUtil.Decompress(rdata);
            }
            else
            {
                data = r.ReadBytes((int)Size);
            }

            using (var dms = new MemoryStream(data))
            {
                var dr = new DataReader(dms);
                FO4Field prev = null;
                while (dr.Position != dr.Length)
                {
                    var field = new FO4Field();
                    field.ReadHeader(dr);
                    int size = field.Size;
                    if (prev?.Type == 0x58585858)//"XXXX"
                    {
                        size = BufferUtil.ReadInt(prev.Data, 0);
                    }
                    field.ReadData(dr, size);
                    AddField(field);
                    prev = field;
                }
            }
        }

        public void AddField(FO4Field f)
        {
            if (Fields == null) Fields = new List<FO4Field>();
            Fields.Add(f);
        }
        public void AddGroup(FO4Group g)
        {
            if (Groups == null) Groups = new List<FO4Group>();
            Groups.Add(g);
        }

        public override string ToString()
        {
            return $"{TypeStr} : {Size} : {Flags} : {FormID.ToString("X").PadLeft(8, '0')}";
        }
    }
    [Flags] public enum FO4RecordFlags : uint
    {
        Master = 0x1,
        Unknown02 = 0x2,
        Unknown03 = 0x4,
        Unknown04 = 0x8,
        Unknown05 = 0x10,
        Deleted = 0x20,
        Unknown07 = 0x40,
        Unknown08 = 0x80,
        Unknown09 = 0x100,
        CastShadow = 0x200,
        QuestItem = 0x400,
        Disabled = 0x800,
        Ignored = 0x1000,
        Unknown14 = 0x2000,
        Unknown15 = 0x4000,
        Distant = 0x8000,
        Unknown17 = 0x10000,
        Dangerous = 0x20000,
        Compressed = 0x40000,
        CantWait = 0x80000,
    }

    public class FO4Field
    {
        public uint Type;
        public ushort Size;
        public byte[] Data;
        public string TypeStr => BufferUtil.GetUintString(Type);

        public void ReadHeader(DataReader r)
        {
            Type = r.ReadUInt32();
            Size = r.ReadUInt16();
        }
        public void ReadData(DataReader r, int size)
        {
            Data = r.ReadBytes(size);
        }


        public float GetFloat(int offset = 0)
        {
            if (Data == null) return 0;
            if (Data.Length < offset + 4) return 0;
            return BufferUtil.ReadSingle(Data, offset);
        }
        public uint GetUint(int offset = 0)
        {
            if (Data == null) return 0;
            if (Data.Length < offset + 4) return 0;
            return BufferUtil.ReadUint(Data, offset);
        }
        public ushort GetUshort(int offset = 0)
        {
            if (Data == null) return 0;
            if (Data.Length < offset + 2) return 0;
            return BufferUtil.ReadUshort(Data, offset);
        }
        public byte GetByte(int offset = 0)
        {
            if (Data == null) return 0;
            if (Data.Length < offset + 1) return 0;
            return Data[offset];
        }
        public string GetZString(int offset = 0)
        {
            if (Data == null) return null;
            int oend = offset;
            for (int i = offset; i < Data.Length; i++)
            {
                if (Data[i] == 0)
                {
                    oend = i;
                    break;
                }
            }
            var str = Encoding.ASCII.GetString(Data, offset, oend - offset);
            return str;
        }
        public string GetString4BLen(int offset = 0)
        {
            if (Data == null) return null;
            if (Data.Length < 4) return null;
            var length = (int)BufferUtil.ReadUint(Data, offset);
            if (Data.Length < offset + 4 + length) return null;
            var str = Encoding.ASCII.GetString(Data, offset + 4, length);
            return str;
        }
        public T GetStruct<T>(int offset = 0) where T : unmanaged
        {
            if (Data == null) return default(T);
            if (Data.Length < offset + System.Runtime.InteropServices.Marshal.SizeOf<T>()) return default(T);
            return BufferUtil.ReadStruct<T>(Data, offset);
        }



        public override string ToString()
        {
            return $"{TypeStr} : {Size}";
        }
    }

    public class FO4Group
    {
        public FO4File File;
        public uint Type;
        public uint Size;
        public uint Label;
        public FO4GroupType GroupType;
        public ushort Timestamp;
        public ushort VersionControlInfo;
        public uint Unknown1;
        public List<FO4Record> Records;
        public List<FO4Group> Groups;
        public string TypeStr => BufferUtil.GetUintString(Type);
        public string LabelStr
        {
            get
            {
                switch (GroupType)
                {
                    case FO4GroupType.Top: return BufferUtil.GetUintString(Label);
                    case FO4GroupType.InteriorCell:
                    case FO4GroupType.InteriorCellSub: return Label.ToString();
                    case FO4GroupType.ExteriorCell:
                    case FO4GroupType.ExteriorCellSub: return $"{(short)((Label >> 16) & 0xFFFF)}, {(short)(Label & 0xFFFF)}";
                    default: return Label.ToString("X").PadLeft(8, '0');
                }
            }
        }
        public bool LabelIsParentID
        {
            get
            {
                switch (GroupType)
                {
                    case FO4GroupType.Top:
                    case FO4GroupType.InteriorCell:
                    case FO4GroupType.InteriorCellSub:
                    case FO4GroupType.ExteriorCell:
                    case FO4GroupType.ExteriorCellSub:
                        return false;
                    default: 
                        return true;
                }
            }
        }

        public FO4Group(FO4Record r, FO4File f)
        {
            File = f;
            Type = r.Type;
            Size = r.Size;
        }
        public void ReadGroup(DataReader r)
        {
            Label = r.ReadUInt32();
            GroupType = (FO4GroupType)r.ReadUInt32();
            Timestamp = r.ReadUInt16();
            VersionControlInfo = r.ReadUInt16();
            Unknown1 = r.ReadUInt32();
            Records = new List<FO4Record>();

            var end = r.Position + Size - 24;
            while (r.Position != end)
            {
                var record = new FO4Record();
                record.ReadHeader(r);

                if (record.TypeStr == "GRUP")
                {
                    var group = new FO4Group(record, File);
                    group.ReadGroup(r);
                    AddGroup(group);
                }
                else
                {
                    record.ReadRecord(r);
                    //record.DataOffset = r.Position;
                    //r.Position += record.Size;
                    //record.ReadFields(r);//TODO: load on demand
                    AddRecord(record);
                }

            }

        }

        public void AddRecord(FO4Record r)
        {
            if (Records == null) Records = new List<FO4Record>();
            Records.Add(r);
        }
        public void AddGroup(FO4Group g)
        {
            if (Groups == null) Groups = new List<FO4Group>();
            Groups.Add(g);
        }


        public FO4Record[] GetLoadedRecords()
        {
            if (Records == null) return null;
            var arr = new FO4Record[Records.Count];
            for (int i = 0; i < Records.Count; i++)
            {
                var record = Records[i];
                arr[i] = File.GetRecord(record.FormID);
            }
            return arr;
        }


        public override string ToString()
        {
            return $"{TypeStr} : {GroupType} : {LabelStr}";
        }

    }
    public enum FO4GroupType : uint
    {
        Top = 0,
        World = 1,
        InteriorCell = 2,
        InteriorCellSub = 3,
        ExteriorCell = 4,
        ExteriorCellSub = 5,
        Cell = 6,
        Topic = 7,
        CellPersistent = 8,
        CellTemporary = 9,
        CellDistant = 10,
    }










}
