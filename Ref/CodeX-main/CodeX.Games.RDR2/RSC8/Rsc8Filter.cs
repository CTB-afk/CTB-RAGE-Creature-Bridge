using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CodeX.Games.RDR2.RSC8
{
    public class Rsc8FrameFilterDictionary : Rsc8FileBase, MetaNode
    {
        public override ulong BlockLength => 0x40;

        public uint Unknown_10h { get; set; } // 0x00000000
        public uint Unknown_14h { get; set; } // 0x00000000
        public uint Unknown_18h { get; set; } = 1; // 0x00000001
        public uint Unknown_1Ch { get; set; } // 0x00000000
        public Rsc8Arr<JenkHash> FilterNameHashes { get; set; }
        public Rsc8PtrArr<Rsc8FrameFilterMultiWeight> Filters { get; set; }
        //[Western:] There are muliple types of Rsc8FrameFilter, but the multiweight type is only found in yfd.
        // Since CodeX does not seem to support abstract Rsc8 blocks, the filters are explictly defined as MultiWeight.
        //[dexy:] abstract blocks are supported, see eg Rsc8Bounds (TODO: maybe change this code to work the same way if it's actually needed)
        //TODO: refactor Rsc8 Dictionary code to match Rsc8TextureDictionary etc, and remove Sort etc calls from Write methods
        //TODO: change VFT type fields to ulong instead of uints

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            Unknown_10h = reader.ReadUInt32();
            Unknown_14h = reader.ReadUInt32();
            Unknown_18h = reader.ReadUInt32();
            Unknown_1Ch = reader.ReadUInt32();
            FilterNameHashes = reader.ReadArr<JenkHash>();
            Filters = reader.ReadPtrArr<Rsc8FrameFilterMultiWeight>();
        } 

        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt32(Unknown_10h);
            writer.WriteUInt32(Unknown_14h);
            writer.WriteUInt32(Unknown_18h);
            writer.WriteUInt32(Unknown_1Ch);
            ConstructHashList();
            Sort();
            writer.WriteArr(FilterNameHashes);
            writer.WritePtrArr(Filters);
        }

        public void ConstructHashList()
        {
            List<JenkHash> hashes = new List<JenkHash>();

            foreach (var filter in Filters.Items)
            {
                string name = filter.Name.Value;

                name = name.Remove(0, 6);

                name = name.Remove(name.Length - 4, 4);

                hashes.Add(new JenkHash(name));
            }

            FilterNameHashes = new(hashes.ToArray());
        }

        public void Sort()
        {
            List<KeyValuePair<JenkHash, Rsc8FrameFilterMultiWeight>> list = new List<KeyValuePair<JenkHash, Rsc8FrameFilterMultiWeight>>();

            for (int i = 0; i < FilterNameHashes.Count; i++) 
            {
                list.Add(new KeyValuePair<JenkHash, Rsc8FrameFilterMultiWeight>(FilterNameHashes.Items[i], Filters.Items[i]));
            }

            list.Sort((x, y) => x.Key.Hash.CompareTo(y.Key.Hash));

            Dictionary<JenkHash, Rsc8FrameFilterMultiWeight> sortedList = new Dictionary<JenkHash, Rsc8FrameFilterMultiWeight>();

            foreach (var item in list)
            {
                sortedList.Add(item.Key, item.Value);
            }

            FilterNameHashes = new(sortedList.Keys.ToArray());
            Filters = new(sortedList.Values.ToArray());
        }

        public void Read(MetaNodeReader reader)
        {
            Filters = new(reader.ReadNodeArray<Rsc8FrameFilterMultiWeight>("WeightFilters"));
        }

        public void Write(MetaNodeWriter writer)
        {
            writer.WriteNodeArray("WeightFilters", Filters.Items);
        }
    }

    public enum Rsc8FrameFilterType : uint
    {
        MultiWeight = 14
    }

    public class Rsc8FrameFilterMultiWeight : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x40;

        //Base
        public uint Unknown_00h { get; set; } // 0x00000000; Used to be VFT in GTA V
        public uint Unknown_04h { get; set; } // 0x00000000
        public uint RefCount { get; set; } = 1; // 0x00000001
        public uint Signature { get; set; }
        public Rsc8FrameFilterType Type { get; set; } = Rsc8FrameFilterType.MultiWeight;
        public uint Unknown_14h { get; set; } // 0x00000000

        //MultiWeight
        public Rsc8StrA Name { get; set; }
        public Rsc8Lst<Rsc8FrameFilterTrackIdIndex> Entries { get; set; }
        public ulong Unknown_38h { get; set; } // 0

        public override void Read(Rsc8DataReader reader)
        {
            //Base
            Unknown_00h = reader.ReadUInt32();
            Unknown_04h = reader.ReadUInt32();
            RefCount =  reader.ReadUInt32();
            Signature = reader.ReadUInt32();
            Type = (Rsc8FrameFilterType)reader.ReadUInt32();
            Unknown_14h = reader.ReadUInt32();

            //MultiWeight
            Name = reader.ReadStrA();
            Entries = reader.ReadLst<Rsc8FrameFilterTrackIdIndex>();
            Unknown_38h = reader.ReadUInt64();
        }

        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt32(Unknown_00h);
            writer.WriteUInt32(Unknown_04h);
            writer.WriteUInt32(RefCount);
            writer.WriteUInt32(Signature); // Left at zero as it is unknown how it is calculated for RDR2.
            writer.WriteUInt32((uint)Type);
            writer.WriteUInt32(Unknown_14h);
            writer.WriteStrA(Name);
            //Sort(); //The sorting pattern is not true in some files
            writer.WriteLst(Entries);
            writer.WriteUInt64(Unknown_38h);
        }

        public void Sort()
        {
            if (Entries.Items == null)
            {
                return;
            }

            Array.Sort(Entries.Items, (x, y) => ((uint)(x.BoneId | (x.Track << 16))).CompareTo((uint)(y.BoneId | (y.Track << 16))));
        }

        public void Read(MetaNodeReader reader)
        {
            Name = new(reader.ReadString("Name"));
            Entries = new(reader.ReadNodeArray<Rsc8FrameFilterTrackIdIndex>("Entries"));
        }

        public void Write(MetaNodeWriter writer)
        {
            writer.WriteString("Name", Name.Value);
            writer.WriteNodeArray("Entries", Entries.Items);
        }
    }

    public class Rsc8FrameFilterTrackIdIndex : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x28;

        public byte Unknown_00h { get; set; }
        public byte Track { get; set; } // rage::crTrack
        public ushort BoneId { get; set; } // rage::crId
        public float WeightValue { get; set; }
        public Rsc8StrA Unknown_08h { get; set; }
        public float Unknown_18h { get; set; } // 0
        public float Unknown_1Ch { get; set; } // 0
        public float Unknown_20h { get; set; } // 0
        public float Unknown_24h { get; set; } // 0

        public override void Read(Rsc8DataReader reader)
        {
            Unknown_00h = reader.ReadByte();
            Track = reader.ReadByte();
            BoneId = reader.ReadUInt16();
            WeightValue = reader.ReadSingle();
            Unknown_08h = reader.ReadStrA();
            Unknown_18h = reader.ReadSingle();
            Unknown_1Ch = reader.ReadSingle();
            Unknown_20h = reader.ReadSingle();
            Unknown_24h = reader.ReadSingle();
        }

        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteByte(Unknown_00h);
            writer.WriteByte(Track);
            writer.WriteUInt16(BoneId);
            writer.WriteSingle(WeightValue);
            writer.WriteStrA(Unknown_08h);
            writer.WriteSingle(Unknown_18h);
            writer.WriteSingle(Unknown_1Ch);
            writer.WriteSingle(Unknown_20h);
            writer.WriteSingle(Unknown_24h);
        }

        public void Read(MetaNodeReader reader)
        {
            Unknown_00h = reader.ReadByte("Unknown00");
            Track = reader.ReadByte("Track");
            BoneId = reader.ReadUInt16("BoneId");
            WeightValue = reader.ReadSingle("Weight");
            Unknown_08h = new(reader.ReadString("Unknown08"));
        }

        public void Write(MetaNodeWriter writer)
        {
            writer.WriteByte("Unknown00", Unknown_00h);
            writer.WriteByte("Track", Track);
            writer.WriteUInt16("BoneId", BoneId);
            writer.WriteSingle("Weight", WeightValue);

            if (Unknown_08h.Value != null)
            {
                writer.WriteString("Unknown08", Unknown_08h.Value);
            }
        }
    }
}
