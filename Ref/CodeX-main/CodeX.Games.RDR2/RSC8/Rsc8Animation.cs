using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Games.RDR2.RSC8
{

    public class Rsc8AnimDictionary : Rsc8FileBase, MetaNode
    {
        public override ulong BlockLength => 0x70;
        public ulong UsageCount;
        public ulong Unknown_18h;//0
        public ulong Unknown_20h;//0
        public ulong Unknown_28h;//0
        public ulong Unknown_30h;//0
        public Rsc8StrA NameRef;
        public Rsc8PtrArr<Rsc8AnimDictionaryEntry> Entries;
        public uint EntriesCount;//total number of entries in the dictionary
        public uint Unknown_5Ch = 0x01000000;//flags?
        public ulong Unknown_60h;//0
        public JenkHash NameHash;
        public uint Unknown_6Ch;//0
        public string Name { get; set; }
        public Rsc8Anim[] Animations
        {
            get
            {
                var list = Rsc8DataMap.Flatten(Entries.Items, e => e.Item.Item);
                //list.Sort((a, b) => a.Name.CompareTo(b.Name));//TODO: check if sorting of final Entries items is ok in game!
                return list.ToArray();
            }
        }
        public Dictionary<uint, Rsc8Anim> Dict;

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            UsageCount = reader.ReadUInt64();
            Unknown_18h = reader.ReadUInt64();
            Unknown_20h = reader.ReadUInt64();
            Unknown_28h = reader.ReadUInt64();
            Unknown_30h = reader.ReadUInt64();
            NameRef = reader.ReadStrA();
            Entries = reader.ReadPtrArr<Rsc8AnimDictionaryEntry>();
            EntriesCount = reader.ReadUInt32();
            Unknown_5Ch = reader.ReadUInt32();
            Unknown_60h = reader.ReadUInt64();
            NameHash = reader.ReadUInt32();
            Unknown_6Ch = reader.ReadUInt32();

            Name = NameRef.Value ?? "";
            JenkIndex.Ensure(Path.GetFileNameWithoutExtension(Name), "RDR2");
            CreateDict();

            if (Unknown_18h != 0)
            { }
            if (Unknown_20h != 0)
            { }
            if (Unknown_28h != 0)
            { }
            if (Unknown_30h != 0)
            { }
            if (Unknown_5Ch != 0x01000000)
            { }
            if (Unknown_60h != 0)
            { }
            if (Unknown_6Ch != 0)
            { }
            
            //if (UsageCount != 0)
            //{ }//for yad, no hit
            //foreach (var kvp in Dict)
            //{
            //    if (kvp.Value.UsageCount != 1)
            //    { }//for yad, not hit
            //}
        }
        public override void Write(Rsc8DataWriter writer)
        {
            NameRef = new Rsc8StrA(Name);
            NameHash = JenkHash.GenHash(Name);

            base.Write(writer);
            writer.WriteUInt64(UsageCount);
            writer.WriteUInt64(Unknown_18h);
            writer.WriteUInt64(Unknown_20h);
            writer.WriteUInt64(Unknown_28h);
            writer.WriteUInt64(Unknown_30h);
            writer.WriteStrA(NameRef);
            writer.WritePtrArr(Entries);
            writer.WriteUInt32(EntriesCount);
            writer.WriteUInt32(Unknown_5Ch);
            writer.WriteUInt64(Unknown_60h);
            writer.WriteUInt32(NameHash);
            writer.WriteUInt32(Unknown_6Ch);
        }

        public void Read(MetaNodeReader reader)
        {
            Name = reader.ReadString("Name");
            NameHash = JenkHash.GenHash(Name);
            Build(reader.ReadNodeArray<Rsc8Anim>("Animations"));
            CreateDict();
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteUInt32("@version", 0);
            writer.WriteString("Name", Name);
            writer.WriteNodeArray("Animations", Animations);
        }

        public void Build(IEnumerable<Rsc8Anim> anims)
        {
            var entries = new List<Rsc8AnimDictionaryEntry>();
            foreach (var anim in anims)
            {
                var entry = new Rsc8AnimDictionaryEntry();
                entry.Hash = new JenkHash(Path.GetFileNameWithoutExtension(anim.Name ?? ""));
                entry.Item = new Rsc8Ptr<Rsc8Anim>(anim);
                entries.Add(entry);
            }
            if (entries.Count > 0)
            {
                var newlst = Rsc8DataMap.Build(entries, false, false, Entries.Items);
                Entries = new Rsc8PtrArr<Rsc8AnimDictionaryEntry>(newlst.ToArray()) { Capacity = 0 };
            }
            else
            {
                Entries = new(new Rsc8AnimDictionaryEntry[11]) { Capacity = 0 };
            }
            EntriesCount = (uint)entries.Count;
        }
        public void CreateDict()
        {
            Dict = Rsc8DataMap.GetDictionary(Entries.Items, e => e.Item.Item);
            foreach (var entry in Dict)
            {
                if (entry.Value == null) continue;
                entry.Value.Owner.Item = this;
            }
        }
    }
    public class Rsc8AnimDictionaryEntry : Rsc8BlockBase, Rsc8DataMapEntry<Rsc8AnimDictionaryEntry>
    {
        public override ulong BlockLength => 0x20;
        public uint MapKey { get => Hash; }
        public Rsc8AnimDictionaryEntry MapNext { get => Next.Item; set => Next = new(value); }
        public JenkHash Hash;
        public uint Unknown_04h;//0
        public Rsc8Ptr<Rsc8Anim> Item;
        public Rsc8Ptr<Rsc8AnimDictionaryEntry> Next;
        public ulong Unknown_18h;//0

        public override void Read(Rsc8DataReader reader)
        {
            Hash = (JenkHash)reader.ReadUInt32();
            Unknown_04h = reader.ReadUInt32();
            Item = reader.ReadPtr<Rsc8Anim>();
            Next = reader.ReadPtr<Rsc8AnimDictionaryEntry>();
            Unknown_18h = reader.ReadUInt64();

            if (Unknown_04h != 0)
            { }
            if (Unknown_18h != 0)
            { }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt32(Hash);
            writer.WriteUInt32(Unknown_04h);
            writer.WritePtr(Item);
            writer.WritePtr(Next);
            writer.WriteUInt64(Unknown_18h);
        }

        public override string ToString()
        {
            return $"{Hash} : {Item.Item}";
        }
    }

    public class Rsc8ClipDictionary : Rsc8FileBase, MetaNode
    {
        public override ulong BlockLength => 0xB0;
        public ulong Unknown_10h;//0
        public ulong Unknown_18h;//0
        public ulong Unknown_20h;//0
        public ulong Unknown_28h;//0
        public ulong Unknown_30h;//0
        public Rsc8StrA NameRef;
        public Rsc8PtrArr<Rsc8ClipDictionaryEntry> Entries;
        public uint EntriesCount;//total number of entries in the dictionary
        public uint Unknown_5Ch = 0x01000000;//flags?
        public Rsc8Ptr<Rsc8ClipPropertyMap> PropertyMap;
        public JenkHash NameHash;
        public uint Unknown_6Ch;//3,2  clip dictionary type??
        public Rsc8Arr<Rsc8ClipAnimDictImport> AnimDictImports;//if count>1, use this instead of below array...
        public Rsc8PtrArr<Rsc8AnimDictionary> AnimDicts;//only use when count==1
        public Rsc8PtrArr<Rsc8ClipDictionaryAnimEntry> AnimMap;
        public uint AnimMapCount;//total count of entries in AnimMap
        public uint Unknown_94h = 0x01000000;//more flags?
        public ulong Unknown_98h;//0
        public Rsc8Ptr<Rsc8AnimDictionary> AnimDict2;//maybe a placeholder? seems to always be empty
        public ulong Unknown_A8h;//0
        public string Name { get; set; }
        public Rsc8Clip[] Clips => Rsc8DataMap.Flatten(Entries.Items, e => e.Item.Item).ToArray();
        public Dictionary<uint, Rsc8Clip> Dict;

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            Unknown_10h = reader.ReadUInt64();
            Unknown_18h = reader.ReadUInt64();
            Unknown_20h = reader.ReadUInt64();
            Unknown_28h = reader.ReadUInt64();
            Unknown_30h = reader.ReadUInt64();
            NameRef = reader.ReadStrA();
            Entries = reader.ReadPtrArr<Rsc8ClipDictionaryEntry>();
            EntriesCount = reader.ReadUInt32();
            Unknown_5Ch = reader.ReadUInt32();
            PropertyMap = reader.ReadPtr<Rsc8ClipPropertyMap>();
            NameHash = reader.ReadUInt32();
            Unknown_6Ch = reader.ReadUInt32();
            reader.Position += 8;
            var cnt = reader.ReadUInt16();
            reader.Position -= 10;
            if (cnt == 1)
            {
                AnimDicts = reader.ReadPtrArr<Rsc8AnimDictionary>();
            }
            else
            {
                AnimDictImports = reader.ReadArr<Rsc8ClipAnimDictImport>();
            }
            AnimMap = reader.ReadPtrArr<Rsc8ClipDictionaryAnimEntry>();
            AnimMapCount = reader.ReadUInt32();
            Unknown_94h = reader.ReadUInt32();
            Unknown_98h = reader.ReadUInt64();
            AnimDict2 = reader.ReadPtr<Rsc8AnimDictionary>();
            Unknown_A8h = reader.ReadUInt64();

            Name = NameRef.Value ?? "";
            JenkIndex.Ensure(Name, "RDR2");
            CreateDict();

            if (Entries.Items != null)
            {
                foreach (var entry in Entries.Items)
                {
                    var e = entry;
                    while (e != null)
                    {
                        var ei = e.Item.Item;
                        if (ei != null)
                        {
                            ei.NameHash = e.ClipHash;
                            ei.DictHash = e.DictHash;
                        }
                        e = e.Next.Item;
                    }
                }
            }



            if (Unknown_10h != 0)
            { }
            if (Unknown_18h != 0)
            { }
            if (Unknown_20h != 0)
            { }
            if (Unknown_28h != 0)
            { }
            if (Unknown_30h != 0)
            { }
            if (Unknown_5Ch != 0x01000000)
            { }
            switch (Unknown_6Ch)
            {
                case 3:
                case 2:
                    break;
                default:
                    break;
            }
            if (Unknown_94h != 0x01000000)
            { }
            if (Unknown_98h != 0)
            { }
            if (Unknown_A8h != 0)
            { }
            //if (AnimDict2.Item != null)
            //{
            //    if (AnimDict2.Item.Name != Name)
            //    { }//no hit
            //}
            //else
            //{ }//no hit
        }
        public override void Write(Rsc8DataWriter writer)
        {
            NameRef = new Rsc8StrA(Name);
            NameHash = JenkHash.GenHash(Name);

            base.Write(writer);
            writer.WriteUInt64(Unknown_10h);
            writer.WriteUInt64(Unknown_18h);
            writer.WriteUInt64(Unknown_20h);
            writer.WriteUInt64(Unknown_28h);
            writer.WriteUInt64(Unknown_30h);
            writer.WriteStrA(NameRef);
            writer.WritePtrArr(Entries);
            writer.WriteUInt32(EntriesCount);
            writer.WriteUInt32(Unknown_5Ch);
            writer.WritePtr(PropertyMap);
            writer.WriteUInt32(NameHash);
            writer.WriteUInt32(Unknown_6Ch);
            if (AnimDicts.Count == 1)
            {
                writer.WritePtrArr(AnimDicts);
            }
            else
            {
                writer.WriteArr(AnimDictImports);
            }
            writer.WritePtrArr(AnimMap);
            writer.WriteUInt32(AnimMapCount);
            writer.WriteUInt32(Unknown_94h);
            writer.WriteUInt64(Unknown_98h);
            writer.WritePtr(AnimDict2);
            writer.WriteUInt64(Unknown_A8h);
        }

        public void Read(MetaNodeReader reader)
        {
            Name = reader.ReadString("Name");
            NameHash = JenkHash.GenHash(Name);
            BuildClips(reader.ReadNodeArray("Clips", Rsc8Clip.Create));
            BuildAnimMap(reader.ReadNodeArray<Rsc8ClipDictionaryAnimEntry>("Animations"));//TODO: generate this?
            var animDict = reader.ReadNode<Rsc8AnimDictionary>("AnimDict");
            if (animDict != null)
            {
                AnimDicts = new Rsc8PtrArr<Rsc8AnimDictionary>(new[] { animDict });
            }
            else
            {
                var animDictImports = reader.ReadStringArray("AnimDictImports");
                var c = animDictImports?.Length ?? 0;
                var imports = new Rsc8ClipAnimDictImport[c];
                for (int i = 0; i < c; i++)
                {
                    imports[i] = new() { Hash = new JenkHash(animDictImports[i]) };
                }
                AnimDictImports = new(imports);
            }
            BuildProperties(reader.ReadNodeArray<Rsc8ClipProperty>("Properties"));
            Unknown_6Ch = reader.ReadUInt32("Unknown_6C", 2);
            AnimDict2 = new(new() { Name = Name, Entries = new(new Rsc8AnimDictionaryEntry[11]) { Capacity = 0 } });
            UpdateUsageCounts();
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteUInt32("@version", 0);
            writer.WriteString("Name", Name);
            writer.WriteNodeArray("Clips", Clips);
            writer.WriteNodeArray("Animations", Rsc8DataMap.Flatten(AnimMap.Items, e => e).ToArray());
            if (AnimDicts.Count <= 1)
            {
                if (AnimDicts.Items?.Length > 0)
                {
                    writer.WriteNode("AnimDict", AnimDicts.Items[0]);
                }
            }
            else
            {
                if (AnimDictImports.Items != null)
                {
                    var strs = new string[AnimDictImports.Items.Length];
                    for (int i = 0; i < AnimDictImports.Items.Length; i++)
                    {
                        strs[i] = AnimDictImports.Items[i].Hash.ToString();
                    }
                    writer.WriteStringArray("AnimDictImports", strs);
                }
            }
            if (PropertyMap.Item != null) writer.WriteNodeArray("Properties", PropertyMap.Item?.Properties);
            if (Unknown_6Ch != 2) writer.WriteUInt32("Unknown_6C", Unknown_6Ch);
        }

        public void BuildClips(IEnumerable<Rsc8Clip> clips)
        {
            var entries = new List<Rsc8ClipDictionaryEntry>();
            foreach (var clip in clips)
            {
                if (clip == null) continue;
                var entry = new Rsc8ClipDictionaryEntry();
                entry.ClipHash = clip.NameHash;
                entry.DictHash = clip.DictHash;
                entry.Item = new Rsc8Ptr<Rsc8Clip>(clip);
                entries.Add(entry);
            }
            if (entries.Count > 0)
            {
                //TODO: RDR2 is apparently using some other hash for putting entries into buckets???
                var newlst = Rsc8DataMap.Build(entries, false, false, Entries.Items);
                Entries = new Rsc8PtrArr<Rsc8ClipDictionaryEntry>(newlst.ToArray()) { Capacity = 0 };
            }
            else
            {
                //if (Entries.Items == null)
                //{ }
                //else if (Entries.Items.Length != 11)
                //{ }
                //else foreach (var ent in Entries.Items) if (ent != null)
                //{ }
                Entries = new(new Rsc8ClipDictionaryEntry[11]) { Capacity = 0 };
            }
            //if (EntriesCount != entries.Count)
            //{ }
            EntriesCount = (uint)entries.Count;
        }
        public void BuildAnimMap(IEnumerable<Rsc8ClipDictionaryAnimEntry> entries)
        {
            var list = entries?.ToList();
            if (list?.Count > 0)
            {
                var newlst = Rsc8DataMap.Build(list, false, false, AnimMap.Items);
                AnimMap = new Rsc8PtrArr<Rsc8ClipDictionaryAnimEntry>(newlst.ToArray()) { Capacity = 0 };
            }
            else
            { //nothing gets here
                //if (AnimMap.Items == null)
                //{ }
                //else if (AnimMap.Items.Length != 11)
                //{ }
                //else foreach (var ent in AnimMap.Items) if (ent != null)
                //{ }
                AnimMap = new(new Rsc8ClipDictionaryAnimEntry[11]) { Capacity = 0 };
            }
            //if (AnimMapCount != list.Count)
            //{ }
            AnimMapCount = (uint)list.Count;
        }
        public void BuildProperties(Rsc8ClipProperty[] properties)
        {
            if (properties != null)
            {
                PropertyMap = new(new(null, properties));
            }
            else
            {
                PropertyMap = new();
            }
        }
        public void UpdateUsageCounts()
        {
            var usages = new Dictionary<JenkHash, uint>();
            void addUsage(JenkHash h)
            {
                uint u = 0;
                usages.TryGetValue(h, out u);
                u++;
                usages[h] = u;
            }

            var animdict = ((AnimDicts.Items != null) && (AnimDicts.Items.Length > 0)) ? AnimDicts.Items[0] : null;
            var clips = Clips;
            if (clips != null)
            {
                foreach (var clip in clips)
                {
                    if (clip is Rsc8ClipSingle sclip)
                    {
                        addUsage(sclip.AnimationHash);
                    }
                    else if (clip is Rsc8ClipMulti mclip)
                    {
                        if (mclip.Parts.Items == null) continue;
                        foreach (var part in mclip.Parts.Items)
                        {
                            if (part.Clips.Items == null) continue;
                            foreach (var pclip in part.Clips.Items)
                            {
                                addUsage(pclip.AnimationHash);
                            }
                        }
                    }
                }
            }

            if (animdict?.Dict != null)
            {
                var tu = 0u;
                foreach (var kvp in animdict.Dict)
                {
                    var u = 0u;
                    usages.TryGetValue(kvp.Key, out u);
                    tu += u;
                    var anim = kvp.Value;
                    var uc = u + 1;
                    if (anim.UsageCount != uc)
                    { }
                    anim.UsageCount = uc;
                }
                if (animdict.UsageCount != tu)
                { }
                animdict.UsageCount = tu;
            }

        }

        public void CreateDict()
        {
            Dict = Rsc8DataMap.GetDictionary(Entries.Items, e => e.Item.Item);
        }
    }
    public class Rsc8ClipDictionaryEntry : Rsc8BlockBase, Rsc8DataMapEntry<Rsc8ClipDictionaryEntry>
    {
        public override ulong BlockLength => 0x20;
        public uint MapKey { get => DictHash + ClipHash; }//TODO: RDR2 is using something else for the lookup?
        public Rsc8ClipDictionaryEntry MapNext { get => Next.Item; set => Next = new(value); }
        public JenkHash ClipHash;
        public JenkHash DictHash;
        public Rsc8Ptr<Rsc8Clip> Item;
        public Rsc8Ptr<Rsc8ClipDictionaryEntry> Next;
        public ulong Unknown_18h;//0

        public override void Read(Rsc8DataReader reader)
        {
            ClipHash = (JenkHash)reader.ReadUInt32();
            DictHash = (JenkHash)reader.ReadUInt32();
            Item = reader.ReadPtr<Rsc8Clip>(Rsc8Clip.Create);
            Next = reader.ReadPtr<Rsc8ClipDictionaryEntry>();
            Unknown_18h = reader.ReadUInt64();

            //var path = Item.Item?.Name ?? "";
            //var file = Path.GetFileNameWithoutExtension(path);
            //var folder = Path.GetFileName(Path.GetDirectoryName(path));
            //if (ClipHash != JenkHash.GenHash(file))
            //{ }//no hit
            //if (DictHash != JenkHash.GenHash(folder))
            //{ }//hits here!
            //if (Unknown_18h != 0)
            //{ }//no hit
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt32(ClipHash);
            writer.WriteUInt32(DictHash);
            writer.WritePtr(Item);
            writer.WritePtr(Next);
            writer.WriteUInt64(Unknown_18h);
        }

        public override string ToString()
        {
            return $"{new JenkHash(MapKey).Hex} : {DictHash.Hex}/{ClipHash.Hex} : {Item.Item}";
        }
    }
    public class Rsc8ClipDictionaryAnimEntry : Rsc8BlockBase, Rsc8DataMapEntry<Rsc8ClipDictionaryAnimEntry>, MetaNode
    {
        public override ulong BlockLength => 0x10;
        public uint MapKey { get => Name; set => Name = value; }
        public Rsc8ClipDictionaryAnimEntry MapNext { get => Next.Item; set => Next = new(value); }
        public JenkHash Name;
        public uint DictIndex;//animation dictionary index (which .yad to use)
        public Rsc8Ptr<Rsc8ClipDictionaryAnimEntry> Next;

        public override void Read(Rsc8DataReader reader)
        {
            Name = reader.ReadUInt32();
            DictIndex = reader.ReadUInt32();
            Next = reader.ReadPtr<Rsc8ClipDictionaryAnimEntry>();
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt32(Name);
            writer.WriteUInt32(DictIndex);
            writer.WritePtr(Next);
        }

        public void Read(MetaNodeReader reader)
        {
            Name = new(reader.ReadString("Name"));
            DictIndex = reader.ReadUInt32("DictIndex");
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteString("Name", Name.ToString());
            writer.WriteUInt32("DictIndex", DictIndex);
        }

        public override string ToString()
        {
            return $"{Name.Hex} : {DictIndex}";
        }
    }
    public struct Rsc8ClipAnimDictImport
    {
        public ulong Unk0;//0
        public JenkHash Hash;
        public uint Unk2;//0

        public override string ToString()
        {
            return $"{Unk0} : {Hash} : {Unk2}";
        }
    }

    public class Rsc8Anim : Animation, Rsc8Block
    {
        public ulong BlockLength => 0x70;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        public ulong Unknown_00h;//0
        public ulong Unknown_08h;//0
        public ulong UsageCount;//1,2,3,...  
        public Rsc8Ptr<Rsc8AnimDictionary> Owner;//0x50000000, ptr
        public ushort Flags;
        public ushort DictIndex;//index of the parent animation dictionary
        //public ushort FrameCount;//frame count? //inherited from Animation
        public ushort SequenceSize;//sequence frame limit?
        //public float Duration;//inherited from Animation
        public uint Signature;//checksum/hash?
        public Rsc8Str NameRef;
        public ulong Unknown_38h;//0
        public ulong Unknown_40h;//0
        public ulong MaxSeqBlockLength;
        public Rsc8PtrArr<Rsc8AnimSequence> Sequences;
        public Rsc8Arr<Rsc8AnimBoneId> BoneIds;

        public void Read(Rsc8DataReader reader)
        {
            Unknown_00h = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            UsageCount = reader.ReadUInt64();
            Owner = reader.ReadPtrPtr<Rsc8AnimDictionary>();//don't need to read the actual reference here
            Flags = reader.ReadUInt16();
            DictIndex = reader.ReadUInt16();
            FrameCount = reader.ReadUInt16();
            SequenceSize = reader.ReadUInt16();
            Duration = reader.ReadSingle();
            Signature = reader.ReadUInt32();
            NameRef = reader.ReadStr();
            Unknown_38h = reader.ReadUInt64();
            Unknown_40h = reader.ReadUInt64();
            MaxSeqBlockLength = reader.ReadUInt64();
            Sequences = reader.ReadPtrArr<Rsc8AnimSequence>();
            BoneIds = reader.ReadArr<Rsc8AnimBoneId>();

            Name = NameRef.Value ?? "";
            JenkIndex.Ensure(Path.GetFileNameWithoutExtension(Name), "RDR2");
            AssignSequenceBoneIds();

            if (Unknown_00h != 0)
            { }
            if (Unknown_08h != 0)
            { }
            switch (Flags)
            {
                case 0x110:
                case 0x100:
                case 0x109://when 10h=2 and 18h is a ptr, and child of single clip
                case 0x101://as above
                    break;
                default:
                    break;
            }
            if (Unknown_38h != 0)
            { }
            if (Unknown_40h != 0)
            { }
        }
        public void Write(Rsc8DataWriter writer)
        {
            BuildSequencesData();

            writer.WriteUInt64(Unknown_00h);
            writer.WriteUInt64(Unknown_08h);
            writer.WriteUInt64(UsageCount);
            writer.WritePtr(Owner);
            writer.WriteUInt16(Flags);
            writer.WriteUInt16(DictIndex);
            writer.WriteUInt16((ushort)FrameCount);
            writer.WriteUInt16(SequenceSize);
            writer.WriteSingle(Duration);
            writer.WriteUInt32(Signature);
            writer.WriteStr(NameRef);
            writer.WriteUInt64(Unknown_38h);
            writer.WriteUInt64(Unknown_40h);
            writer.WriteUInt64(MaxSeqBlockLength);
            writer.WritePtrArr(Sequences);
            writer.WriteArr(BoneIds);
        }

        public override void Read(MetaNodeReader reader)
        {
            Name = reader.ReadString("Name");
            Flags = reader.ReadUInt16("Flags");
            DictIndex = reader.ReadUInt16("DictIndex");
            FrameCount = reader.ReadUInt16("FrameCount");
            SequenceSize = reader.ReadUInt16("SequenceSize");
            Duration = reader.ReadSingle("Duration");
            Signature = reader.ReadUInt32("Signature");
            BoneIds = new(reader.ReadStructArray<Rsc8AnimBoneId>("BoneIds"));
            Sequences = new(reader.ReadNodeArray<Rsc8AnimSequence>("Sequences"));
            UsageCount = 1;//1 for yad, but ycd will update it later
            AssignSequenceBoneIds();
        }
        public override void Write(MetaNodeWriter writer)
        {
            writer.WriteString("Name", Name);
            writer.WriteUInt16("Flags", Flags);
            writer.WriteUInt16("DictIndex", DictIndex);
            writer.WriteUInt16("FrameCount", (ushort)FrameCount);
            writer.WriteUInt16("SequenceSize", SequenceSize);
            writer.WriteSingle("Duration", Duration);
            writer.WriteUInt32("Signature", Signature);
            writer.WriteStructArray("BoneIds", BoneIds.Items);
            writer.WriteNodeArray("Sequences", Sequences.Items);
        }

        public void AssignSequenceBoneIds()
        {
            if (Sequences.Items == null) return;
            if (BoneIds.Items == null) return;
            foreach (var seq in Sequences.Items)
            {
                if (seq == null) continue;
                if (seq.Tracks == null) continue;
                for (int i = 0; i < seq.Tracks.Length; i++)
                {
                    if (i < BoneIds.Items.Length)
                    {
                        seq.Tracks[i].BoneId = BoneIds.Items[i];
                    }
                }
            }
        }

        public void CalculateMaxSeqBlockLength()
        {
            uint maxSize = 0;
            if (Sequences.Items != null)
            {
                foreach (var seq in Sequences.Items)
                {
                    maxSize = Math.Max(maxSize, (uint)seq.BlockLength);
                }
            }
            //if (MaxSeqBlockLength != maxSize)
            //{ }
            MaxSeqBlockLength = maxSize;
        }

        public void BuildSequencesData()
        {
            AssignSequenceBoneIds();

            if (Sequences.Items != null)
            {
                foreach (var seq in Sequences.Items)
                {
                    seq.Pack();
                }
            }

            CalculateMaxSeqBlockLength();
        }


        public override Vector4 Evaluate(in AnimationFramePosition frame, int track)
        {
            var s = frame.Frame0 / SequenceSize;
            int f0 = frame.Frame0 % SequenceSize;
            int f1 = f0 + 1;
            var seq = Sequences.Items[s];
            var aseq = seq.Tracks[track];
            var v0 = aseq.EvaluateVector(f0);
            var v1 = aseq.EvaluateVector(f1);
            var v = (v0 * frame.Alpha0) + (v1 * frame.Alpha1);
            return v;
        }

    }
    public class Rsc8AnimSequence : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x20 + DataLength;
        public uint Signature;
        public uint DataLength;
        public uint Unknown_08h;//0
        public uint FrameOffset;//offset to frame data items / bytes
        public uint RootMotionRefsOffset;//offset to root motion items (relative to start of the chunk, -32), ==BlockLength when no root motion
        public ushort Unknown_14h = 1;//1
        public ushort FrameCount;//count of frame data items
        public ushort FrameLength;//stride of frame data item
        public ushort IndirectQuantizeFloatNumInts;//total number of ints that the indirect quantize float channels take (not the frames data though!)
        public ushort QuantizeFloatValueBits;//total number of quantize float value bits per frame?
        public byte ChunkSize = 10;//10 - maybe this is actually channel type count..?
        public byte RootMotionRefCounts;//0|17|20|21|49|52|53    0x11|0x14|0x15|0x31|0x34|0x35
        public byte[] Data;
        public Rsc8AnimTrack[] Tracks;
        public Rsc8AnimChannelRef[] RootPositionRefs;
        public Rsc8AnimChannelRef[] RootRotationRefs;
        public int RootPositionRefCount
        {
            get => (RootMotionRefCounts >> 4) & 0xF;
            set
            {
                var rrc = RootMotionRefCounts & 0xF;
                RootMotionRefCounts = (byte)(rrc + ((value & 0xF) << 4));
            }
        }
        public int RootRotationRefCount
        {
            get => RootMotionRefCounts & 0xF;
            set
            {
                var rpc = (RootMotionRefCounts >> 4) & 0xF;
                RootMotionRefCounts = (byte)(rpc + (value & 0xF));
            }
        }


        public override void Read(Rsc8DataReader reader)
        {
            Signature = reader.ReadUInt32();
            DataLength = reader.ReadUInt32();
            Unknown_08h = reader.ReadUInt32();
            FrameOffset = reader.ReadUInt32();
            RootMotionRefsOffset = reader.ReadUInt32();
            Unknown_14h = reader.ReadUInt16();
            FrameCount = reader.ReadUInt16();
            FrameLength = reader.ReadUInt16();
            IndirectQuantizeFloatNumInts = reader.ReadUInt16();
            QuantizeFloatValueBits = reader.ReadUInt16();
            ChunkSize = reader.ReadByte();
            RootMotionRefCounts = reader.ReadByte();
            Data = reader.ReadBytes((int)DataLength);
            Unpack();

            if (Unknown_08h != 0)
            { }
            if (Unknown_14h != 1)
            { }
            if (ChunkSize != 10)
            { }
            switch (RootMotionRefCounts)
            {
                case 0:
                case 0x11:
                case 0x35:
                case 0x34:
                case 0x31:
                case 0x14:
                case 0x15:
                    break;
                default:
                    break;
            }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt32(Signature);
            writer.WriteUInt32(DataLength);
            writer.WriteUInt32(Unknown_08h);
            writer.WriteUInt32(FrameOffset);
            writer.WriteUInt32(RootMotionRefsOffset);
            writer.WriteUInt16(Unknown_14h);
            writer.WriteUInt16(FrameCount);
            writer.WriteUInt16(FrameLength);
            writer.WriteUInt16(IndirectQuantizeFloatNumInts);
            writer.WriteUInt16(QuantizeFloatValueBits);
            writer.WriteByte(ChunkSize);
            writer.WriteByte(RootMotionRefCounts);
            writer.WriteBytes(Data);
        }

        public void Read(MetaNodeReader reader)
        {
            Signature = reader.ReadUInt32("Signature");
            FrameCount = reader.ReadUInt16("FrameCount");
            Tracks = reader.ReadNodeArray<Rsc8AnimTrack>("Tracks");
            AssociateTrackChannels();
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteUInt32("Signature", Signature);
            writer.WriteUInt16("FrameCount", FrameCount);
            writer.WriteNodeArray("Tracks", Tracks);
        }

        public void Unpack()
        {
            var reader = new Rsc8AnimSequenceReader(Data, FrameCount, ChunkSize, FrameOffset, FrameLength);
            var typeCount = (int)Rsc8AnimChannelType._Count;
            var channelLists = new Rsc8AnimChannel[typeCount][];
            var frameOffset = 0;
            var trackMax = 0;
            for (int i = 0; i < typeCount; i++)//iterate through anim channel types
            {
                var ctype = (Rsc8AnimChannelType)i;
                int channelCount = reader.ReadChannelCount();
                if (channelCount == 0) continue;
                var channels = new Rsc8AnimChannel[channelCount];
                for (int c = 0; c < channelCount; c++) //construct and read channels
                {
                    var channel = Rsc8AnimChannel.Create(ctype);
                    var channelDataBit = reader.ReadChannelDataBits();
                    if (channel == null) continue;
                    channels[c] = channel;
                    channel.DataOffset = reader.Position / 4;
                    channel.FrameOffset = frameOffset;
                    channel.ReadHeader(reader);
                    channel.Track = channelDataBit >> 2;
                    channel.Index = channelDataBit & 3;
                    if (channel is Rsc8AnimChannelCachedQuaternion t7)//TODO: change how this works
                    {
                        t7.QuatIndex = t7.Index;
                        t7.Index = (channel.Type == Rsc8AnimChannelType.CachedQuaternion1) ? 3 : 4;
                    }
                    frameOffset += channel.FrameBits;
                    trackMax = Math.Max(trackMax, channel.Track);
                }
                reader.AlignChannelDataOffset(channelCount);
                channelLists[i] = channels;
            }

            for (int f = 0; f < FrameCount; f++)//read channel frame data
            {
                reader.BeginFrame(f);
                for (int i = 0; i < typeCount; i++)
                {
                    var channels = channelLists[i];
                    if (channels == null) continue;
                    for (int c = 0; c < channels.Length; c++)
                    {
                        var channel = channels[c];
                        channel?.ReadFrame(reader);
                    }
                }

                //var frameOffBit = reader.ChannelFrameOffset;// / 8;
                //var nextOffBit = (int)((FrameOffset + (FrameLength * (f + 1))) * 8);
                //var bitsrem = nextOffBit - frameOffBit;
                //if (bitsrem > 32)
                //{ }//no hit
                //else if (bitsrem != 0)
                //{
                //    var test = reader.ReadFrameBits(bitsrem);
                //    if (test != 0)
                //    { }//no hit
                //}

            }

            var trackCount = trackMax + 1;
            var tracks = new Rsc8AnimTrack[trackCount];
            foreach (var channelList in channelLists)
            {
                if (channelList == null) continue;
                foreach (var channel in channelList)
                {
                    if (channel == null) continue;
                    var ti = channel.Track;
                    var track = tracks[ti];
                    if (track == null)
                    {
                        track = new Rsc8AnimTrack();
                        tracks[ti] = track;
                    }
                    track.ChannelCount = Math.Max(track.ChannelCount, channel.Index + 1);
                }
            }
            foreach (var channelList in channelLists)
            {
                if (channelList == null) continue;
                foreach (var channel in channelList)
                {
                    if (channel == null) continue;
                    var track = tracks[channel.Track];
                    if (track.Channels == null)
                    {
                        track.Channels = new Rsc8AnimChannel[track.ChannelCount];
                    }
                    if (track.Channels[channel.Index] != null)
                    { }//sanity check - don't go here!
                    track.Channels[channel.Index] = channel;
                }
            }
            Tracks = tracks;


            int numPosRefs = RootPositionRefCount;
            int numRotRefs = RootRotationRefCount;
            if (numPosRefs > 0)
            {
                RootPositionRefs = new Rsc8AnimChannelRef[numPosRefs];
                for (int i = 0; i < numPosRefs; i++)
                {
                    RootPositionRefs[i] = reader.ReadChannelRef();
                }
            }
            if (numRotRefs > 0)
            {
                RootRotationRefs = new Rsc8AnimChannelRef[numRotRefs];
                for (int i = 0; i < numRotRefs; i++)
                {
                    RootRotationRefs[i] = reader.ReadChannelRef();
                }
            }


            ////sanity checking
            //var brem = Data.Length - reader.ChannelDataOffset;
            //if (brem != 0)
            //{
            //    var rembytes = reader.ReadChannelDataBytes(brem);
            //}
            //brem = (int)reader.FrameOffset - reader.Position;
            //if (brem != 0)
            //{
            //    if (channelLists[9] == null)
            //    { }
            //    else
            //    {
            //        var cnt = channelLists[9].Length;
            //        var test = brem / (float)cnt;
            //        var test2 = brem / (float)NumFrames;
            //        var remdat = new byte[brem];
            //        Buffer.BlockCopy(reader.Data, reader.Position, remdat, 0, brem);
            //    }
            //}

        }

        public void Pack()
        {
            if (Tracks == null) return;//this shouldn't happen...

            var writer = new Rsc8AnimSequenceWriter(FrameCount);
            var typeCount = (int)Rsc8AnimChannelType._Count;
            var channelLists = new List<Rsc8AnimChannel>[typeCount];

            for (int t = 0; t < Tracks.Length; t++)
            {
                var track = Tracks[t];
                if (track?.Channels == null) continue;
                for (int c = 0; c < track.Channels.Length; c++)
                {
                    var chan = track.Channels[c];
                    if (chan == null) continue;
                    int typeid = (int)chan.Type;
                    if ((typeid < 0) || (typeid >= typeCount))
                    { continue; }
                    var chanList = channelLists[typeid];
                    if (chanList == null)
                    {
                        chanList = new List<Rsc8AnimChannel>();
                        channelLists[typeid] = chanList;
                    }
                    if (chan is Rsc8AnimChannelCachedQuaternion accq)
                    {
                        chan.Index = accq.QuatIndex;//seems to have QuatIndex stored in there (for channelDataBit below)
                    }
                    chanList.Add(chan);
                }
            }

            for (int i = 0; i < typeCount; i++)
            {
                var channelList = channelLists[i];
                var channelCount = (ushort)(channelList?.Count ?? 0);
                writer.WriteChannelListData(channelCount);
                for (int c = 0; c < channelCount; c++)
                {
                    var channel = channelList[c];
                    var channelDataBit = (ushort)((channel?.Index ?? 0) + ((channel?.Track ?? 0) << 2));
                    writer.WriteChannelItemData(channelDataBit);
                    if (channel != null)
                    {
                        channel.DataOffset = writer.Position / 4;
                        channel?.WriteHeader(writer);
                    }
                }
                writer.AlignChannelItemData(channelCount, Tracks.Length);
            }

            for (int f = 0; f < FrameCount; f++)//write channel frame data
            {
                writer.BeginFrame(f);
                for (int i = 0; i < typeCount; i++)
                {
                    var channelList = channelLists[i];
                    var channelCount = (ushort)(channelList?.Count ?? 0);
                    for (int c = 0; c < channelCount; c++)
                    {
                        var channel = channelList[c];
                        channel?.WriteFrame(writer);
                    }
                }
                writer.EndFrame();
            }



            var frameOffset = 0;
            for (int i = 0; i < channelLists.Length; i++)
            {
                var chanList = channelLists[i];
                if (chanList == null) continue;
                for (int c = 0; c < chanList.Count; c++)
                {
                    var chan = chanList[c];
                    if (chan == null) continue;
                    chan.FrameOffset = frameOffset;
                    frameOffset += chan.FrameBits;
                }
            }



            UpdateRootMotionRefs();
            if (RootPositionRefs != null)
            {
                for (int i = 0; i < RootPositionRefs.Length; i++)
                {
                    writer.WriteChannelRef(RootPositionRefs[i]);
                }
            }
            if (RootRotationRefs != null)
            {
                for (int i = 0; i < RootRotationRefs.Length; i++)
                {
                    writer.WriteChannelRef(RootRotationRefs[i]);
                }
            }



            var mainData = writer.GetMainDataBytes();
            var frameData = writer.GetFrameDataBytes();
            var channelListData = writer.GetChannelListDataBytes();
            var channelItemData = writer.GetChannelItemDataBytes();

            var dataLen = mainData.Length + frameData.Length + channelListData.Length + channelItemData.Length;
            var data = new byte[dataLen];
            var curpos = 0;
            Buffer.BlockCopy(mainData, 0, data, 0, mainData.Length); curpos += mainData.Length;
            Buffer.BlockCopy(frameData, 0, data, curpos, frameData.Length); curpos += frameData.Length;
            Buffer.BlockCopy(channelListData, 0, data, curpos, channelListData.Length); curpos += channelListData.Length;
            Buffer.BlockCopy(channelItemData, 0, data, curpos, channelItemData.Length);



            //if (FrameLength != writer.FrameLength)
            //{ }
            //else if (Data != null)
            //{
            //    if (Data.Length != data.Length)
            //    {
            //        if ((channelLists[6]?.Count ?? 0) == 0)
            //        { }
            //    }
            //    else
            //    {
            //        for (int b = 0; b < Data.Length; b++)
            //        {
            //            if (Data[b] != data[b])
            //            {
            //                if ((channelLists[6]?.Count ?? 0) == 0)
            //                { }
            //                break;
            //            }
            //        }
            //    }
            //}



            Data = data;
            DataLength = (uint)data.Length;
            FrameOffset = (uint)mainData.Length;
            FrameLength = writer.FrameLength;
            ChunkSize = 10;// (writer.ChunkSize > 0) ? writer.ChunkSize : (byte)255; //RDR2: seems to always be 10?
            QuantizeFloatValueBits = GetQuantizeFloatValueBits();
            IndirectQuantizeFloatNumInts = GetIndirectQuantizeFloatNumInts();
            RootMotionRefCounts = (byte)((((uint)(RootPositionRefs?.Length ?? 0)) << 4) | ((uint)(RootRotationRefs?.Length ?? 0)));
            RootMotionRefsOffset = (uint)(BlockLength - (ulong)((RootPositionRefCount + RootRotationRefCount) * 6));
        }


        public void AssociateTrackChannels()//assigns Track and Index to all channels
        {
            if (Tracks == null) return;//this shouldn't happen...
            for (int t = 0; t < Tracks.Length; t++)
            {
                var track = Tracks[t];
                if (track?.Channels == null) continue;
                for (int c = 0; c < track.Channels.Length; c++)
                {
                    var chan = track.Channels[c];
                    if (chan == null) continue;
                    chan.Track = t;
                    chan.Index = c;
                }
            }
        }

        public ushort GetQuantizeFloatValueBits()
        {
            int b = 0;
            foreach (var track in Tracks)
            {
                if (track?.Channels == null) continue;
                foreach (var chan in track.Channels)
                {
                    if (chan == null) continue;
                    if (chan.Type == Rsc8AnimChannelType.QuantizeFloat)
                    {
                        var acqf = chan as Rsc8AnimChannelQuantizeFloat;
                        b += acqf.FrameBits;
                    }
                }
            }
            return (ushort)b;
        }
        public ushort GetIndirectQuantizeFloatNumInts()
        {
            int b = 0;
            foreach (var track in Tracks)
            {
                if (track?.Channels == null) continue;
                foreach (var chan in track.Channels)
                {
                    if (chan == null) continue;
                    if (chan.Type == Rsc8AnimChannelType.IndirectQuantizeFloat)
                    {
                        var acif = chan as Rsc8AnimChannelIndirectQuantizeFloat;
                        b += acif.NumInts + 5;
                    }
                }
            }
            return (ushort)b;
        }

        public void UpdateRootMotionRefs()
        {
            // OFFSETS -  [ChannelType], [Index], [DataIntOffset 0xFFFF], [FrameBitOffset 0xFFFF]

            var newPosRefs = new List<Rsc8AnimChannelRef>();
            var newRotRefs = new List<Rsc8AnimChannelRef>();

            for (int i = 0; i < Tracks.Length; i++)
            {
                var track = Tracks[i];
                if (track == null) continue;
                if (track.BoneId.TrackId == 5) //root position
                {
                    for (var c = 0; c < track.Channels?.Length; c++)
                    {
                        var chan = track.Channels[c];
                        if (chan == null) continue;
                        var newPosRef = new Rsc8AnimChannelRef()
                        {
                            ChannelType = (byte)chan.Type,
                            ChannelIndex = (byte)chan.RefIndex,
                            DataIntOffset = (ushort)chan.DataOffset,
                            FrameBitOffset = (ushort)chan.FrameOffset,
                        };
                        newPosRefs.Add(newPosRef);
                    }
                }
                if (track.BoneId.TrackId == 6) //root rotation
                {
                    for (var c = 0; c < track.Channels?.Length; c++)
                    {
                        var chan = track.Channels[c];
                        if (chan == null) continue;
                        var newRotRef = new Rsc8AnimChannelRef()
                        {
                            ChannelType = (byte)chan.Type,
                            ChannelIndex = (byte)chan.RefIndex,
                            DataIntOffset = (ushort)chan.DataOffset,
                            FrameBitOffset = (ushort)chan.FrameOffset,
                        };
                        newRotRefs.Add(newRotRef);
                    }
                }
            }


            int compare(Rsc8AnimChannelRef a, Rsc8AnimChannelRef b)
            {
                var v1 = a.ChannelType.CompareTo(b.ChannelType);
                if (v1 != 0) return v1;
                var v2 = a.ChannelIndex.CompareTo(b.ChannelIndex);
                if (v2 != 0) return v2;
                return 0;
            }
            newPosRefs.Sort((a, b) => { return compare(a, b); });
            newRotRefs.Sort((a, b) => { return compare(a, b); });


            //if (RootPositionRefs != null)
            //{
            //    if (RootPositionRefs.Length != newPosRefs.Count)
            //    { }
            //    else
            //    {
            //        for (int i = 0; i < RootPositionRefs.Length; i++)
            //        {
            //            var oldRef = RootPositionRefs[i];
            //            var newRef = newPosRefs[i];
            //            for (int b = 0; b < 6; b++)
            //            {
            //                if (oldRef.Bytes[b] != newRef.Bytes[b])
            //                { }
            //            }
            //        }
            //    }
            //}
            //if (RootRotationRefs != null)
            //{
            //    if (RootRotationRefs.Length != newRotRefs.Count)
            //    { }
            //    else
            //    {
            //        for (int i = 0; i < RootRotationRefs.Length; i++)
            //        {
            //            var oldRef = RootRotationRefs[i];
            //            var newRef = newRotRefs[i];
            //            for (int b = 0; b < 6; b++)
            //            {
            //                if (oldRef.Bytes[b] != newRef.Bytes[b])
            //                { }
            //            }
            //        }
            //    }
            //}


            RootPositionRefs = (newPosRefs.Count > 0) ? newPosRefs.ToArray() : null;
            RootRotationRefs = (newRotRefs.Count > 0) ? newRotRefs.ToArray() : null;


        }
    }
    public struct Rsc8AnimBoneId
    {
        public ushort BoneId;
        public byte TypeId;//0=Vector3, 1=Quaternion, 2=Float
        public byte TrackId;

        public override string ToString()
        {
            return $"{BoneId} : {TypeId} : {TrackId}";
        }
    }
    public struct Rsc8AnimChannelRef
    {
        public byte ChannelType;
        public byte ChannelIndex;
        public ushort DataIntOffset;
        public ushort FrameBitOffset;
    }

    public class Rsc8AnimSequenceReader
    {
        public byte[] Data;
        public ushort NumFrames;
        public byte ChunkSize; //stride of channel frame items (in frames)
        public int Position; //current byte that the main data reader is on
        public int Frame; //current frame that the reader is on
        public uint FrameOffset; //offset to frame data items / bytes
        public ushort FrameLength; //stride of frame data item
        public int ChannelListOffset;//offset to channel counts
        public int ChannelDataOffset;//offset to channel data/info ushorts
        public int ChannelFrameOffset;//offset to channel current frame data (in bits!)
        public int BitPosition; //for use with ReadBits()

        public Rsc8AnimSequenceReader(byte[] data, ushort numFrames, byte chunkSize, uint frameOffset, ushort frameLength)
        {
            Data = data;
            NumFrames = numFrames;
            ChunkSize = chunkSize;
            Position = 0;
            Frame = 0;
            FrameOffset = frameOffset;
            FrameLength = frameLength;
            ChannelListOffset = (int)FrameOffset + (FrameLength * NumFrames);
            ChannelDataOffset = ChannelListOffset + (((int)Rsc8AnimChannelType._Count) * 2);
            ChannelFrameOffset = 0;
        }

        public int ReadInt32()
        {
            int i = BufferUtil.ReadInt(Data, Position);
            Position += 4;
            return i;
        }
        public float ReadSingle()
        {
            float f = BufferUtil.ReadSingle(Data, Position);
            Position += 4;
            return f;
        }
        public Vector3 ReadVector3()
        {
            var v = BufferUtil.ReadVector3(Data, Position);
            Position += 12;
            return v;
        }

        private uint GetBits(int startBit, int length)
        {
            //dexyfex version that won't read too many bytes - probably won't perform as well
            if (startBit < 0)
            { return 0; } //something must have went wrong reading other data... happening in  fos_ep_1_p6-35.ycd
            int startByte = startBit / 8;
            int bitOffset = startBit % 8;
            uint result = 0;
            int shift = -bitOffset;
            int curByte = startByte;
            int bitsRemaining = length;
            while (bitsRemaining > 0)
            {
                var b = (curByte < Data.Length) ? (uint)Data[curByte++] : 0;
                var sb = (shift < 0) ? (b >> -shift) : (b << shift);
                var bm = ((1u << Math.Min(bitsRemaining, 8)) - 1u) << (Math.Max(shift, 0));
                var mb = (sb & bm);
                result += mb;
                bitsRemaining -= (8 + Math.Min(shift, 0));
                shift += 8;
            }
            return result;



            ////original calcium version - has issues near the end of the data from trying to read too many bytes.//
            //var mask = MaskTable[length];
            //var lowByte = BitConverter.ToUInt32(Data, (startBit / 32) * 4);
            //var highByte = BitConverter.ToUInt32(Data, ((startBit / 32) + 1) * 4);
            //var pair = ((ulong)highByte << 32) | lowByte;
            //var res = (uint)((pair >> (startBit % 32)) & mask);

            //if (result != res)//dexyfex sanity check
            //{ }
            //return res;
            //private static uint[] MaskTable = new uint[]
            //{
            //    0, 1, 3, 7, 0xF, 0x1F, 0x3F, 0x7F, 0xFF, 0x1FF, 0x3FF,
            //    0x7FF, 0xFFF, 0x1FFF, 0x3FFF, 0x7FFF, 0xFFFF, 0x1FFFF,
            //    0x3FFFF, 0x7FFFF, 0xFFFFF, 0x1FFFFF, 0x3FFFFF, 0x7FFFFF,
            //    0xFFFFFF, 0x1FFFFFF, 0x3FFFFFF, 0x7FFFFFF, 0xFFFFFFF,
            //    0x1FFFFFFF, 0x3FFFFFFF, 0x7FFFFFFF, 0xFFFFFFFF
            //};
        }
        public uint ReadBits(int length)
        {
            if (length == 0) return 0;
            uint bits = GetBits(BitPosition, length);
            BitPosition += length;
            return bits;
        }
        
        public ushort ReadChannelCount()
        {
            ushort channelCount = BufferUtil.ReadUshort(Data, ChannelListOffset);
            ChannelListOffset += 2;
            return channelCount;
        }
        public ushort ReadChannelDataBits()
        {
            ushort channelDataBit = BufferUtil.ReadUshort(Data, ChannelDataOffset);
            ChannelDataOffset += 2;
            return channelDataBit;
        }
        public byte[] ReadChannelDataBytes(int n)
        {
            var r = new byte[n];
            Buffer.BlockCopy(Data, ChannelDataOffset, r, 0, n);
            ChannelDataOffset += n;
            return r;
        }
        public Rsc8AnimChannelRef ReadChannelRef()
        {
            var r = BufferUtil.ReadStruct<Rsc8AnimChannelRef>(Data, ChannelDataOffset);
            ChannelDataOffset += 6;
            return r;
        }

        public void AlignChannelDataOffset(int channelCount)
        {
            int remainder = channelCount % 4;
            if (remainder > 0)
            {
                int addamt = (4 - remainder) * 2;
                ChannelDataOffset += addamt;
            }
        }

        public void BeginFrame(int f)
        {
            Frame = f;
            ChannelFrameOffset = (int)((FrameOffset + (FrameLength * f)) * 8);
        }
        public uint ReadFrameBits(int n)
        {
            uint b = GetBits(ChannelFrameOffset, n);
            ChannelFrameOffset += n;
            return b;
        }

    }
    public class Rsc8AnimSequenceWriter
    {
        public int ChannelListOffset;//offset to channel counts
        public int ChannelItemOffset;//offset to channel data/info ushorts
        public int ChannelFrameOffset;//offset to channel current frame data (in bits!)
        public int Position; //current byte that the main data reader is on
        public int Frame; //current frame that the reader is on
        public ushort NumFrames;
        public byte ChunkSize; //stride of channel frame items - starts at 0 and will be set to 64 if need be //RDR2: seems to always be 10?
        public ushort FrameLength; //stride of frame data item, calculated when ending frames
        MemoryStream ChannelListStream = new();
        MemoryStream ChannelItemStream = new();
        MemoryStream MainStream = new();
        BinaryWriter ChannelListWriter = null;
        BinaryWriter ChannelItemWriter = null;
        BinaryWriter MainWriter = null;
        public List<uint> ChannelFrameStream { get; private set; } = new List<uint>(); //frame bits stream.
        public List<uint[]> ChannelFrames { get; private set; } = new List<uint[]>();//bitstreams for each frame
        public List<uint> Bitstream { get; private set; } = new List<uint>(); //temporary bitstream, used from WriteBits()
        public int BitstreamPos { get; set; } = 0;

        public Rsc8AnimSequenceWriter(ushort numFrames)
        {
            Position = 0;
            Frame = 0;
            NumFrames = numFrames;
            ChunkSize = 10; //default 0 value means chunks not used //RDR2: seems to always be 10?
            ChannelListWriter = new BinaryWriter(ChannelListStream);
            ChannelItemWriter = new BinaryWriter(ChannelItemStream);
            MainWriter = new BinaryWriter(MainStream);
        }

        public void WriteChannelListData(ushort c)
        {
            ChannelListWriter.Write(c);
            ChannelListOffset += 2;
        }
        public void WriteChannelItemData(ushort c)
        {
            ChannelItemWriter.Write(c);
            ChannelItemOffset += 2;
        }
        public void AlignChannelItemData(int channelCount, int sequenceCount)
        {
            int remainder = channelCount % 4;
            if (remainder > 0)
            {
                ushort writeval = (ushort)(sequenceCount << 2);
                int addamt = (4 - remainder);
                for (int i = 0; i < addamt; i++)
                {
                    WriteChannelItemData(writeval);
                }
            }
        }
        public void WriteChannelItemDataBytes(byte[] data)
        {
            if (data?.Length > 0)
            {
                ChannelItemWriter.Write(data);
                ChannelItemOffset += data.Length;
            }
        }
        public void WriteChannelRef(Rsc8AnimChannelRef r)
        {
            var b = new byte[6];
            BufferUtil.WriteStruct(b, 0, ref r);
            ChannelItemWriter.Write(b);
            ChannelItemOffset += 6;
        }


        public void WriteInt32(int i)
        {
            MainWriter.Write(i);
            Position += 4;
        }
        public void WriteSingle(float f)
        {
            MainWriter.Write(f);
            Position += 4;
        }
        public void WriteVector3(Vector3 v)
        {
            MainWriter.Write(v.X);
            MainWriter.Write(v.Y);
            MainWriter.Write(v.Z);
            Position += 12;
        }

        public void BeginFrame(int f)
        {
            Frame = f;
            ChannelFrameStream.Clear();
            ChannelFrameOffset = 0;
        }
        public void WriteFrameBits(uint bits, int n)
        {
            WriteToBitstream(ChannelFrameStream, ChannelFrameOffset, bits, n);
            ChannelFrameOffset += n;
        }
        public void EndFrame()
        {
            FrameLength = Math.Max(FrameLength, (ushort)(ChannelFrameStream.Count * 4));
            ChannelFrames.Add(ChannelFrameStream.ToArray());
            ChannelFrameStream.Clear();
        }

        public int BitCount(uint bits)//could be static, but not for convenience
        {
            int bc = 0;
            for (int i = 0; i < 32; i++)
            {
                uint mask = 1u << i;
                if ((bits & mask) > 0) bc = (i + 1);
            }
            return bc;
        }
        public int BitCount(uint[] values)
        {
            uint maxValue = 0;
            for (int i = 0; i < values?.Length; i++)
            {
                maxValue = Math.Max(maxValue, values[i]);
            }
            return BitCount(maxValue);
        }


        public void ResetBitstream()
        {
            Bitstream.Clear();
            BitstreamPos = 0;
        }
        public void WriteBits(uint bits, int n)//write n bits to the bitstream.
        {
            WriteToBitstream(Bitstream, BitstreamPos, bits, n);
            BitstreamPos += n;
        }
        public void WriteBitstream()//write the contents of the bitstream (as uints) to the main writer
        {
            for (int i = 0; i < Bitstream.Count; i++)
            {
                MainWriter.Write(Bitstream[i]);
            }
            Position += (Bitstream.Count * 4);
        }


        private void WriteToBitstream(List<uint> stream, int offset, uint bits, int n)
        {
            if (stream == null) return;

            uint mask = (uint)((1L << n) - 1);
            uint masked = bits & mask;
            if (bits != masked)
            { }

            int soffset = offset % 32;
            int sindex = offset / 32;
            while (sindex >= stream.Count) stream.Add(0); //pad beginning of the stream
            uint sval = stream[sindex];
            uint sbits = bits << soffset;
            stream[sindex] = sval + sbits;

            int endbit = (soffset + n) - 32;
            if (endbit > 0)
            {
                int eindex = sindex + 1;
                while (eindex >= stream.Count) stream.Add(0);//pad end of stream
                int eoffset = 32 - soffset;
                uint eval = stream[eindex];
                uint ebits = bits >> eoffset;
                stream[eindex] = eval + ebits;
            }

        }


        public byte[] GetStreamData(MemoryStream ms)
        {
            var length = (int)ms.Length;
            var data = new byte[length];
            ms.Flush();
            ms.Position = 0;
            ms.Read(data, 0, length);
            return data;
        }
        public byte[] GetChannelListDataBytes()
        {
            return GetStreamData(ChannelListStream);
        }
        public byte[] GetChannelItemDataBytes()
        {
            return GetStreamData(ChannelItemStream);
        }
        public byte[] GetMainDataBytes()
        {
            return GetStreamData(MainStream);
        }
        public byte[] GetFrameDataBytes()
        {
            var ms = new MemoryStream();
            var bw = new BinaryWriter(ms);
            var frameUintCount = FrameLength / 4;
            for (int i = 0; i < ChannelFrames.Count; i++)
            {
                var frameData = ChannelFrames[i];
                for (int f = 0; f < frameUintCount; f++)
                {
                    bw.Write((f < frameData.Length) ? frameData[f] : 0);
                }
            }
            return GetStreamData(ms);
        }
    }

    public class Rsc8AnimTrack : MetaNode
    {
        public int ChannelCount;
        public Rsc8AnimChannel[] Channels;
        public Rsc8AnimBoneId BoneId;

        public void Read(MetaNodeReader reader)
        {
            Channels = reader.ReadNodeArray<Rsc8AnimChannel>("Channels", Rsc8AnimChannel.Create);
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteNodeArray("Channels", Channels);
        }


        public Vector4 EvaluateVector(int frame)
        {
            var v = Vector4.Zero;
            var c = 0;
            for (int i = 0; i < ChannelCount; i++)
            {
                var channel = Channels[i];
                if (channel == null) continue;
                switch (channel.Type)
                {
                    case Rsc8AnimChannelType.StaticFloat:
                    case Rsc8AnimChannelType.RawFloat:
                    case Rsc8AnimChannelType.QuantizeFloat:
                    case Rsc8AnimChannelType.IndirectQuantizeFloat:
                    case Rsc8AnimChannelType.LinearFloat:
                    case Rsc8AnimChannelType.IncrementalFloat:
                        v[c] = channel.EvaluateFloat(frame);
                        c++;
                        break;
                    case Rsc8AnimChannelType.StaticVector3:
                        channel.EvaluateVector(frame, c, ref v);
                        c += 3;
                        break;
                    case Rsc8AnimChannelType.StaticQuaternion:
                        channel.EvaluateVector(frame, c, ref v);
                        c += 4;
                        break;
                    case Rsc8AnimChannelType.CachedQuaternion1:
                    case Rsc8AnimChannelType.CachedQuaternion2:
                        channel.EvaluateVector(frame, c, ref v);
                        c++;
                        break;
                }
            }
            return v;
        }


        public override string ToString()
        {
            return $"{BoneId} : {ChannelCount} channels";
        }
    }

    public enum Rsc8AnimChannelType : int
    {
        StaticQuaternion = 0,
        StaticVector3 = 1,
        StaticFloat = 2,
        RawFloat = 3,
        QuantizeFloat = 4,
        IndirectQuantizeFloat = 5,
        LinearFloat = 6,
        CachedQuaternion1 = 7,
        CachedQuaternion2 = 8,
        IncrementalFloat = 9,
        _Count = 10,
    }
    public class Rsc8AnimChannel : MetaNode
    {
        public Rsc8AnimChannelType Type;
        public int Track;
        public int Index;
        public int DataOffset;
        public int FrameOffset;
        public int FrameBits;
        public virtual int RefIndex => Index;//used for root channel refs

        public virtual void ReadHeader(Rsc8AnimSequenceReader reader) { }
        public virtual void ReadFrame(Rsc8AnimSequenceReader reader) { }
        public virtual void WriteHeader(Rsc8AnimSequenceWriter writer) { }
        public virtual void WriteFrame(Rsc8AnimSequenceWriter writer) { }

        public virtual void Read(MetaNodeReader reader)
        {
        }
        public virtual void Write(MetaNodeWriter writer)
        {
            writer.WriteString("@type", Type.ToString());
        }

        public virtual float EvaluateFloat(int frame)
        {
            return 0;
        }
        public virtual void EvaluateVector(int frame, int c, ref Vector4 v)
        { }

        public static Rsc8AnimChannel Create(string typeName)
        {
            if (Enum.TryParse(typeName, out Rsc8AnimChannelType type))
            {
                return Create(type);
            }
            return null;
        }
        public static Rsc8AnimChannel Create(Rsc8AnimChannelType type)
        {
            switch (type)
            {
                case Rsc8AnimChannelType.StaticQuaternion: return new Rsc8AnimChannelStaticQuaternion();
                case Rsc8AnimChannelType.StaticVector3: return new Rsc8AnimChannelStaticVector3();
                case Rsc8AnimChannelType.StaticFloat: return new Rsc8AnimChannelStaticFloat();
                case Rsc8AnimChannelType.RawFloat: return new Rsc8AnimChannelRawFloat();
                case Rsc8AnimChannelType.QuantizeFloat: return new Rsc8AnimChannelQuantizeFloat();
                case Rsc8AnimChannelType.IndirectQuantizeFloat: return new Rsc8AnimChannelIndirectQuantizeFloat();
                case Rsc8AnimChannelType.LinearFloat: return new Rsc8AnimChannelLinearFloat();
                case Rsc8AnimChannelType.CachedQuaternion1: return new Rsc8AnimChannelCachedQuaternion(type);
                case Rsc8AnimChannelType.CachedQuaternion2: return new Rsc8AnimChannelCachedQuaternion(type);
                case Rsc8AnimChannelType.IncrementalFloat: return new Rsc8AnimChannelIncrementalFloat();
                default: return null;
            }
        }
    }
    public class Rsc8AnimChannelStaticQuaternion : Rsc8AnimChannel
    {
        public Vector4 Value;
        public Rsc8AnimChannelStaticQuaternion() { Type = Rsc8AnimChannelType.StaticQuaternion; }
        public override void ReadHeader(Rsc8AnimSequenceReader reader)
        {
            var xyz = reader.ReadVector3();
            Value = new Vector4(xyz, MathF.Sqrt(Math.Max(1.0f - xyz.LengthSquared(), 0.0f)));
        }
        public override void WriteHeader(Rsc8AnimSequenceWriter writer)
        {
            writer.WriteVector3(Value.XYZ());
        }
        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Value = reader.ReadVector4("Value");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteVector4("Value", Value);
        }
        public override void EvaluateVector(int frame, int c, ref Vector4 v)
        {
            if (c != 0) return;
            v = Value;
        }
    }
    public class Rsc8AnimChannelStaticVector3 : Rsc8AnimChannel
    {
        public Vector3 Value;
        public Rsc8AnimChannelStaticVector3() { Type = Rsc8AnimChannelType.StaticVector3; }
        public override void ReadHeader(Rsc8AnimSequenceReader reader)
        {
            Value = reader.ReadVector3();
        }
        public override void WriteHeader(Rsc8AnimSequenceWriter writer)
        {
            writer.WriteVector3(Value);
        }
        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Value = reader.ReadVector3("Value");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteVector3("Value", Value);
        }
        public override void EvaluateVector(int frame, int c, ref Vector4 v)
        {
            if (c == 0)
            {
                v.X = Value.X;
                v.Y = Value.Y;
                v.Z = Value.Z;
            }
            else if (c == 1)
            {
                v.Y = Value.X;
                v.Z = Value.Y;
                v.W = Value.Z;
            }
        }
    }
    public class Rsc8AnimChannelStaticFloat : Rsc8AnimChannel
    {
        public float Value;
        public Rsc8AnimChannelStaticFloat() { Type = Rsc8AnimChannelType.StaticFloat; }
        public override void ReadHeader(Rsc8AnimSequenceReader reader)
        {
            Value = reader.ReadSingle();
        }
        public override void WriteHeader(Rsc8AnimSequenceWriter writer)
        {
            writer.WriteSingle(Value);
        }
        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Value = reader.ReadSingle("Value");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteSingle("Value", Value);
        }
        public override float EvaluateFloat(int frame)
        {
            return Value;
        }
    }
    public class Rsc8AnimChannelRawFloat : Rsc8AnimChannel
    {
        public float[] Values;
        public Rsc8AnimChannelRawFloat() { Type = Rsc8AnimChannelType.RawFloat; FrameBits = 32; }
        public override void ReadHeader(Rsc8AnimSequenceReader reader)
        {
            Values = new float[reader.NumFrames];
        }
        public override void ReadFrame(Rsc8AnimSequenceReader reader)
        {
            uint bits = reader.ReadFrameBits(32);
            float v = BufferUtil.GetUintFloat(bits);
            Values[reader.Frame] = v;
        }
        public override void WriteFrame(Rsc8AnimSequenceWriter writer)
        {
            float v = Values[writer.Frame];
            var bits = BufferUtil.GetFloatUint(v);
            writer.WriteFrameBits(bits, 32);
        }
        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Values = reader.ReadSingleArray("Values");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteSingleArray("Values", Values);
        }
        public override float EvaluateFloat(int frame)
        {
            if (Values == null) return 0;
            return Values[frame % Values.Length];
        }
    }
    public class Rsc8AnimChannelQuantizeFloat : Rsc8AnimChannel
    {
        public float Quantum;
        public float Offset;
        public float[] Values;
        public uint[] ValueList;
        public Rsc8AnimChannelQuantizeFloat() { Type = Rsc8AnimChannelType.QuantizeFloat; }
        public override void ReadHeader(Rsc8AnimSequenceReader reader)
        {
            FrameBits = reader.ReadInt32();
            Quantum = reader.ReadSingle();
            Offset = reader.ReadSingle();
            Values = new float[reader.NumFrames];
            ValueList = new uint[reader.NumFrames];
        }
        public override void ReadFrame(Rsc8AnimSequenceReader reader)
        {
            uint bits = reader.ReadFrameBits(FrameBits);
            float val = (bits * Quantum) + Offset;
            Values[reader.Frame] = val;
            ValueList[reader.Frame] = bits;
        }
        public override void WriteHeader(Rsc8AnimSequenceWriter writer)
        {
            var valueCount = Values?.Length ?? 0;
            var valueList = new uint[valueCount];
            for (int i = 0; i < valueCount; i++)
            {
                var bits = GetQuanta(Values[i]);
                valueList[i] = bits;

                //if (ValueList != null) // ######### DEBUG TEST
                //{
                //    var testbits = ValueList[i];
                //    if (bits != testbits)
                //    { }
                //}
            }
            var valueBits = Math.Max(writer.BitCount(valueList), 1);
            //if ((valueBits != FrameBits)&&(ValueList!=null))
            //{ } // ######### DEBUG TEST
            FrameBits = valueBits;

            writer.WriteInt32(FrameBits);
            writer.WriteSingle(Quantum);
            writer.WriteSingle(Offset);
        }
        public override void WriteFrame(Rsc8AnimSequenceWriter writer)
        {
            uint bits = GetQuanta(Values[writer.Frame]);
            writer.WriteFrameBits(bits, FrameBits);
        }
        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Values = reader.ReadSingleArray("Values");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteSingleArray("Values", Values);
        }
        private uint GetQuanta(float v)
        {
            var q = (v - Offset) / Quantum;
            return (uint)(q + 0.5f);
            //return (uint)Math.Round(q, 0);//any better way?
        }
        public override float EvaluateFloat(int frame)
        {
            if (Values == null) return 0;
            return Values[frame % Values.Length];
        }
    }
    public class Rsc8AnimChannelIndirectQuantizeFloat : Rsc8AnimChannel
    {
        public int ValueBits;
        public int NumInts;
        public float Quantum;
        public float Offset;
        public float[] Values;
        public uint[] ValueList;
        public uint[] Frames;
        public Rsc8AnimChannelIndirectQuantizeFloat() { Type = Rsc8AnimChannelType.IndirectQuantizeFloat; }
        public override void ReadHeader(Rsc8AnimSequenceReader reader)
        {
            FrameBits = reader.ReadInt32();
            ValueBits = reader.ReadInt32();
            NumInts = reader.ReadInt32();
            Quantum = reader.ReadSingle();
            Offset = reader.ReadSingle();

            Frames = new uint[reader.NumFrames];

            var numValues0 = (NumInts * 32) / ValueBits;
            var numValues1 = (1u << FrameBits) - 1;
            var numValues = Math.Min(numValues0, numValues1); //any better way to calculate this?
            Values = new float[numValues];
            ValueList = new uint[numValues];
            reader.BitPosition = reader.Position * 8;
            for (int i = 0; i < numValues; i++)
            {
                uint bits = reader.ReadBits(ValueBits);
                Values[i] = (bits * Quantum) + Offset;
                ValueList[i] = bits;
            }
            reader.Position += NumInts * 4;


            //var endBit = bit + (NumInts * 32);
            //var valueList = new List<float>();
            //while (bit < endBit) // this actually seems to be reading too far.....
            //{
            //    valueList.Add((reader.GetBit(bit, ValueBits) * Quantum) + Offset);
            //    bit += ValueBits;
            //}
            //Values = valueList.ToArray();

            if (FrameBits < 2)
            { }
            if (ValueBits < 3)
            { }


        }
        public override void ReadFrame(Rsc8AnimSequenceReader reader)
        {
            Frames[reader.Frame] = reader.ReadFrameBits(FrameBits);
        }
        public override void WriteHeader(Rsc8AnimSequenceWriter writer)
        {
            var frameBits = Math.Max(writer.BitCount((uint)((Values?.Length ?? 1))), 2);// Math.Max(writer.BitCount(Frames), 2);
            //if ((frameBits != FrameBits)&&(ValueList!=null))
            //{ } // ######### DEBUG TEST
            FrameBits = frameBits;

            var valueCount = Values?.Length ?? 0;
            var valueList = new uint[valueCount];
            for (int i = 0; i < valueCount; i++)
            {
                var bits = GetQuanta(Values[i]);
                valueList[i] = bits;

                //if (ValueList != null) // ######### DEBUG TEST
                //{
                //    var testbits = ValueList[i];
                //    if (bits != testbits)
                //    { }
                //}
            }
            var valueBits = Math.Max(writer.BitCount(valueList), 3);
            //if ((valueBits != ValueBits)&&(ValueList!=null))
            //{ }// ######### DEBUG TEST
            ValueBits = valueBits;

            writer.ResetBitstream();
            for (int i = 0; i < valueCount; i++)
            {
                var u = valueList[i];
                writer.WriteBits(u, ValueBits);
            }

            NumInts = writer.Bitstream.Count;


            writer.WriteInt32(FrameBits);
            writer.WriteInt32(ValueBits);
            writer.WriteInt32(NumInts);
            writer.WriteSingle(Quantum);
            writer.WriteSingle(Offset);
            writer.WriteBitstream();

        }
        public override void WriteFrame(Rsc8AnimSequenceWriter writer)
        {
            writer.WriteFrameBits(Frames[writer.Frame], FrameBits);
        }
        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Values = reader.ReadSingleArray("Values");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteSingleArray("Values", Values);
        }
        private uint GetQuanta(float v)
        {
            var q = (v - Offset) / Quantum;
            return (uint)(q + 0.5f);
            //return (uint)Math.Round(q, 0);//any better way?
        }
        public override float EvaluateFloat(int frame)
        {
            if (Values == null) return 0;
            return Values[frame % Values.Length];
        }
    }
    public class Rsc8AnimChannelLinearFloat : Rsc8AnimChannel
    {
        private int NumInts;
        private int Counts;
        public float Quantum;
        public float Offset;
        private int Bit;    //chunks start bit
        private int Count1; //number of offset bits for each chunk 
        private int Count2; //number of value bits for each chunk
        private int Count3; //number of delta bits for each frame
        public float[] Values;
        public int[] ValueList;
        public Rsc8AnimChannelLinearFloat() { Type = Rsc8AnimChannelType.LinearFloat; }
        public override void ReadHeader(Rsc8AnimSequenceReader reader)
        {
            NumInts = reader.ReadInt32();
            Counts = reader.ReadInt32();
            Quantum = reader.ReadSingle();
            Offset = reader.ReadSingle();

            Bit = (reader.Position * 8);    //chunks start bit
            Count1 = Counts & 0xFF;         //number of offset bits for each chunk 
            Count2 = (Counts >> 8) & 0xFF;  //number of value bits for each chunk
            Count3 = (Counts >> 16) & 0xFF; //number of delta bits for each frame

            var streamLength = (reader.Data?.Length ?? 0) * 8;
            var numFrames = reader.NumFrames;
            var chunkSize = reader.ChunkSize;//64 or 255(-1?)
            var numChunks = (ushort)((chunkSize + numFrames - 1) / chunkSize);
            var deltaOffset = Bit + (numChunks * (Count1 + Count2));//base offset to delta bits

            reader.BitPosition = Bit;
            var chunkOffsets = new int[numChunks];
            var chunkValues = new int[numChunks];
            var frameValues = new float[numFrames];
            var frameBits = new int[numFrames];
            for (int i = 0; i < numChunks; i++)
            {
                chunkOffsets[i] = (Count1 > 0) ? (int)reader.ReadBits(Count1) : 0;
            }
            for (int i = 0; i < numChunks; i++)
            {
                chunkValues[i] = (Count2 > 0) ? (int)reader.ReadBits(Count2) : 0;
            }
            for (int i = 0; i < numChunks; i++)
            {
                var doffs = chunkOffsets[i] + deltaOffset;//bit offset for chunk deltas
                var value = chunkValues[i];//chunk start frame value
                var cframe = (i * chunkSize);//chunk start frame
                ////if ((reader.BitPosition != doffs))
                ////{ }
                reader.BitPosition = doffs;
                var inc = 0;
                for (int j = 0; j < chunkSize; j++)
                {
                    int frame = cframe + j;
                    if (frame >= numFrames) break;

                    frameValues[frame] = (value * Quantum) + Offset;
                    frameBits[frame] = value;

                    if ((j + 1) >= chunkSize) break;//that's the last frame in the chunk, don't go further

                    var delta = (Count3 != 0) ? (int)reader.ReadBits(Count3) : 0;
                    var so = reader.BitPosition;
                    var maxso = streamLength;//Math.Min(so + 32 - Count3, streamLength); // 
                    uint b = 0;
                    while (b == 0)  // scan for a '1' bit
                    {
                        b = reader.ReadBits(1);
                        if (reader.BitPosition >= maxso)
                        { break; } //trying to read more than 32 bits, or end of data... don't get into an infinite loop..!
                    }
                    delta |= ((reader.BitPosition - so - 1) << Count3); //add the found bit onto the delta. (position-so-1) is index of found bit 
                    if (delta != 0)
                    {
                        var sign = reader.ReadBits(1);
                        if (sign == 1)
                        {
                            delta = -delta;
                        }
                    }
                    inc += delta;
                    value += inc;
                }
            }
            Values = frameValues;
            ValueList = frameBits;

            //for (int i = 1; i < numChunks; i++)
            //{
            //    if ((chunkOffsets[i] <= chunkOffsets[i - 1]) && (i != numChunks - 1))
            //    { break; }//what's going on here? chunks not in order..? only seems to affect the final chunks?
            //}


            reader.Position -= 16;//TODO: fix this?
            reader.Position += NumInts * 4;
        }
        public override void WriteHeader(Rsc8AnimSequenceWriter writer)
        {
            //TODO: fix this!
            var numFrames = writer.NumFrames;
            var numChunks = (ushort)((64 + numFrames - 1) / 64);//default value, if chunks used, chunkSize is always 64!
            byte chunkSize = 10;// 64; //seems to always be 64 for this //RDR2: seems to always be 10? but this channel type not used anyway?
            if (writer.ChunkSize != chunkSize)
            { writer.ChunkSize = chunkSize; }

            var valueCount = Values?.Length ?? 0;
            var valueList = new int[valueCount];
            for (int i = 0; i < valueCount; i++)
            {
                var bits = GetQuanta(Values[i]);
                valueList[i] = bits;

                //if (ValueList != null) // ######### DEBUG TEST
                //{
                //    var testbits = ValueList[i];
                //    if (bits != testbits)
                //    { }
                //}
            }


            var chunkOffsets = new uint[numChunks];
            var chunkValues = new uint[numChunks];
            var chunkDeltas = new int[numChunks][];
            var chunkDeltaBits = new uint[numFrames];
            for (int i = 0; i < numChunks; i++)
            {
                var cframe = (i * chunkSize);//chunk start frame
                var cvalue = (cframe < valueCount) ? valueList[cframe] : valueList[0];
                var cdeltas = new int[chunkSize];
                var cinc = 0;
                chunkValues[i] = (uint)cvalue;
                chunkDeltas[i] = cdeltas;
                for (int j = 1; j < chunkSize; j++)
                {
                    int frame = cframe + j;
                    if (frame >= numFrames) break;
                    var value = valueList[frame];
                    var inc = value - cvalue;
                    var delta = inc - cinc;
                    var deltaa = (uint)Math.Abs(delta);
                    cinc = inc;
                    cvalue = value;
                    cdeltas[j] = delta;
                    chunkDeltaBits[frame] = deltaa;
                }
            }
            Count3 = writer.BitCount(chunkDeltaBits); //number of delta bits for each frame
            uint coffset = 0;
            for (int i = 0; i < numChunks; i++)
            {
                chunkOffsets[i] = coffset;
                var cdeltas = chunkDeltas[i];
                for (int j = 1; j < chunkSize; j++)
                {
                    var delta = cdeltas[j];
                    coffset += (uint)Count3 + ((delta < 0) ? 2u : 1u);
                }
            }
            Count1 = writer.BitCount(chunkOffsets); //number of offset bits for each chunk
            Count2 = writer.BitCount(chunkValues); //number of value bits for each chunk



            writer.ResetBitstream();
            if (Count1 > 0) ////write chunk delta offsets
            {
                for (int i = 0; i < numChunks; i++)
                {
                    writer.WriteBits(chunkOffsets[i], Count1);
                }
            }
            if (Count2 > 0) ////write chunk start values
            {
                for (int i = 0; i < numChunks; i++)
                {
                    writer.WriteBits(chunkValues[i], Count2);
                }
            }
            for (int i = 0; i < numChunks; i++) ////write chunk frame deltas
            {
                var cdeltas = chunkDeltas[i];
                for (int j = 1; j < chunkSize; j++)
                {
                    var delta = cdeltas[j];
                    var deltaa = (uint)Math.Abs(delta);
                    writer.WriteBits(deltaa, Count3);
                    writer.WriteBits(1, 1);//"stop" bit
                    if (delta < 0)
                    {
                        writer.WriteBits(1, 1);//sign bit
                    }
                }
            }


            Counts = Count1 & 0xFF;
            Counts += (Count2 & 0xFF) << 8;
            Counts += (Count3 & 0xFF) << 16;
            NumInts = 4 + writer.Bitstream.Count;

            writer.WriteInt32(NumInts);
            writer.WriteInt32(Counts);
            writer.WriteSingle(Quantum);
            writer.WriteSingle(Offset);
            writer.WriteBitstream();
        }
        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Values = reader.ReadSingleArray("Values");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteSingleArray("Values", Values);
        }
        private int GetQuanta(float v)
        {
            var q = (v - Offset) / Quantum;
            return (int)(q + 0.5f);
            //return (uint)Math.Round(Math.Max(q, 0));//any better way?
        }
        public override float EvaluateFloat(int frame)
        {
            if (Values == null) return 0;
            return Values[frame % Values.Length];
        }
    }
    public class Rsc8AnimChannelCachedQuaternion : Rsc8AnimChannel
    {
        public int QuatIndex;
        public Rsc8AnimChannelCachedQuaternion(Rsc8AnimChannelType type) { Type = type; }
        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            QuatIndex = reader.ReadInt32("QuatIndex");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteInt32("QuatIndex", QuatIndex);
        }
        public override void EvaluateVector(int frame, int c, ref Vector4 v)
        {
        }
    }
    public class Rsc8AnimChannelIncrementalFloat : Rsc8AnimChannel
    {
        private int NumInts;
        private int Counts;
        public float Quantum;
        public float Offset;
        private int Bit;    //chunks start bit
        private int Count1; //number of offset bits for each chunk 
        private int Count2; //number of value bits for each chunk
        private int Count3; //???? //number of delta bits for each frame
        public float[] ChunkVals;
        public float[] Values;
        public uint[] ValueList;
        public Rsc8AnimChannelIncrementalFloat() { Type = Rsc8AnimChannelType.IncrementalFloat; }
        public override void ReadHeader(Rsc8AnimSequenceReader reader)
        {
            //######TODO!!!!!######
            var startPos = reader.Position;
            NumInts = reader.ReadInt32();
            Counts = reader.ReadInt32();
            Quantum = reader.ReadSingle();
            Offset = reader.ReadSingle();

            Bit = (reader.Position * 8);    //chunks start bit
            Count1 = Counts & 0xFF;         //number of offset bits for each chunk 
            Count2 = (Counts >> 8) & 0xFF;  //number of value bits for each chunk
            Count3 = (Counts >> 16) & 0xFF; //???? //number of delta bits for each frame
            //if (((Counts >> 24) & 0xFF) != 0)
            //{ }//no hit

            var streamLength = (reader.Data?.Length ?? 0) * 8;
            var numFrames = reader.NumFrames;
            var chunkSize = 64;// reader.ChunkSize;//64 or 255(-1?)
            var numChunks = (ushort)((chunkSize + numFrames - 1) / chunkSize);
            var deltaOffset = Bit + (numChunks * (Count1 + Count2));//base offset to delta bits


            //var rpos = reader.Position;
            //var alldata = new int[NumInts - 4];
            //for (int i = 0; i < alldata.Length; i++)
            //{
            //    alldata[i] = reader.ReadInt32();
            //}
            //reader.Position = rpos;
            //var hsiz = ((numChunks * (Count1)) / 32).ToString();
            //var hsiz2 = ((numChunks * (Count1 + Count2)) / 32).ToString();
            var totbits = ((NumInts - 4) * 32) - (numChunks * (Count1 + Count2));

            reader.BitPosition = Bit;
            var chunkOffsets = new int[numChunks];
            var chunkValues = new uint[numChunks];
            var chunkValuesf = new float[numChunks];
            //var chunkValues2 = new uint[8,numChunks];
            //var chunkValues3 = new uint[numChunks];
            //var chunkValues4 = new uint[numChunks];
            var frameValues = new float[numFrames];
            var frameBits = new uint[numFrames];
            for (int i = 0; i < numChunks; i++)//these seem ok, but what are they pointing at?
            {
                chunkOffsets[i] = (int)reader.ReadBits(Count1);
            }
            for (int i = 0; i < numChunks; i++)//these seem maybe ok?
            {
                chunkValues[i] = reader.ReadBits(Count2);
                chunkValuesf[i] = (chunkValues[i] * Quantum) + Offset;
            }


            //for (int i = 0; i < numChunks*8; i++)
            //{
            //    chunkValues2[i/numChunks,i%numChunks] = reader.ReadBits(Count2);
            //}
            var totbits2 = ((NumInts - 4) * 32) - (numChunks * (Count1 + Count2*8));
            var offsetrange = chunkOffsets[numChunks - 1] - chunkOffsets[0];
            var offsetfac = totbits2 / (float)offsetrange;



            for (int i = 0; i < numChunks; i++)
            {
                var doffs = chunkOffsets[i] + deltaOffset;//bit offset for chunk deltas
                var value = chunkValues[i];//chunk start frame value
                var cframe = (i * chunkSize);//chunk start frame
                ////if ((reader.BitPosition != doffs))
                ////{ }
                reader.BitPosition = doffs;
                //var inc = 0;
                for (int j = 0; j < chunkSize; j++)
                {
                    int frame = cframe + j;
                    if (frame >= numFrames) break;
                    frameValues[frame] = (value * Quantum) + Offset;
                    frameBits[frame] = value;
                    if ((j + 1) >= chunkSize) break;//that's the last frame in the chunk, don't go further

                    //if (j == 0)
                    //{
                    //    chunkValues2[i] = reader.ReadBits(Count2);
                    //    chunkValues3[i] = reader.ReadBits(Count2);
                    //    chunkValues4[i] = reader.ReadBits(Count2);
                    //}


                    //var delta = (int)reader.ReadBits(Count3);
                    //var so = reader.BitPosition;
                    //var maxso = streamLength;//Math.Min(so + 32 - Count3, streamLength); // 
                    //uint b = 0;
                    //while (b == 0)  // scan for a '1' bit
                    //{
                    //    b = reader.ReadBits(1);
                    //    if (reader.BitPosition >= maxso)
                    //    { break; } //trying to read more than 32 bits, or end of data... don't get into an infinite loop..!
                    //}
                    //delta |= ((reader.BitPosition - so - 1) << Count3); //add the found bit onto the delta. (position-so-1) is index of found bit 
                    //if (delta != 0)
                    //{
                    //    var sign = reader.ReadBits(1);
                    //    if (sign == 1)
                    //    {
                    //        delta = -delta;
                    //    }
                    //}
                    //inc += delta;
                    //value += inc;


                }
            }
            Values = frameValues;
            ValueList = frameBits;
            ChunkVals = chunkValuesf;

            //////for (int i = 1; i < numChunks; i++)
            //////{
            //////    if ((chunkOffsets[i] <= chunkOffsets[i - 1]) && (i != numChunks - 1))
            //////    { break; }//what's going on here? chunks not in order..? only seems to affect the final chunks?
            //////}


            reader.Position = startPos + (NumInts * 4);


        }
        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Values = reader.ReadSingleArray("Values");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteSingleArray("Values", Values);
        }
        public override float EvaluateFloat(int frame)
        {
            if (Values == null) return 0;
            return Values[frame % Values.Length];
        }
    }


    public class Rsc8Clip : AnimationClip, Rsc8Block
    {
        public virtual ulong BlockLength => 0x68;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        public ulong Unknown_00h;//0
        public ulong Unknown_08h;//0
        public ulong Unknown_10h = 1;//1  //probably usage count
        public ulong Unknown_18h = 0x50000000;//0x50000000  owner pointer?
        public Rsc8ClipType Type;
        public uint Unknown_24h;//0
        public Rsc8StrA NameRef;
        public uint Signature;//?
        public uint Unknown_3Ch;//0,1  //flag?
        public Rsc8Ptr<Rsc8ClipTagList> TagList;
        public Rsc8Ptr<Rsc8ClipPropertyMap> PropertyMap;
        public ulong Unknown_50h;//0
        public ulong Unknown_58h;//0
        public ulong Unknown_60h;//0

        public JenkHash NameHash;//used by the parent clip dictionary
        public JenkHash DictHash;

        public virtual void Read(Rsc8DataReader reader)
        {
            Unknown_00h = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            Unknown_10h = reader.ReadUInt64();
            Unknown_18h = reader.ReadUInt64();
            Type = (Rsc8ClipType)reader.ReadUInt32();
            Unknown_24h = reader.ReadUInt32();
            NameRef = reader.ReadStrA();
            Signature = (JenkHash)reader.ReadUInt32();
            Unknown_3Ch = reader.ReadUInt32();
            TagList = reader.ReadPtr<Rsc8ClipTagList>();
            PropertyMap = reader.ReadPtr<Rsc8ClipPropertyMap>();
            Unknown_50h = reader.ReadUInt64();
            Unknown_58h = reader.ReadUInt64();
            Unknown_60h = reader.ReadUInt64();

            Name = NameRef.Value ?? "";
            JenkIndex.Ensure(Path.GetFileNameWithoutExtension(Name), "RDR2");
            JenkIndex.Ensure(Path.GetFileName(Path.GetDirectoryName(Name)), "RDR2");

            if (Unknown_00h != 0)
            { }
            if (Unknown_08h != 0)
            { }
            if (Unknown_10h != 1)
            { }
            if (Unknown_18h != 0x50000000)
            { }
            if (Unknown_24h != 0)
            { }
            switch (Unknown_3Ch)
            {
                case 0:
                case 1:
                    break;
                default:
                    break;
            }
            if (Unknown_50h != 0)
            { }
            if (Unknown_58h != 0)
            { }
            if (Unknown_60h != 0)
            { }
        }
        public virtual void Write(Rsc8DataWriter writer)
        {
            NameRef = new(Name);

            writer.WriteUInt64(Unknown_00h);
            writer.WriteUInt64(Unknown_08h);
            writer.WriteUInt64(Unknown_10h);
            writer.WriteUInt64(Unknown_18h);
            writer.WriteUInt32((uint)Type);
            writer.WriteUInt32(Unknown_24h);
            writer.WriteStrA(NameRef);
            writer.WriteUInt32(Signature);
            writer.WriteUInt32(Unknown_3Ch);
            writer.WritePtr(TagList);
            writer.WritePtr(PropertyMap);
            writer.WriteUInt64(Unknown_50h);
            writer.WriteUInt64(Unknown_58h);
            writer.WriteUInt64(Unknown_60h);
        }

        public override void Read(MetaNodeReader reader)
        {
            Name = reader.ReadString("Name");
            DictHash = new(reader.ReadString("Dict"));
            Signature = reader.ReadUInt32("Signature");
            Unknown_3Ch = reader.ReadUInt32("Unknown_3C");
            TagList = new(new(this, (reader.ReadNodeArray<Rsc8ClipTag>("Tags"))));
            PropertyMap = new(new(this, reader.ReadNodeArray<Rsc8ClipProperty>("Properties")));

            NameHash = new JenkHash(Path.GetFileNameWithoutExtension(Name));
            JenkIndex.Ensure(Path.GetFileNameWithoutExtension(Name), "RDR2");
            JenkIndex.Ensure(Path.GetFileName(Path.GetDirectoryName(Name)), "RDR2");
        }
        public override void Write(MetaNodeWriter writer)
        {
            writer.WriteString("@type", Type.ToString());
            writer.WriteString("Name", Name);
            writer.WriteString("Dict", DictHash.ToString());
            if (Signature != 0) writer.WriteUInt32("Signature", Signature);
            if (Unknown_3Ch != 0) writer.WriteUInt32("Unknown_3C", Unknown_3Ch);
            writer.WriteNodeArray("Tags", TagList.Item?.Tags.Items);
            writer.WriteNodeArray("Properties", PropertyMap.Item?.Properties);
        }

        public static Rsc8Clip Create(string typeName)
        {
            if (Enum.TryParse(typeName, out Rsc8ClipType type))
            {
                return Create(type);
            }
            return null;
        }
        public static Rsc8Clip Create(Rsc8DataReader reader)
        {
            reader.Position += 32;
            var type = (Rsc8ClipType)reader.ReadByte();
            reader.Position -= 33;
            return Create(type);
        }
        public static Rsc8Clip Create(Rsc8ClipType type)
        {
            switch (type)
            {
                case Rsc8ClipType.Single: return new Rsc8ClipSingle();
                case Rsc8ClipType.Multi: return new Rsc8ClipMulti();
                default: return null; // throw new Exception("Unknown clip type");
            }
        }

        public override string ToString()
        {
            return Name;
        }
    }
    public class Rsc8ClipSingle : Rsc8Clip
    {
        public override ulong BlockLength => 0xA0;
        public Rsc8Ptr<Rsc8Anim> AnimationRef;
        public JenkHash AnimationHash;
        public uint Unknown_74h;//0
        public ulong Unknown_78h;//0
        public ulong Unknown_80h;//0
        public ulong Unknown_88h;//0
        //public float StartTime; //inherited from AnimationClip
        //public float EndTime; //inherited from AnimationClip
        //public float Speed; //inherited from AnimationClip
        public uint Unknown_9Ch;//0

        public Rsc8ClipSingle()
        {
            Type = Rsc8ClipType.Single;
        }

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            AnimationRef = reader.ReadPtr<Rsc8Anim>();
            AnimationHash = reader.ReadUInt32();
            Unknown_74h = reader.ReadUInt32();
            Unknown_78h = reader.ReadUInt64();
            Unknown_80h = reader.ReadUInt64();
            Unknown_88h = reader.ReadUInt64();
            StartTime = reader.ReadSingle();
            EndTime = reader.ReadSingle();
            Speed = reader.ReadSingle();
            Unknown_9Ch = reader.ReadUInt32();

            Animation = AnimationRef.Item;

            if (Unknown_74h != 0)
            { }
            if (Unknown_78h != 0)
            { }
            if (Unknown_80h != 0)
            { }
            if (Unknown_88h != 0)
            { }
            if (Unknown_9Ch != 0)
            { }

            //if (AnimationHash != JenkHash.GenHash(Path.GetFileNameWithoutExtension(AnimationRef.Item?.Name??"")))
            //{ }//no hit
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WritePtr(AnimationRef);
            writer.WriteUInt32(AnimationHash);
            writer.WriteUInt32(Unknown_74h);
            writer.WriteUInt64(Unknown_78h);
            writer.WriteUInt64(Unknown_80h);
            writer.WriteUInt64(Unknown_88h);
            writer.WriteSingle(StartTime);
            writer.WriteSingle(EndTime);
            writer.WriteSingle(Speed);
            writer.WriteUInt32(Unknown_9Ch);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            AnimationHash = new(reader.ReadString("Animation"));
            StartTime = reader.ReadSingle("StartTime");
            EndTime = reader.ReadSingle("EndTime");
            Speed = reader.ReadSingle("Speed");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteString("Animation", AnimationHash.ToString());
            writer.WriteSingle("StartTime", StartTime);
            writer.WriteSingle("EndTime", EndTime);
            writer.WriteSingle("Speed", Speed);
        }
    }
    public class Rsc8ClipMulti : Rsc8Clip
    {
        public override ulong BlockLength => 0x90;
        public Rsc8Lst<Rsc8ClipMultiPart> Parts;
        public float Duration;//all the parts' durations total to this
        public uint Unknown_7Ch;//0
        public ulong Unknown_80h;//0
        public ulong Unknown_88h;//0

        public Rsc8ClipMulti()
        {
            Type = Rsc8ClipType.Multi;
        }

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            Parts = reader.ReadLst<Rsc8ClipMultiPart>();
            Duration = reader.ReadSingle();
            Unknown_7Ch = reader.ReadUInt32();
            Unknown_80h = reader.ReadUInt64();
            Unknown_88h = reader.ReadUInt64();


            if (Unknown_7Ch != 0)
            { }
            if (Unknown_80h != 0)
            { }
            if (Unknown_88h != 0)
            { }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteLst(Parts);
            writer.WriteSingle(Duration);
            writer.WriteUInt32(Unknown_7Ch);
            writer.WriteUInt64(Unknown_80h);
            writer.WriteUInt64(Unknown_88h);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Parts = new(reader.ReadNodeArray<Rsc8ClipMultiPart>("Parts"));

            var d = 0f;
            if (Parts.Items != null)
            {
                foreach (var part in Parts.Items)
                {
                    d += part.Duration;
                }
            }
            Duration = d;
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteNodeArray("Parts", Parts.Items);
        }
    }
    public class Rsc8ClipMultiPart : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x18;
        public Rsc8Lst<Rsc8ClipMultiClip> Clips;
        public float Duration;
        public uint Unknown_14h;//0

        public override void Read(Rsc8DataReader reader)
        {
            Clips = reader.ReadLst<Rsc8ClipMultiClip>();
            Duration = reader.ReadSingle();
            Unknown_14h = reader.ReadUInt32();//0

            if (Unknown_14h != 0)
            { }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteLst(Clips);
            writer.WriteSingle(Duration);
            writer.WriteUInt32(Unknown_14h);
        }

        public void Read(MetaNodeReader reader)
        {
            Duration = reader.ReadSingle("Duration");
            Clips = new(reader.ReadNodeArray<Rsc8ClipMultiClip>("Clips"));
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteSingle("Duration", Duration);
            writer.WriteNodeArray("Clips", Clips.Items);
        }
    }
    public class Rsc8ClipMultiClip : AnimationClip, Rsc8Block
    {
        public ulong BlockLength => 0x38;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        public Rsc8Ptr<Rsc8Anim> AnimationRef;
        public JenkHash AnimationHash;
        public uint Unknown_0Ch;//0
        public Rsc8Arr<Vector4> Unknown_10h;
        public ulong Unknown_20h;//0
        //public float StartTime;//inherited from AnimationClip
        //public float EndTime;//inherited from AnimationClip
        //public float Speed;//inherited from AnimationClip
        public uint Unknown_34h;//0

        public void Read(Rsc8DataReader reader)
        {
            AnimationRef = reader.ReadPtr<Rsc8Anim>();
            AnimationHash = reader.ReadUInt32();
            Unknown_0Ch = reader.ReadUInt32();
            Unknown_10h = reader.ReadArr<Vector4>();
            Unknown_20h = reader.ReadUInt64();
            StartTime = reader.ReadSingle();
            EndTime = reader.ReadSingle();
            Speed = reader.ReadSingle();
            Unknown_34h = reader.ReadUInt32();

            Animation = AnimationRef.Item;

            if (Unknown_0Ch != 0)
            { }
            if (Unknown_20h != 0)
            { }
            if (Unknown_34h != 0)
            { }

            //if (AnimationRef.Item != null)
            //{
            //    if (AnimationHash != JenkHash.GenHash(Path.GetFileNameWithoutExtension(AnimationRef.Item?.Name ?? "")))
            //    { }//no hit
            //}
        }
        public void Write(Rsc8DataWriter writer)
        {
            writer.WritePtr(AnimationRef);
            writer.WriteUInt32(AnimationHash);
            writer.WriteUInt32(Unknown_0Ch);
            writer.WriteArr(Unknown_10h);
            writer.WriteUInt64(Unknown_20h);
            writer.WriteSingle(StartTime);
            writer.WriteSingle(EndTime);
            writer.WriteSingle(Speed);
            writer.WriteUInt32(Unknown_34h);
        }

        public override void Read(MetaNodeReader reader)
        {
            AnimationHash = new(reader.ReadString("Animation"));
            StartTime = reader.ReadSingle("StartTime");
            EndTime = reader.ReadSingle("EndTime");
            Speed = reader.ReadSingle("Speed");
            Unknown_10h = new(reader.ReadVector4Array("Unknown_10"));
        }
        public override void Write(MetaNodeWriter writer)
        {
            writer.WriteString("Animation", AnimationHash.ToString());
            writer.WriteSingle("StartTime", StartTime);
            writer.WriteSingle("EndTime", EndTime);
            writer.WriteSingle("Speed", Speed);
            if (Unknown_10h.Items != null) writer.WriteVector4Array("Unknown_10", Unknown_10h.Items);
        }
    }
    public enum Rsc8ClipType : uint
    {
        Single = 1,
        Multi = 2,
    }


    public class Rsc8ClipPropertyOwner : Rsc8BlockBase //base class for blocks that can own a Rsc8ClipProperty
    {
        public override ulong BlockLength => 0x30;
        public override void Read(Rsc8DataReader reader)
        {
        }
        public override void Write(Rsc8DataWriter writer)
        {
        }
    }
    public class Rsc8ClipPropertyMap : Rsc8ClipPropertyOwner
    {
        public override ulong BlockLength => 0x30;
        public ulong Unknown_00h;//0
        public ulong Unknown_08h;//0
        public ulong OwnerPtr;
        public Rsc8PtrArr<Rsc8ClipPropertyMapItem> Items;
        public uint ItemsCount;
        public uint Flags = 0x01000000;
        public Rsc8ClipProperty[] Properties => Rsc8DataMap.Flatten(Items.Items, e => e?.Property.Item).ToArray();
        public object Owner;//used when saving to update the OwnerPtr - can be any Rsc8Block

        public Rsc8ClipPropertyMap()
        { }
        public Rsc8ClipPropertyMap(object owner, Rsc8ClipProperty[] items)
        {
            Owner = owner;
            var entries = new List<Rsc8ClipPropertyMapItem>();
            foreach (var item in items)
            {
                item.Owner = new((owner == null) ? this : null);
                item.Type = Rsc8ClipPropertyType.Property;
                var entry = new Rsc8ClipPropertyMapItem();
                entry.Hash = item?.Name ?? 0;
                entry.Property = new(item);
                entries.Add(entry);
            }
            if (entries.Count > 0)
            {
                var newlst = Rsc8DataMap.Build(entries, false, false);
                Items = new Rsc8PtrArr<Rsc8ClipPropertyMapItem>(newlst.ToArray()) { Capacity = 0 };
            }
            else
            {
                Items = new(new Rsc8ClipPropertyMapItem[11]) { Capacity = 0 };
            }
            ItemsCount = (uint)entries.Count;
        }

        public override void Read(Rsc8DataReader reader)
        {
            Unknown_00h = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            OwnerPtr = reader.ReadUInt64();
            Items = reader.ReadPtrArr<Rsc8ClipPropertyMapItem>();
            ItemsCount = reader.ReadUInt32();
            Flags = reader.ReadUInt32();

            if (Unknown_00h != 0)
            { }
            if (Unknown_08h != 0)
            { }
            if ((ItemsCount == 0) && (Flags != 0))
            { }
            if ((ItemsCount != 0) && (Flags != 0x01000000))
            { }

            //var properties = Properties;
            //if (properties != null)
            //{
            //    foreach (var p in properties)
            //    {
            //        if (p.Owner.Item == null)
            //        {
            //            if (Owner.Item == null)
            //            { }//no hit
            //        }
            //        else
            //        {
            //            if (Owner.Item != null)
            //            { }//no hit
            //        }
            //        if ((p.Owner.Item != null)&&(p.Owner.Item != this))
            //        { }//no hit
            //        if (p.Type != Rsc8ClipPropertyType.Property)
            //        { }//no hit
            //    }
            //}
        }
        public override void Write(Rsc8DataWriter writer)
        {
            Flags = (ItemsCount == 0) ? 0u : 0x01000000;

            writer.WriteUInt64(Unknown_00h);
            writer.WriteUInt64(Unknown_08h);
            writer.WritePtrEmbed(Owner, Owner, 0);
            writer.WritePtrArr(Items);
            writer.WriteUInt32(ItemsCount);
            writer.WriteUInt32(Flags);
        }
    }
    public class Rsc8ClipPropertyMapItem : Rsc8BlockBase, Rsc8DataMapEntry<Rsc8ClipPropertyMapItem>
    {
        public override ulong BlockLength => 0x20;
        public uint MapKey { get => Hash; set => Hash = value; }
        public Rsc8ClipPropertyMapItem MapNext { get => Next.Item; set => Next = new(value); }
        public JenkHash Hash;
        public uint Unknown_04h;//0
        public Rsc8Ptr<Rsc8ClipProperty> Property;
        public Rsc8Ptr<Rsc8ClipPropertyMapItem> Next;
        public ulong Unknown_18h;//0

        public override void Read(Rsc8DataReader reader)
        {
            Hash = reader.ReadUInt32();
            Unknown_04h = reader.ReadUInt32();
            Property = reader.ReadPtr<Rsc8ClipProperty>();
            Next = reader.ReadPtr<Rsc8ClipPropertyMapItem>();
            Unknown_18h = reader.ReadUInt64();

            if (Unknown_04h != 0)
            { }
            if (Unknown_18h != 0)
            { }

            //if (Property.Item != null)
            //{
            //    if (Hash != Property.Item.NameHash)
            //    { }//no hit
            //}
            //else
            //{ }//no hit
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt32(Hash);
            writer.WriteUInt32(Unknown_04h);
            writer.WritePtr(Property);
            writer.WritePtr(Next);
            writer.WriteUInt64(Unknown_18h);
        }

        public override string ToString()
        {
            return $"{Hash} : {Property.Item}";
        }
    }
    public class Rsc8ClipProperty : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x40;
        public ulong Unknown_00h;//0
        public ulong Unknown_08h;//0
        public Rsc8PtrArr<Rsc8ClipPropertyAttribute> Attributes;
        public Rsc8Ptr<Rsc8ClipPropertyOwner> Owner;//possible circular reference
        public Rsc8ClipPropertyType Type;//1=property, 2=tag
        public uint Signature;//? TODO...
        public ulong Unknown_30h;//0
        public JenkHash Name;
        public uint Unknown_3Ch;//0

        public override void Read(Rsc8DataReader reader)
        {
            Unknown_00h = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            Attributes = reader.ReadPtrArr(Rsc8ClipPropertyAttribute.Create);
            Owner = reader.ReadPtr<Rsc8ClipPropertyOwner>();
            Type = (Rsc8ClipPropertyType)reader.ReadUInt32();
            Signature = reader.ReadUInt32();
            Unknown_30h = reader.ReadUInt64();
            Name = reader.ReadUInt32();
            Unknown_3Ch = reader.ReadUInt32();

            if (Unknown_00h != 0)
            { }
            if (Unknown_08h != 0)
            { }
            if (Unknown_30h != 0)
            { }
            if (Unknown_3Ch != 0)
            { }
            //if ((Type == Rsc8ClipPropertyType.Tag) && (Owner.Position == 0))//clip tag always has owner pointer
            //{ }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(Unknown_00h);
            writer.WriteUInt64(Unknown_08h);
            writer.WritePtrArr(Attributes);
            writer.WritePtr(Owner);
            writer.WriteUInt32((uint)Type);
            writer.WriteUInt32(Signature);
            writer.WriteUInt64(Unknown_30h);
            writer.WriteUInt32(Name);
            writer.WriteUInt32(Unknown_3Ch);
        }

        public virtual void Read(MetaNodeReader reader)
        {
            Name = new JenkHash(reader.ReadString("Name"));
            Signature = reader.ReadUInt32("Signature");
            Attributes = new(reader.ReadNodeArray("Attributes", Rsc8ClipPropertyAttribute.Create));
            
            if (Attributes.Items != null)
            {
                foreach (var att in Attributes.Items)
                {
                    att.Owner = new(this);
                }
            }
        }
        public virtual void Write(MetaNodeWriter writer)
        {
            writer.WriteString("Name", Name.ToString());
            if (Signature != 0) writer.WriteUInt32("Signature", Signature);
            if (Attributes.Items?.Length > 0) writer.WriteNodeArray("Attributes", Attributes.Items);
        }
    }
    public class Rsc8ClipPropertyAttribute : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x28;
        public ulong Unknown_00h;//0
        public Rsc8ClipPropertyAttribute OwnerAttribute;//for use when a child of a container attribute (not actually in file data! only for use when writing)
        public Rsc8Ptr<Rsc8ClipProperty> Owner;//ptr to owner property (yay circular reference)
        public Rsc8ClipPropertyAttributeType Type;
        public uint Unknown_14h;//0
        public ulong Unknown_18h;//0
        public JenkHash Name;
        public uint Unknown_24h;//0

        public override void Read(Rsc8DataReader reader)
        {
            Unknown_00h = reader.ReadUInt64();
            Owner = reader.ReadPtrPtr<Rsc8ClipProperty>();//don't read the item here, it could be a subclass
            Type = (Rsc8ClipPropertyAttributeType)reader.ReadUInt32();
            Unknown_14h = reader.ReadUInt32();
            Unknown_18h = reader.ReadUInt64();
            Name = reader.ReadUInt32();
            Unknown_24h = reader.ReadUInt32();

            if (Unknown_00h != 0)
            { }
            if (Unknown_14h != 0)
            { }
            if (Unknown_18h != 0)
            { }
            if (Unknown_24h != 0)
            { }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(Unknown_00h);
            if (OwnerAttribute != null)
            {
                writer.WritePtrEmbed(OwnerAttribute, OwnerAttribute, 0x28);//special offset for owner container attribute
            }
            else
            {
                writer.WritePtr(Owner);
            }
            writer.WriteUInt32((uint)Type);
            writer.WriteUInt32(Unknown_14h);
            writer.WriteUInt64(Unknown_18h);
            writer.WriteUInt32(Name);
            writer.WriteUInt32(Unknown_24h);
        }

        public virtual void Read(MetaNodeReader reader)
        {
            Type = reader.ReadEnum<Rsc8ClipPropertyAttributeType>("@type");
            Name = new JenkHash(reader.ReadString("Name"));
        }
        public virtual void Write(MetaNodeWriter writer)
        {
            writer.WriteString("@type", Type.ToString());
            writer.WriteString("Name", Name.ToString());
        }

        public static Rsc8ClipPropertyAttribute Create(string typeName)
        {
            if (Enum.TryParse(typeName, out Rsc8ClipPropertyAttributeType type))
            {
                return Create(type);
            }
            return null;
        }
        public static Rsc8ClipPropertyAttribute Create(Rsc8DataReader reader)
        {
            reader.Position += 16;
            var type = (Rsc8ClipPropertyAttributeType)reader.ReadByte();
            reader.Position -= 17;
            return Create(type);
        }
        public static Rsc8ClipPropertyAttribute Create(Rsc8ClipPropertyAttributeType type)
        {
            switch (type)
            {
                case Rsc8ClipPropertyAttributeType.Float: return new Rsc8ClipPropertyAttributeFloat();
                case Rsc8ClipPropertyAttributeType.Int: return new Rsc8ClipPropertyAttributeInt();
                case Rsc8ClipPropertyAttributeType.Bool: return new Rsc8ClipPropertyAttributeBool();
                case Rsc8ClipPropertyAttributeType.String: return new Rsc8ClipPropertyAttributeString();
                case Rsc8ClipPropertyAttributeType.Vector3: return new Rsc8ClipPropertyAttributeVector3();
                case Rsc8ClipPropertyAttributeType.Unknown7: return new Rsc8ClipPropertyAttributeUnknown7();
                case Rsc8ClipPropertyAttributeType.Vector4: return new Rsc8ClipPropertyAttributeVector4();
                case Rsc8ClipPropertyAttributeType.HashString: return new Rsc8ClipPropertyAttributeHashString();
                case Rsc8ClipPropertyAttributeType.Container: return new Rsc8ClipPropertyAttributeContainer();
                case Rsc8ClipPropertyAttributeType.Int128: return new Rsc8ClipPropertyAttributeInt128();
                default: return new Rsc8ClipPropertyAttribute(); // throw new Exception("Unknown clip property attribute type");
            }
        }

        public override string ToString()
        {
            return $"{Name} : {Type}";
        }
    }
    public class Rsc8ClipPropertyAttributeFloat : Rsc8ClipPropertyAttribute
    {
        public override ulong BlockLength => 0x30;
        public float Value;
        public uint Unknown_2Ch;//0

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            Value = reader.ReadSingle();
            Unknown_2Ch = reader.ReadUInt32();

            if (Unknown_2Ch != 0)
            { }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteSingle(Value);
            writer.WriteUInt32(Unknown_2Ch);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Value = reader.ReadSingle("Value");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteSingle("Value", Value);
        }
    }
    public class Rsc8ClipPropertyAttributeInt : Rsc8ClipPropertyAttribute
    {
        public override ulong BlockLength => 0x30;
        public int Value;
        public uint Unknown_2Ch;//0

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            Value = reader.ReadInt32();
            Unknown_2Ch = reader.ReadUInt32();

            if (Unknown_2Ch != 0)
            { }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteInt32(Value);
            writer.WriteUInt32(Unknown_2Ch);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Value = reader.ReadInt32("Value");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteInt32("Value", Value);
        }
    }
    public class Rsc8ClipPropertyAttributeBool : Rsc8ClipPropertyAttribute
    {
        public override ulong BlockLength => 0x30;
        public uint Value;//0,1
        public uint Unknown_2Ch;//0

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            Value = reader.ReadUInt32();
            Unknown_2Ch = reader.ReadUInt32();

            if (Unknown_2Ch != 0)
            { }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt32(Value);
            writer.WriteUInt32(Unknown_2Ch);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Value = reader.ReadUInt32("Value");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt32("Value", Value);
        }
    }
    public class Rsc8ClipPropertyAttributeString : Rsc8ClipPropertyAttribute
    {
        public override ulong BlockLength => 0x40;
        public Rsc8StrA Value;
        public ulong Unknown_38h;//0

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            Value = reader.ReadStrA();
            Unknown_38h = reader.ReadUInt64();

            if (Unknown_38h != 0)
            { }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteStrA(Value);
            writer.WriteUInt64(Unknown_38h);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Value = new(reader.ReadString("Value"));
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteString("Value", Value.Value);
        }
    }
    public class Rsc8ClipPropertyAttributeVector3 : Rsc8ClipPropertyAttribute
    {
        public override ulong BlockLength => 0x40;
        public ulong Unknown_28h;//0
        public Vector4 Value;//probably just ignore the last component

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            Unknown_28h = reader.ReadUInt64();
            Value = reader.ReadVector4();

            if (Unknown_28h != 0)
            { }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt64(Unknown_28h);
            writer.WriteVector4(Value);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Value = reader.ReadVector4("Value");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteVector4("Value", Value);
        }
    }
    public class Rsc8ClipPropertyAttributeUnknown7 : Rsc8ClipPropertyAttribute
    {
        public override ulong BlockLength => 0x40;
        public ulong Unknown_28h;//0
        public Vector4 Value;

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            Unknown_28h = reader.ReadUInt64();
            Value = reader.ReadVector4();

            if (Unknown_28h != 0)
            { }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt64(Unknown_28h);
            writer.WriteVector4(Value);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Value = reader.ReadVector4("Value");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteVector4("Value", Value);
        }
    }
    public class Rsc8ClipPropertyAttributeVector4 : Rsc8ClipPropertyAttribute
    {
        public override ulong BlockLength => 0x40;
        public ulong Unknown_28h;//0
        public Vector4 Value;

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            Unknown_28h = reader.ReadUInt64();
            Value = reader.ReadVector4();

            if (Unknown_28h != 0)
            { }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt64(Unknown_28h);
            writer.WriteVector4(Value);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Value = reader.ReadVector4("Value");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteVector4("Value", Value);
        }
    }
    public class Rsc8ClipPropertyAttributeHashString : Rsc8ClipPropertyAttribute
    {
        public override ulong BlockLength => 0x30;
        public JenkHash Value;
        public uint Unknown_2Ch;//0

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            Value = reader.ReadUInt32();
            Unknown_2Ch = reader.ReadUInt32();

            if (Unknown_2Ch != 0)
            { }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt32(Value);
            writer.WriteUInt32(Unknown_2Ch);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Value = new(reader.ReadString("Value"));
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteString("Value", Value.ToString());
        }
    }
    public class Rsc8ClipPropertyAttributeContainer : Rsc8ClipPropertyAttribute
    {
        public override ulong BlockLength => 0x60;
        public ulong Unknown_28h;//0
        public ulong Unknown_30h;//0
        public Rsc8PtrArr<Rsc8ClipPropertyAttribute> Attributes;
        public Rsc8Ptr<Rsc8ClipPropertyAttributeContainer> SelfRefPtr;//pointer to self
        public uint Unknown_50h = 3;//3
        public uint Signature;//doesn't seem to be a hash, maybe a signature?
        public ulong Unknown_58h;//0

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            Unknown_28h = reader.ReadUInt64();
            Unknown_30h = reader.ReadUInt64();
            Attributes = reader.ReadPtrArr<Rsc8ClipPropertyAttribute>(Rsc8ClipPropertyAttribute.Create);
            SelfRefPtr = reader.ReadPtrPtr<Rsc8ClipPropertyAttributeContainer>();//don't bother resolving this
            Unknown_50h = reader.ReadUInt32();
            Signature = reader.ReadUInt32();
            Unknown_58h = reader.ReadUInt64();

            SelfRefPtr.Item = this;

            if (Unknown_28h != 0)
            { }
            if (Unknown_30h != 0)
            { }
            if (SelfRefPtr.Position != FilePosition)//pointer to self
            { }
            if (Unknown_50h != 3)
            { }
            if (Unknown_58h != 0)
            { }

            //if (Unknown_54h != 0)
            //{ }//hits
            //if (Attributes.Items != null)
            //{
            //    foreach (var att in Attributes.Items)
            //    {
            //        if (att.Owner.Position != SelfRefPtr.Position + 0x28)
            //        { }//no hits
            //    }
            //}
        }
        public override void Write(Rsc8DataWriter writer)
        {
            SelfRefPtr = new(this);

            if (Attributes.Items != null)
            {
                foreach (var att in Attributes.Items)
                {
                    att.Owner = new();
                    att.OwnerAttribute = this;
                }
            }

            base.Write(writer);
            writer.WriteUInt64(Unknown_28h);
            writer.WriteUInt64(Unknown_30h);
            writer.WritePtrArr(Attributes);
            writer.WritePtr(SelfRefPtr);
            writer.WriteUInt32(Unknown_50h);
            writer.WriteUInt32(Signature);
            writer.WriteUInt64(Unknown_58h);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Signature = reader.ReadUInt32("Signature");
            Attributes = new(reader.ReadNodeArray("Attributes", Rsc8ClipPropertyAttribute.Create));
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt32("Signature", Signature);
            writer.WriteNodeArray("Attributes", Attributes.Items);
        }
    }
    public class Rsc8ClipPropertyAttributeInt128 : Rsc8ClipPropertyAttribute
    {
        public override ulong BlockLength => 0x40;
        public ulong ValueLow;
        public ulong ValueHigh;
        public ulong Unknown_38h;//0

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            ValueLow = reader.ReadUInt64();
            ValueHigh = reader.ReadUInt64();
            Unknown_38h = reader.ReadUInt64();

            if (Unknown_38h != 0)
            { }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt64(ValueLow);
            writer.WriteUInt64(ValueHigh);
            writer.WriteUInt64(Unknown_38h);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            ValueLow = reader.ReadUInt64("ValueLow");
            ValueHigh = reader.ReadUInt64("ValueHigh");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt64("ValueLow", ValueLow);
            writer.WriteUInt64("ValueHigh", ValueHigh);
        }
    }
    public enum Rsc8ClipPropertyAttributeType : uint
    {
        Float = 1,
        Int = 2,
        Bool = 3,
        String = 4,
        Vector3 = 6,
        Unknown7 = 7,//also a vector
        Vector4 = 8,
        HashString = 12,
        Container = 13,
        Int128 = 14,
    }
    public enum Rsc8ClipPropertyType : uint
    {
        Property = 1,
        Tag = 2,
    }

    public class Rsc8ClipTagList : Rsc8ClipPropertyOwner
    {
        public override ulong BlockLength => 0x30;
        public ulong Unknown_00h;//0
        public ulong Unknown_08h;//0
        public Rsc8Ptr<Rsc8Clip> Owner;
        public Rsc8PtrArr<Rsc8ClipTag> Tags;
        public ulong HasBlockTag;//0,1

        public Rsc8ClipTagList()
        { }
        public Rsc8ClipTagList(Rsc8Clip owner, Rsc8ClipTag[] tags)
        {
            Owner = new(owner);
            Tags = new(tags);
            bool hasblock = false;
            if (tags != null)
            {
                foreach (var tag in tags)
                {
                    tag.Owner = new(this);
                    tag.Type = Rsc8ClipPropertyType.Tag;
                    if (tag.Name == 0xE433D77D)//"block"
                    {
                        hasblock = true;
                    }
                }
            }
            HasBlockTag = hasblock ? 1u : 0;
        }

        public override void Read(Rsc8DataReader reader)
        {
            Unknown_00h = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            Owner = reader.ReadPtr<Rsc8Clip>();//will be a subclass... owner should be loading this object already, so this should be fine...
            Tags = reader.ReadPtrArr<Rsc8ClipTag>();
            HasBlockTag = reader.ReadUInt64();

            if (Unknown_00h != 0)
            { }
            if (Unknown_08h != 0)
            { }
            //switch (HasBlockTag)
            //{
            //    case 0:
            //    case 1:
            //        break;
            //    default:
            //        break;
            //}
            //if (Tags.Items != null)
            //{
            //    foreach (var tag in Tags.Items)
            //    {
            //        if (tag.Owner.Item != this)
            //        { }//no hit
            //        if (tag.Type != Rsc8ClipPropertyType.Tag)
            //        { }//no hit
            //    }
            //}
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(Unknown_00h);
            writer.WriteUInt64(Unknown_08h);
            writer.WritePtr(Owner);
            writer.WritePtrArr(Tags);
            writer.WriteUInt64(HasBlockTag);
        }

    }
    public class Rsc8ClipTag : Rsc8ClipProperty
    {
        public override ulong BlockLength => 0x50;
        public float StartPhase;
        public float EndPhase;
        public ulong Unknown_48h;//0

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            StartPhase = reader.ReadSingle();
            EndPhase = reader.ReadSingle();
            Unknown_48h = reader.ReadUInt64();

            if (Unknown_48h != 0)
            { }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteSingle(StartPhase);
            writer.WriteSingle(EndPhase);
            writer.WriteUInt64(Unknown_48h);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            StartPhase = reader.ReadSingle("StartPhase");
            EndPhase = reader.ReadSingle("EndPhase");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteSingle("StartPhase", StartPhase);
            writer.WriteSingle("EndPhase", EndPhase);
        }
    }


}
