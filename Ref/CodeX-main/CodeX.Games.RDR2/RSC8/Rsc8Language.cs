using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.RDR2.RSC8
{
    [TC(typeof(EXP))] public class Rsc8LanguageDatabase : Rsc8FileBase, MetaNode
    {
        public override ulong BlockLength => 0x30;
        public Rsc8PtrArr32<Rsc8LanguageEntry> LanguageMap { get; set; }
        public uint LanguageMapCount { get; set; }
        public uint Unknown_24h { get; set; } //Flags? Seems to be always set to 0x1000000 (16777216)
        public ulong Unknown_28h { get; set; } // 0x0000000000000000

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            LanguageMap = reader.ReadPtrArr32<Rsc8LanguageEntry>();
            LanguageMapCount = reader.ReadUInt32();
            Unknown_24h = reader.ReadUInt32();
            Unknown_28h = reader.ReadUInt64();
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WritePtrArr32(LanguageMap);
            writer.WriteUInt32(LanguageMapCount);
            writer.WriteUInt32(Unknown_24h);
            writer.WriteUInt64(Unknown_28h);
        }

        public void Read(MetaNodeReader reader)
        {
            BuildLanguageMap(reader.ReadNodeArray<Rsc8LanguageEntry>("Entries"));
            Unknown_24h = 0x1000000;
            Unknown_28h = 0x0000000000000000;
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteNodeArray("Entries", Rsc8DataMap.Flatten(LanguageMap.Items, e => e).ToArray());
        }

        public void BuildLanguageMap(IEnumerable<Rsc8LanguageEntry> entries)
        {
            var list = entries?.ToList();
            if (list?.Count > 0)
            {
                var newlst = Rsc8DataMap.Build(list, false, false, LanguageMap.Items);
                LanguageMap = new Rsc8PtrArr32<Rsc8LanguageEntry>(newlst.ToArray()) { Capacity = 0 };
            }
            else
            { //nothing gets here
                //if (Entries.Items == null)
                //{ }
                //else if (Entries.Items.Length != 11)
                //{ }
                //else foreach (var ent in Entries.Items) if (ent != null)
                //{ }
                LanguageMap = new(new Rsc8LanguageEntry[11]) { Capacity = 0 };
            }
            //if (AnimMapCount != list.Count)
            //{ }
            LanguageMapCount = (uint)list.Count;
        }
    }

    [TC(typeof(EXP))] public class Rsc8LanguageEntry : Rsc8BlockBase, Rsc8DataMapEntry<Rsc8LanguageEntry>, MetaNode
    {
        public override ulong BlockLength => 0x20;
        public uint MapKey { get => Hash; }
        public Rsc8LanguageEntry MapNext { get => Next.Item; set => Next = new(value); }
        public JenkHash Hash;
        public uint Unknown_04h { get; set; } // 0x0000000
        public Rsc8Ptr<Rsc8LanguageItem> Item { get; set; }
        public Rsc8Ptr<Rsc8LanguageEntry> Next { get; set; }
        public ulong Unknown_18h; // 0x0000000000000000

        public override void Read(Rsc8DataReader reader)
        {
            Hash = reader.ReadUInt32();
            Unknown_04h = reader.ReadUInt32();
            Item = reader.ReadPtr<Rsc8LanguageItem>();
            Next = reader.ReadPtr<Rsc8LanguageEntry>();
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
            Hash = reader.ReadJenkHash("@hash");
            Unknown_04h = 0;

            var item = new Rsc8LanguageItem
            {
                Unknown_00h = 0,
                Unknown_04h = 0,
                Unknown_08h = 0,
                Unknown_0Ch = 0,
                String = new(reader.ReadString("Text"))
            };

            Item = new(item);
            Unknown_18h = 0L;
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteJenkHash("@hash", Hash);
            // This data block is hidden from the user for convenience and appears as part of Rsc8LanguageEntry.
            writer.WriteString("Text", Xml.Escape(Item.Item?.String.Value?.Trim('\x00') ?? ""));
        }
    }

    [TC(typeof(EXP))] public class Rsc8LanguageItem : Rsc8BlockBase, MetaNode
    {
        public uint Unknown_00h { get; set; }
        public uint Unknown_04h { get; set; }
        public uint Unknown_08h { get; set; }
        public uint Unknown_0Ch { get; set; }
        public Rsc8StrA String { get; set; }
        public override ulong BlockLength => 0x20;

        public override void Read(Rsc8DataReader reader)
        {
            Unknown_00h = reader.ReadUInt32();
            Unknown_04h = reader.ReadUInt32();
            Unknown_08h = reader.ReadUInt32();
            Unknown_0Ch = reader.ReadUInt32();
            String = reader.ReadStrA();
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt32(Unknown_00h);
            writer.WriteUInt32(Unknown_04h);
            writer.WriteUInt32(Unknown_08h);
            writer.WriteUInt32(Unknown_0Ch);
            writer.WriteStrA(String);
        }

        public void Read(MetaNodeReader reader)
        {
            // Rsc8LanguageEntry.Read does this for us.
            throw new NotImplementedException();
        }
        public void Write(MetaNodeWriter writer)
        {
            // Rsc8LanguageEntry.Write does this for us. This data block is hidden from the user for convenience and appears as part of Rsc8LanguageEntry.
            throw new NotImplementedException();
            //writer.WriteString("String", String.Value.Trim('\x00'));
        }
    }
}