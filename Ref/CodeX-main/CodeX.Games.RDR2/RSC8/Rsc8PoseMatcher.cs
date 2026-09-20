using CodeX.Core.Utilities;
using System.Numerics;
using System.Collections.Generic;
using System.Linq;
using System;
using CodeX.Core.Numerics;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.RDR2.RSC8
{
    [TC(typeof(EXP))] public class Rsc8PoseMatcherDictionary : Rsc8FileBase, MetaNode
    {
        public override ulong BlockLength => 0x70;

        public ulong Unknown_00h { get; set; } // 0x0000000000000000
        public ulong Unknown_08h { get; set; } // 0x0000000000000000
        public ulong Unknown_10h { get; set; } // 0x0000000000000000
        public ulong Unknown_18h { get; set; } // 0x0000000000000000
        public ulong Unknown_20h { get; set; } // 0x0000000000000000
        public Rsc8StrA Name { get; set; }
        public Rsc8PtrArr<Rsc8PoseMatcherEntry> PoseMatcherMap { get; set; }
        public uint PoseMatcherMapCount { get; set; }
        public uint Unknown_4Ch { get; set; } = 0x1000000; //Flags? Seems to be always set to 0x1000000 (16777216)
        public ulong Unknown_50h { get; set; } // 0x0000000000000000
        public JenkHash NameHash { get; set; }
        public uint Unknown_5Ch { get; set; } // 0x00000000

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);

            Unknown_00h = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            Unknown_10h = reader.ReadUInt64();
            Unknown_18h = reader.ReadUInt64();
            Unknown_20h = reader.ReadUInt64();
            Name = reader.ReadStrA();
            PoseMatcherMap = reader.ReadPtrArr<Rsc8PoseMatcherEntry>();
            PoseMatcherMapCount = reader.ReadUInt32();
            Unknown_4Ch = reader.ReadUInt32();
            Unknown_50h = reader.ReadUInt64();
            NameHash = reader.ReadUInt32();
            Unknown_5Ch = reader.ReadUInt32();
        }

        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);

            writer.WriteUInt64(Unknown_00h);
            writer.WriteUInt64(Unknown_08h);
            writer.WriteUInt64(Unknown_10h);
            writer.WriteUInt64(Unknown_18h);
            writer.WriteUInt64(Unknown_20h);
            writer.WriteStrA(Name);
            writer.WritePtrArr(PoseMatcherMap);
            writer.WriteUInt32(PoseMatcherMapCount);
            writer.WriteUInt32(Unknown_4Ch);
            writer.WriteUInt64(Unknown_50h);
            writer.WriteUInt32(NameHash);
            writer.WriteUInt32(Unknown_5Ch);
        }

        public void Read(MetaNodeReader reader)
        {
            Name = new(reader.ReadString("Name"));
            BuildPoseMatcherMap(reader.ReadNodeArray<Rsc8PoseMatcherEntry>("PoseMatchers"));
        }

        public void Write(MetaNodeWriter writer)
        {
            writer.WriteString("Name", Name.Value);
            writer.WriteNodeArray("PoseMatchers", Rsc8DataMap.Flatten(PoseMatcherMap.Items, e => e).ToArray());

            NameHash = new(Name.Value);
        }

        public void BuildPoseMatcherMap(IEnumerable<Rsc8PoseMatcherEntry> entries)
        {
            var list = entries?.ToList();
            if (list?.Count > 0)
            {
                var newlst = Rsc8DataMap.Build(list, false, false, PoseMatcherMap.Items);
                PoseMatcherMap = new Rsc8PtrArr<Rsc8PoseMatcherEntry>(newlst.ToArray()) { Capacity = 0 };
            }
            else
            { //nothing gets here
                //if (Entries.Items == null)
                //{ }
                //else if (Entries.Items.Length != 11)
                //{ }
                //else foreach (var ent in Entries.Items) if (ent != null)
                //{ }
                PoseMatcherMap = new(new Rsc8PoseMatcherEntry[11]) { Capacity = 0 };
            }
            //if (AnimMapCount != list.Count)
            //{ }
            PoseMatcherMapCount = (uint)list.Count;
        }
    }

    [TC(typeof(EXP))] public class Rsc8PoseMatcherEntry : Rsc8BlockBase, Rsc8DataMapEntry<Rsc8PoseMatcherEntry>, MetaNode
    {
        public override ulong BlockLength => 0x20;
        public uint MapKey => Hash;
        public Rsc8PoseMatcherEntry MapNext { get => Next.Item; set => Next = new(value); }
        public JenkHash Hash;
        public uint Unknown_04h { get; set; } // 0x0000000
        public Rsc8Ptr<Rsc8PoseMatcherItem> Item { get; set; }
        public Rsc8Ptr<Rsc8PoseMatcherEntry> Next { get; set; }
        public ulong Unknown_18h; // 0x0000000000000000

        public override void Read(Rsc8DataReader reader)
        {
            Hash = reader.ReadUInt32();
            Unknown_04h = reader.ReadUInt32();
            Item = reader.ReadPtr<Rsc8PoseMatcherItem>();
            Next = reader.ReadPtr<Rsc8PoseMatcherEntry>();
            Unknown_18h = reader.ReadUInt64();
        }

        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt32(Hash);
            writer.WriteUInt32(Unknown_04h);
            writer.WritePtr(Item);
            writer.WritePtr(Next);
            writer.WriteUInt64(Unknown_18h);
        }

        public void Read(MetaNodeReader reader)
        {
            Item = new(new Rsc8PoseMatcherItem());

            Item.Item.Read(reader);

            string name = Item.Item.Name.Value;

            name = name.Remove(0, 6);
            name = name.Remove(name.Length - 5, 5);

            Hash = new(name);
        }

        public void Write(MetaNodeWriter writer)
        {
            Item.Item.Write(writer);
        }
    }

    [TC(typeof(EXP))] public class Rsc8PoseMatcherItem : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x80;

        public ulong Unknown_00h { get; set; } // 0x0000000000000000
        public ulong Unknown_08h { get; set; } // 0x0000000000000000
        public ulong UsageCount { get; set; } = 1; // 0x0000000000000001
        public Rsc8Ptr<Rsc8PoseMatcherDictionary> Owner { get; set; }
        public Rsc8PtrArr<Rsc8PoseMatcherSample> Samples { get; set; }
        public Rsc8Arr<Rsc8PoseMatcherWeightSet> Weights { get; set; }
        public Rsc8StrA Name { get; set; }
        public ulong Unknown_50h { get; set; } // 0x0000000000000000
        public ulong Unknown_58h { get; set; } // 0x0000000000000000
        public Rsc8Ptr<Rsc8PoseMatcherUnknownData> Unknown_60h { get; set; } // This does not contain anything other than a pointer to this.
        public float Unknown_68h { get; set; } = 0.033333f;
        public uint Unknown_6Ch { get; set; } // 1 or 2
        public uint Signature { get; set; } 
        public uint Unknown_74h { get; set; }
        public ulong Unknown_78h { get; set; }

        public override void Read(Rsc8DataReader reader)
        {
            Unknown_00h = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            UsageCount = reader.ReadUInt64();
            Owner = reader.ReadPtrPtr<Rsc8PoseMatcherDictionary>();
            Samples = reader.ReadPtrArr<Rsc8PoseMatcherSample>();
            Weights = reader.ReadArr<Rsc8PoseMatcherWeightSet>();
            Name = reader.ReadStrA();
            Unknown_50h = reader.ReadUInt64();
            Unknown_58h = reader.ReadUInt64();
            Unknown_60h = reader.ReadPtr<Rsc8PoseMatcherUnknownData>();
            Unknown_68h = reader.ReadSingle();
            Unknown_6Ch = reader.ReadUInt32();
            Signature = reader.ReadUInt32();
            Unknown_74h = reader.ReadUInt32();
            Unknown_78h = reader.ReadUInt64();
        }

        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(Unknown_00h);
            writer.WriteUInt64(Unknown_08h);
            writer.WriteUInt64(UsageCount);
            writer.WritePtr(Owner);
            writer.WritePtrArr(Samples);
            writer.WriteArr(Weights);
            writer.WriteStrA(Name);
            writer.WriteUInt64(Unknown_50h);
            writer.WriteUInt64(Unknown_58h);
            writer.WritePtr(Unknown_60h);
            writer.WriteSingle(Unknown_68h);
            writer.WriteUInt32(Unknown_6Ch);
            writer.WriteUInt32(Signature);
            writer.WriteUInt32(Unknown_74h);
            writer.WriteUInt64(Unknown_78h);
        }

        public void Read(MetaNodeReader reader)
        {
            Name = new(reader.ReadString("Name"));
            Signature = reader.ReadUInt32("Signature");
            Unknown_6Ch = reader.ReadUInt32("Unknown6C");
            Weights = new (reader.ReadStructArray<Rsc8PoseMatcherWeightSet>("Weights"));
            Samples = new(reader.ReadNodeArray<Rsc8PoseMatcherSample>("Samples"));
        }

        public void Write(MetaNodeWriter writer)
        {
            writer.WriteString("Name", Name.Value);
            writer.WriteUInt32("Signature", Signature);
            writer.WriteUInt32("Unknown6C", Unknown_6Ch);
            writer.WriteStructArray("Weights", Weights.Items);
            writer.WriteNodeArray("Samples", Samples.Items);
        }
    }

    [TC(typeof(EXP))] public class Rsc8PoseMatcherSample : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x30;

        public JenkHash ClipSet { get; set; }
        public JenkHash Clip { get; set; }
        public float Offset { get; set; }
        public uint Unknown_0Ch { get; set; } // 7 or 6
        public ulong Unknown_10h { get; set; }
        public ulong Unknown_18h { get; set; }
        public Rsc8Ptr<Rsc8PoseMatcherPointCloud> PointCloud { get; set; }
        public ulong Unknown_28h { get; set; }

        public override void Read(Rsc8DataReader reader)
        {
            ClipSet = reader.ReadUInt32();
            Clip = reader.ReadUInt32();
            Offset = reader.ReadSingle();
            Unknown_0Ch = reader.ReadUInt32();
            Unknown_10h = reader.ReadUInt64();
            Unknown_18h = reader.ReadUInt64();
            PointCloud = reader.ReadPtr<Rsc8PoseMatcherPointCloud>();
            Unknown_28h = reader.ReadUInt64();
        }

        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt32(ClipSet);
            writer.WriteUInt32(Clip);
            writer.WriteSingle(Offset);
            writer.WriteUInt32(Unknown_0Ch);
            writer.WriteUInt64(Unknown_10h);
            writer.WriteUInt64(Unknown_18h);
            writer.WritePtr(PointCloud);
            writer.WriteUInt64(Unknown_28h);
        }

        public void Read(MetaNodeReader reader)
        {
            ClipSet = new(reader.ReadString("ClipSet"));
            Clip = new(reader.ReadString("Clip"));
            Offset = reader.ReadSingle("Offset");
            Unknown_0Ch = reader.ReadUInt32("Unknown0C");

            PointCloud = new(new Rsc8PoseMatcherPointCloud());
            PointCloud.Item.Read(reader);
        }

        public void Write(MetaNodeWriter writer)
        {
            writer.WriteString("ClipSet", ClipSet.Str);
            writer.WriteString("Clip", Clip.Str);
            writer.WriteSingle("Offset", Offset);
            writer.WriteUInt32("Unknown0C", Unknown_0Ch);
            PointCloud.Item.Write(writer);
        }
    }

    [TC(typeof(EXP))] public class Rsc8PoseMatcherPointCloud : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x50;

        public Rsc8Arr<Rsc8PoseMatcherPoint> Points { get; set; }
        public Vector3[] PointVectors { get; set; }
        public uint[] PointFlags { get; set; }
        public Rsc8Arr<float> Weights { get; set; }
        public Vector3 BoundsMin { get; set; }
        public uint Unknown_2Ch { get; set; } = 0x7F7FFFFF; // Appears to be always 0x7F7FFFFF.
        public Vector3 BoundsMax { get; set; }
        public uint Unknown_3Ch { get; set; } = 0xFF7FFFFF; // Appears to be always 0xFF7FFFFF.
        public float WeightsSum { get; set; }
        public uint Unknown_44h { get; set; } // Signature?
        public ulong Unknown_48h { get; set; } // 0x0000000000000000

        public override void Read(Rsc8DataReader reader)
        {
            Points = reader.ReadArr<Rsc8PoseMatcherPoint>();
            Weights = reader.ReadArr<float>();
            BoundsMin = reader.ReadVector3();
            Unknown_2Ch = reader.ReadUInt32();
            BoundsMax = reader.ReadVector3();
            Unknown_3Ch = reader.ReadUInt32();
            WeightsSum = reader.ReadSingle();
            Unknown_44h = reader.ReadUInt32();
            Unknown_48h = reader.ReadUInt64();

            List<Vector3> vectors = new List<Vector3>();
            List<uint> flags = new List<uint>();

            foreach (var point in Points.Items)
            {
                vectors.Add(point.Point);
                flags.Add(point.Unknown_0Ch);
            }

            PointVectors = vectors.ToArray();
            PointFlags = flags.ToArray();
        }

        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteArr(Points);
            writer.WriteArr(Weights);
            writer.WriteVector3(BoundsMin);
            writer.WriteUInt32(Unknown_2Ch);
            writer.WriteVector3(BoundsMax);
            writer.WriteUInt32(Unknown_3Ch);
            writer.WriteSingle(WeightsSum);
            writer.WriteUInt32(Unknown_44h);
            writer.WriteUInt64(Unknown_48h);
        }

        public void Read(MetaNodeReader reader)
        {
            Unknown_44h = reader.ReadUInt32("Signature");
            BoundsMin = reader.ReadVector3("BoundsMin");
            BoundsMax = reader.ReadVector3("BoundsMax");
            PointVectors = ConvertVector3ArrayStringToArray(reader.ReadString("Points"));
            PointFlags = reader.ReadUInt32Array("PointFlags");
            Weights = new(reader.ReadSingleArray("Weights"));

            List<Rsc8PoseMatcherPoint> points = new List<Rsc8PoseMatcherPoint>();

            for (int i = 0; i < PointVectors.Length; i++)
            {
                points.Add(new Rsc8PoseMatcherPoint(PointVectors[i], PointFlags[i]));
            }

            Points = new(points.ToArray());

            WeightsSum = 0.0f;
            if (Weights.Items != null)
            {
                foreach (float weight in Weights.Items)
                {
                    WeightsSum += weight;
                }
            }
        }

        public void Write(MetaNodeWriter writer)
        {
            writer.WriteUInt32("Signature", Unknown_44h);
            writer.WriteVector3("BoundsMin", BoundsMin);
            writer.WriteVector3("BoundsMax", BoundsMax);
            writer.WriteString("Points", ConvertVector3ArrayToString(PointVectors));
            writer.WriteUInt32Array("PointFlags", PointFlags);
            writer.WriteSingleArray("Weights", Weights.Items);
        }

        private Vector3[] ConvertVector3ArrayStringToArray(string data)
        {
            var vstrs = data.Trim().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            List<Vector3> result = new List<Vector3>();

            foreach (string str in vstrs)
            {
                result.Add(FloatUtil.ParseVector3String(str));
            }

            return result.ToArray();
        }

        private string ConvertVector3ArrayToString(Vector3[] array)
        {
            string result = "";

            foreach (Vector3 item in array)
            {
                result += FloatUtil.GetVector3String(item, " ") + "\n";
            }

            return result;
        }
    }

    [TC(typeof(EXP))] public class Rsc8PoseMatcherUnknownData : Rsc8BlockBase
    {
        public override ulong BlockLength => 0x30;

        public ulong Unknown_00h { get; set; }
        public ulong Unknown_08h { get; set; }
        public Rsc8Ptr<Rsc8PoseMatcherItem> Owner { get; set; }
        public ulong Unknown_18h { get; set; }
        public ulong Unknown_20h { get; set; }
        public ulong Unknown_28h { get; set; }

        public override void Read(Rsc8DataReader reader)
        {
            Unknown_00h = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            Owner = reader.ReadPtrPtr<Rsc8PoseMatcherItem>();
            Unknown_18h = reader.ReadUInt64();
            Unknown_20h = reader.ReadUInt64();
            Unknown_28h = reader.ReadUInt64();
        }

        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(Unknown_00h);
            writer.WriteUInt64(Unknown_08h);
            writer.WritePtr(Owner);
            writer.WriteUInt64(Unknown_18h);
            writer.WriteUInt64(Unknown_20h);
            writer.WriteUInt64(Unknown_28h);
        }
    }

    public struct Rsc8PoseMatcherPoint
    {
        public Vector3 Point;
        public uint Unknown_0Ch; // Flags?

        public Rsc8PoseMatcherPoint(Vector3 point, uint flags)
        {
            Point = point;
            Unknown_0Ch = flags;
        }
    }

    public struct Rsc8PoseMatcherWeightSet
    {
        public uint Tag;
        public float Weight;
    }
}
