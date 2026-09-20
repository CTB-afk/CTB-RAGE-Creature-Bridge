﻿using CodeX.Core.Utilities;
using CodeX.Games.FO3.BSA3;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace CodeX.Games.FO3.Files
{
    public class FO3File
    {
        public string Path;
        public byte[] Data;
        public FO3Record Root;
        public List<FO3Group> TopGroups = new List<FO3Group>();
        public Dictionary<uint, FO3Record> RecordMap = new Dictionary<uint, FO3Record>();

        public FO3File(string path)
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
                    var record = new FO3Record();
                    record.ReadHeader(r);

                    //Debug.WriteLine(record.TypeStr);

                    if (record.TypeStr == "GRUP")
                    {
                        var group = new FO3Group(record, this);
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


        private void BuildRecordMap(FO3Group g)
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

        public FO3Group GetTopGroup(string type)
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
        public FO3Record GetRecord(uint formid)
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

    }


    public class FO3Record
    {
        public long DataOffset;
        public uint Type;
        public uint Size;
        public FO3RecordFlags Flags;
        public uint FormID;
        public uint Unknown;
        public uint VersionInfo;
        public uint DecompressedSize;
        public List<FO3Field> Fields;
        public List<FO3Group> Groups;
        public string TypeStr => BufferUtil.GetUintString(Type);
        public bool Flag(FO3RecordFlags f)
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
            Flags = (FO3RecordFlags)r.ReadUInt32();
            FormID = r.ReadUInt32();
            Unknown = r.ReadUInt32();
            VersionInfo = r.ReadUInt32();

            DataOffset = r.Position;
            r.Position += Size;
            //ReadFields(r);
        }
        public void ReadFields(DataReader r)
        {
            r.Position = DataOffset;
            byte[] data;
            if (Flag(FO3RecordFlags.Compressed))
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
                FO3Field prev = null;
                while (dr.Position != dr.Length)
                {
                    var field = new FO3Field();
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

        public void AddField(FO3Field f)
        {
            if (Fields == null) Fields = new List<FO3Field>();
            Fields.Add(f);
        }
        public void AddGroup(FO3Group g)
        {
            if (Groups == null) Groups = new List<FO3Group>();
            Groups.Add(g);
        }

        public override string ToString()
        {
            return $"{TypeStr} : {Size} : {Flags} : {FormID.ToString("X").PadLeft(8, '0')}";
        }
    }
    [Flags] public enum FO3RecordFlags : uint
    {
        Master = 0x1,
        Deleted = 0x20,
        CastShadow = 0x200,
        QuestItem = 0x400,
        Disabled = 0x800,
        Ignored = 0x1000,
        Distant = 0x8000,
        Dangerous = 0x20000,
        Compressed = 0x40000,
        CantWait = 0x80000,
    }

    public class FO3Field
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
        public short GetShort(int offset = 0)
        {
            if (Data == null) return 0;
            if (Data.Length < offset + 2) return 0;
            return BufferUtil.ReadShort(Data, offset);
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

    public class FO3Group
    {
        public FO3File File;
        public uint Type;
        public uint Size;
        public uint Label;
        public FO3GroupType GroupType;
        public uint Unknown;
        public uint VersionInfo;
        public List<FO3Record> Records;
        public List<FO3Group> Groups;
        public string TypeStr => BufferUtil.GetUintString(Type);
        public string LabelStr
        {
            get
            {
                switch (GroupType)
                {
                    case FO3GroupType.Top: return BufferUtil.GetUintString(Label);
                    case FO3GroupType.InteriorCell:
                    case FO3GroupType.InteriorCellSub: return Label.ToString();
                    case FO3GroupType.ExteriorCell:
                    case FO3GroupType.ExteriorCellSub: return $"{(short)(Label & 0xFFFF)}, {(short)((Label >> 16) & 0xFFFF)}";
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
                    case FO3GroupType.Top:
                    case FO3GroupType.InteriorCell:
                    case FO3GroupType.InteriorCellSub:
                    case FO3GroupType.ExteriorCell:
                    case FO3GroupType.ExteriorCellSub:
                        return false;
                    default: 
                        return true;
                }
            }
        }

        public FO3Group(FO3Record r, FO3File f)
        {
            File = f;
            Type = r.Type;
            Size = r.Size;
        }
        public void ReadGroup(DataReader r)
        {
            Label = r.ReadUInt32();
            GroupType = (FO3GroupType)r.ReadUInt32();
            Unknown = r.ReadUInt32();
            VersionInfo = r.ReadUInt32();
            Records = new List<FO3Record>();

            var end = r.Position + Size - 24;
            while (r.Position != end)
            {
                var record = new FO3Record();
                record.ReadHeader(r);

                if (record.TypeStr == "GRUP")
                {
                    var group = new FO3Group(record, File);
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

        public void AddRecord(FO3Record r)
        {
            if (Records == null) Records = new List<FO3Record>();
            Records.Add(r);
        }
        public void AddGroup(FO3Group g)
        {
            if (Groups == null) Groups = new List<FO3Group>();
            Groups.Add(g);
        }


        public FO3Record[] GetLoadedRecords()
        {
            if (Records == null) return null;
            var arr = new FO3Record[Records.Count];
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
    public enum FO3GroupType : uint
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
