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

namespace CodeX.Games.GTA5.RSC7
{

    public class Rsc7ClipDictionary : Rsc7FileBase, MetaNode
    {
        public override ulong BlockLength => 0x40;
        public ulong Unknown_10h;//0
        public Rsc7Ptr<Rsc7AnimDictionary> AnimDict;
        public ulong Unknown_20h = 0x101;
        public Rsc7PtrArr<Rsc7ClipDictionaryEntry> Entries;//.Unknown=0x01000000
        public ulong Unknown_38h;//0
        public Rsc7Clip[] Clips => Rsc7DataMap.Flatten(Entries.Items, e => e.Item.Item).ToArray();
        public Dictionary<uint, Rsc7Clip> Dict;

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);
            Unknown_10h = reader.ReadUInt64();
            AnimDict = reader.ReadPtr<Rsc7AnimDictionary>();
            Unknown_20h = reader.ReadUInt64();
            Entries = reader.ReadPtrArr<Rsc7ClipDictionaryEntry>();
            Unknown_38h = reader.ReadUInt64();

            CreateDict();


            if (Unknown_10h != 0)
            { }
            if (Unknown_20h != 0x101)
            { }
            if (Entries.Unknown != 0x01000000)
            { }
            if (Entries.Capacity != 0)
            { }
            if (Unknown_38h != 0)
            { }
        }
        public override void Write(Rsc7DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt64(Unknown_10h);
            writer.WritePtr(AnimDict);
            writer.WriteUInt64(Unknown_20h);
            writer.WritePtrArr(Entries);
            writer.WriteUInt64(Unknown_38h);
        }

        public void Read(MetaNodeReader reader)
        {
            BuildClips(reader.ReadNodeArray("Clips", Rsc7Clip.Create));
            AnimDict = new(new());
            AnimDict.Item.Read(reader);
            CreateDict();
            UpdateUsageCounts();
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteUInt32("@version", 0);
            writer.WriteNodeArray("Clips", Clips);
            AnimDict.Item?.Write(writer);
        }

        public void BuildClips(IEnumerable<Rsc7Clip> clips)
        {
            var entries = new List<Rsc7ClipDictionaryEntry>();
            foreach (var clip in clips)
            {
                if (clip == null) continue;
                var entry = new Rsc7ClipDictionaryEntry();
                entry.ClipHash = clip.NameHash;
                entry.Item = new Rsc7Ptr<Rsc7Clip>(clip);
                entries.Add(entry);
            }
            if (entries.Count > 0)
            {
                var newlst = Rsc7DataMap.Build(entries, false, Entries.Items);
                Entries = new Rsc7PtrArr<Rsc7ClipDictionaryEntry>(newlst.ToArray()) { Capacity = (ushort)entries.Count, Unknown = 0x01000000 };
            }
            else
            {
                //if (Entries.Items == null)
                //{ }
                //else if (Entries.Items.Length != 11)
                //{ }
                //else foreach (var ent in Entries.Items) if (ent != null)
                //{ }
                Entries = new(new Rsc7ClipDictionaryEntry[11]) { Capacity = 0, Unknown = 0x01000000 };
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

            var animdict = AnimDict.Item;
            var clips = Clips;
            if (clips != null)
            {
                foreach (var clip in clips)
                {
                    if (clip is Rsc7ClipSingle sclip)
                    {
                        addUsage(sclip.AnimationHash);
                    }
                    else if (clip is Rsc7ClipMulti mclip)
                    {
                        if (mclip.Clips.Items == null) continue;
                        foreach (var pclip in mclip.Clips.Items)
                        {
                            addUsage(pclip.AnimationHash);
                        }
                    }
                }
            }

            if (animdict?.Dict != null)
            {
                foreach (var kvp in animdict.Dict)
                {
                    var u = 0u;
                    usages.TryGetValue(kvp.Key, out u);
                    var anim = kvp.Value;
                    var uc = u + 1;
                    if (anim.UsageCount != uc)
                    { }
                    anim.UsageCount = uc;
                }
            }

        }

        public void CreateDict()
        {
            Dict = Rsc7DataMap.GetDictionary(Entries.Items, e => e.Item.Item);
        }
    }
    public class Rsc7ClipDictionaryEntry : Rsc7BlockBase, Rsc7DataMapEntry<Rsc7ClipDictionaryEntry>
    {
        public override ulong BlockLength => 0x20;
        public uint MapKey { get => ClipHash; }
        public Rsc7ClipDictionaryEntry MapNext { get => Next.Item; set => Next = new(value); }
        public JenkHash ClipHash;
        public uint Unknown_04h;
        public Rsc7Ptr<Rsc7Clip> Item;
        public Rsc7Ptr<Rsc7ClipDictionaryEntry> Next;
        public ulong Unknown_18h;//0

        public override void Read(Rsc7DataReader reader)
        {
            ClipHash = (JenkHash)reader.ReadUInt32();
            Unknown_04h = reader.ReadUInt32();
            Item = reader.ReadPtr<Rsc7Clip>(Rsc7Clip.Create);
            Next = reader.ReadPtr<Rsc7ClipDictionaryEntry>();
            Unknown_18h = reader.ReadUInt64();

            if (Item.Item != null)
            {
                Item.Item.NameHash = ClipHash;
            }

            //var path = Item.Item?.Name ?? "";
            //var file = Path.GetFileNameWithoutExtension(path);
            //if (ClipHash != JenkHash.GenHash(file))
            //{ }//no hit
            //if (Unknown_04h != 0)
            //{ }//no hit
            //if (Unknown_18h != 0)
            //{ }//no hit
        }
        public override void Write(Rsc7DataWriter writer)
        {
            writer.WriteUInt32(ClipHash);
            writer.WriteUInt32(Unknown_04h);
            writer.WritePtr(Item);
            writer.WritePtr(Next);
            writer.WriteUInt64(Unknown_18h);
        }

        public override string ToString()
        {
            return $"{ClipHash.Hex} : {Item.Item}";
        }
    }

    public class Rsc7AnimDictionary : Rsc7BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x30;
        public ulong VFT;
        public ulong Unknown_08h;//0
        public ulong Unknown_10h;//0
        public Rsc7PtrArr<Rsc7AnimDictionaryEntry> Entries;
        public ulong Unknown_28h = 1;
        public Rsc7Anim[] Animations
        {
            get
            {
                var list = Rsc7DataMap.Flatten(Entries.Items, e => e.Item.Item);
                //list.Sort((a, b) => a.Name.CompareTo(b.Name));//TODO: check if sorting of final Entries items is ok in game!
                return list.ToArray();
            }
        }
        public Dictionary<uint, Rsc7Anim> Dict;

        public override void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            Unknown_10h = reader.ReadUInt64();
            Entries = reader.ReadPtrArr<Rsc7AnimDictionaryEntry>();
            Unknown_28h = reader.ReadUInt64();

            CreateDict();

            if (Unknown_08h != 0)
            { }
            if (Unknown_10h != 0)
            { }
            if (Unknown_28h != 1)
            { }
            if (Entries.Unknown != 0x01000000)
            { }
            if (Entries.Capacity != Dict?.Count)
            { }
        }
        public override void Write(Rsc7DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_08h);
            writer.WriteUInt64(Unknown_10h);
            writer.WritePtrArr(Entries);
            writer.WriteUInt64(Unknown_28h);
        }

        public void Read(MetaNodeReader reader)
        {
            Build(reader.ReadNodeArray<Rsc7Anim>("Animations"));
            CreateDict();
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteNodeArray("Animations", Animations);
        }

        public void Build(IEnumerable<Rsc7Anim> anims)
        {
            var entries = new List<Rsc7AnimDictionaryEntry>();
            foreach (var anim in anims)
            {
                var entry = new Rsc7AnimDictionaryEntry();
                entry.Hash = new JenkHash(Path.GetFileNameWithoutExtension(anim.Name ?? ""));
                entry.Item = new Rsc7Ptr<Rsc7Anim>(anim);
                entries.Add(entry);
            }
            if (entries.Count > 0)
            {
                var newlst = Rsc7DataMap.Build(entries, false, Entries.Items);
                Entries = new Rsc7PtrArr<Rsc7AnimDictionaryEntry>(newlst.ToArray()) { Capacity = (ushort)entries.Count, Unknown = 0x01000000 };
            }
            else
            {
                Entries = new(new Rsc7AnimDictionaryEntry[11]) { Capacity = 0, Unknown = 0x01000000 };
            }
        }
        public void CreateDict()
        {
            Dict = Rsc7DataMap.GetDictionary(Entries.Items, e => e.Item.Item);
        }
    }
    public class Rsc7AnimDictionaryEntry : Rsc7BlockBase, Rsc7DataMapEntry<Rsc7AnimDictionaryEntry>
    {
        public override ulong BlockLength => 0x20;
        public uint MapKey { get => Hash; }
        public Rsc7AnimDictionaryEntry MapNext { get => Next.Item; set => Next = new(value); }
        public JenkHash Hash;
        public uint Unknown_04h;//0
        public Rsc7Ptr<Rsc7Anim> Item;
        public Rsc7Ptr<Rsc7AnimDictionaryEntry> Next;
        public ulong Unknown_18h;//0

        public override void Read(Rsc7DataReader reader)
        {
            Hash = (JenkHash)reader.ReadUInt32();
            Unknown_04h = reader.ReadUInt32();
            Item = reader.ReadPtr<Rsc7Anim>();
            Next = reader.ReadPtr<Rsc7AnimDictionaryEntry>();
            Unknown_18h = reader.ReadUInt64();

            if (Item.Item != null)
            {
                Item.Item.Hash = Hash;
            }

            if (Unknown_04h != 0)
            { }
            if (Unknown_18h != 0)
            { }
        }
        public override void Write(Rsc7DataWriter writer)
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

    public class Rsc7Anim : Animation, Rsc7Block
    {
        public ulong BlockLength => 0x60;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        public ulong VFT;
        public ulong Unknown_08h;//0
        public ushort Flags;
        public ushort Unknown_12h;//0
        //public ushort FrameCount;//inherited from Animation
        public ushort SequenceSize;//sequence frame limit?
        //public float Duration;//inherited from Animation
        public uint Signature;//checksum/hash?
        public ulong Unknown_20h;//0
        public ulong Unknown_28h;//0
        public ulong Unknown_30h;//0
        public uint MaxSeqBlockLength;
        public uint UsageCount;//1,2,3,...  
        public Rsc7PtrArr<Rsc7AnimSequence> Sequences;
        public Rsc7Arr<Rsc7AnimBoneId> BoneIds;

        public JenkHash Hash;//used by XML

        public void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            Flags = reader.ReadUInt16();
            Unknown_12h = reader.ReadUInt16();
            FrameCount = reader.ReadUInt16();
            SequenceSize = reader.ReadUInt16();
            Duration = reader.ReadSingle();
            Signature = reader.ReadUInt32();
            Unknown_20h = reader.ReadUInt64();
            Unknown_28h = reader.ReadUInt64();
            Unknown_30h = reader.ReadUInt64();
            MaxSeqBlockLength = reader.ReadUInt32();
            UsageCount = reader.ReadUInt32();
            Sequences = reader.ReadPtrArr<Rsc7AnimSequence>();
            BoneIds = reader.ReadArr<Rsc7AnimBoneId>();

            AssignSequenceBoneIds();

            if (Unknown_08h != 0)
            { }
            switch (Flags)
            {
                case 0x110:
                case 0x100:
                case 0x109:
                case 0x101:
                    break;
                default:
                    break;
            }
            if (Unknown_12h != 0)
            { }
            if (Unknown_20h != 0)
            { }
            if (Unknown_28h != 0)
            { }
            if (Unknown_30h != 0)
            { }
        }
        public void Write(Rsc7DataWriter writer)
        {
            BuildSequencesData();

            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_08h);
            writer.WriteUInt16(Flags);
            writer.WriteUInt16(Unknown_12h);
            writer.WriteUInt16((ushort)FrameCount);
            writer.WriteUInt16(SequenceSize);
            writer.WriteSingle(Duration);
            writer.WriteUInt32(Signature);
            writer.WriteUInt64(Unknown_20h);
            writer.WriteUInt64(Unknown_28h);
            writer.WriteUInt64(Unknown_30h);
            writer.WriteUInt32(MaxSeqBlockLength);
            writer.WriteUInt32(UsageCount);
            writer.WritePtrArr(Sequences);
            writer.WriteArr(BoneIds);
        }

        public override void Read(MetaNodeReader reader)
        {
            Hash = new(reader.ReadString("Hash"));
            Flags = reader.ReadUInt16("Flags");
            FrameCount = reader.ReadUInt16("FrameCount");
            SequenceSize = reader.ReadUInt16("SequenceSize");
            Duration = reader.ReadSingle("Duration");
            Signature = reader.ReadUInt32("Signature");
            BoneIds = new(reader.ReadStructArray<Rsc7AnimBoneId>("BoneIds"));
            Sequences = new(reader.ReadNodeArray<Rsc7AnimSequence>("Sequences"));
            UsageCount = 1;//1 for yad, but ycd will update it later
            AssignSequenceBoneIds();
        }
        public override void Write(MetaNodeWriter writer)
        {
            writer.WriteString("Hash", Hash.ToString());
            writer.WriteUInt16("Flags", Flags);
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
            var seq = Sequences.Items[s % Sequences.Items.Length];
            var aseq = seq.Tracks[track];
            var v0 = aseq.EvaluateVector(f0);
            var v1 = aseq.EvaluateVector(f1);
            var v = (v0 * frame.Alpha0) + (v1 * frame.Alpha1);
            return v;
        }

    }
    public class Rsc7AnimSequence : Rsc7BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x20 + DataLength;
        public uint Signature;
        public uint DataLength;
        public uint Unknown_08h;//0
        public uint FrameOffset;//offset to frame data items / bytes
        public uint RootMotionRefsOffset;//offset to root motion items (relative to start of the chunk, -32), ==BlockLength when no root motion
        public ushort Unknown_14h;//0
        public ushort FrameCount;//count of frame data items
        public ushort FrameLength;//stride of frame data item
        public ushort IndirectQuantizeFloatNumInts;//total number of ints that the indirect quantize float channels take (not the frames data though!)
        public ushort QuantizeFloatValueBits;//total number of quantize float value bits per frame?
        public byte ChunkSize; //64|255                 0x40|0xFF
        public byte RootMotionRefCounts;//0|17|20|21|49|52|53    0x11|0x14|0x15|0x31|0x34|0x35
        public byte[] Data;
        public Rsc7AnimTrack[] Tracks;
        public Rsc7AnimChannelRef[] RootPositionRefs;
        public Rsc7AnimChannelRef[] RootRotationRefs;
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


        public override void Read(Rsc7DataReader reader)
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
            if (Unknown_14h != 0)
            { }
            if ((ChunkSize != 64) && (ChunkSize != 255))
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
        public override void Write(Rsc7DataWriter writer)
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
            Tracks = reader.ReadNodeArray<Rsc7AnimTrack>("Tracks");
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
            var reader = new Rsc7AnimSequenceReader(Data, FrameCount, ChunkSize, FrameOffset, FrameLength);
            var typeCount = (int)Rsc7AnimChannelType._Count;
            var channelLists = new Rsc7AnimChannel[typeCount][];
            var frameOffset = 0;
            var trackMax = 0;
            for (int i = 0; i < typeCount; i++)//iterate through anim channel types
            {
                var ctype = (Rsc7AnimChannelType)i;
                int channelCount = reader.ReadChannelCount();
                if (channelCount == 0) continue;
                var channels = new Rsc7AnimChannel[channelCount];
                for (int c = 0; c < channelCount; c++) //construct and read channels
                {
                    var channel = Rsc7AnimChannel.Create(ctype);
                    var channelDataBit = reader.ReadChannelDataBits();
                    if (channel == null) continue;
                    channels[c] = channel;
                    channel.DataOffset = reader.Position / 4;
                    channel.FrameOffset = frameOffset;
                    channel.ReadHeader(reader);
                    channel.Track = channelDataBit >> 2;
                    channel.Index = channelDataBit & 3;
                    if (channel is Rsc7AnimChannelCachedQuaternion t7)//TODO: change how this works
                    {
                        t7.QuatIndex = t7.Index;
                        t7.Index = (channel.Type == Rsc7AnimChannelType.CachedQuaternion1) ? 3 : 4;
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
            var tracks = new Rsc7AnimTrack[trackCount];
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
                        track = new Rsc7AnimTrack();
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
                        track.Channels = new Rsc7AnimChannel[track.ChannelCount];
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
                RootPositionRefs = new Rsc7AnimChannelRef[numPosRefs];
                for (int i = 0; i < numPosRefs; i++)
                {
                    RootPositionRefs[i] = reader.ReadChannelRef();
                }
            }
            if (numRotRefs > 0)
            {
                RootRotationRefs = new Rsc7AnimChannelRef[numRotRefs];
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

            var writer = new Rsc7AnimSequenceWriter(FrameCount);
            var typeCount = (int)Rsc7AnimChannelType._Count;
            var channelLists = new List<Rsc7AnimChannel>[typeCount];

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
                        chanList = new List<Rsc7AnimChannel>();
                        channelLists[typeid] = chanList;
                    }
                    if (chan is Rsc7AnimChannelCachedQuaternion accq)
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
            ChunkSize = (writer.ChunkSize > 0) ? writer.ChunkSize : (byte)255;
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
                    if (chan.Type == Rsc7AnimChannelType.QuantizeFloat)
                    {
                        var acqf = chan as Rsc7AnimChannelQuantizeFloat;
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
                    if (chan.Type == Rsc7AnimChannelType.IndirectQuantizeFloat)
                    {
                        var acif = chan as Rsc7AnimChannelIndirectQuantizeFloat;
                        b += acif.NumInts + 5;
                    }
                }
            }
            return (ushort)b;
        }

        public void UpdateRootMotionRefs()
        {
            // OFFSETS -  [ChannelType], [Index], [DataIntOffset 0xFFFF], [FrameBitOffset 0xFFFF]

            var newPosRefs = new List<Rsc7AnimChannelRef>();
            var newRotRefs = new List<Rsc7AnimChannelRef>();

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
                        var newPosRef = new Rsc7AnimChannelRef()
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
                        var newRotRef = new Rsc7AnimChannelRef()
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


            int compare(Rsc7AnimChannelRef a, Rsc7AnimChannelRef b)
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
    public struct Rsc7AnimBoneId
    {
        public ushort BoneId;
        public byte TypeId;//0=Vector3, 1=Quaternion, 2=Float
        public byte TrackId;

        public uint Packed
        {
            get => BoneId + ((uint)TypeId << 16) + ((uint)TrackId << 24);
            set
            {
                BoneId = (ushort)(value & 0xFFFF);
                TypeId = (byte)((value >> 16) & 0xFF);
                TrackId = (byte)((value >> 24) & 0xFF);
            }
        }

        public Rsc7AnimBoneId(ushort boneId, byte typeId, byte trackId)
        {
            BoneId = boneId;
            TypeId = typeId;
            TrackId = trackId;
        }
        public Rsc7AnimBoneId(uint packed)
        {
            Packed = packed;
        }

        public override string ToString()
        {
            return $"{BoneId} : {TypeId} : {TrackId}";
        }
    }
    public struct Rsc7AnimChannelRef
    {
        public byte ChannelType;
        public byte ChannelIndex;
        public ushort DataIntOffset;
        public ushort FrameBitOffset;
    }

    public class Rsc7AnimSequenceReader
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

        public Rsc7AnimSequenceReader(byte[] data, ushort numFrames, byte chunkSize, uint frameOffset, ushort frameLength)
        {
            Data = data;
            NumFrames = numFrames;
            ChunkSize = chunkSize;
            Position = 0;
            Frame = 0;
            FrameOffset = frameOffset;
            FrameLength = frameLength;
            ChannelListOffset = (int)FrameOffset + (FrameLength * NumFrames);
            ChannelDataOffset = ChannelListOffset + (((int)Rsc7AnimChannelType._Count) * 2);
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
        public Rsc7AnimChannelRef ReadChannelRef()
        {
            var r = BufferUtil.ReadStruct<Rsc7AnimChannelRef>(Data, ChannelDataOffset);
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
    public class Rsc7AnimSequenceWriter
    {
        public int ChannelListOffset;//offset to channel counts
        public int ChannelItemOffset;//offset to channel data/info ushorts
        public int ChannelFrameOffset;//offset to channel current frame data (in bits!)
        public int Position; //current byte that the main data reader is on
        public int Frame; //current frame that the reader is on
        public ushort NumFrames;
        public byte ChunkSize; //stride of channel frame items - starts at 0 and will be set to 64 if need be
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

        public Rsc7AnimSequenceWriter(ushort numFrames)
        {
            Position = 0;
            Frame = 0;
            NumFrames = numFrames;
            ChunkSize = 0; //default 0 value means chunks not used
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
        public void WriteChannelRef(Rsc7AnimChannelRef r)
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

    public class Rsc7AnimTrack : MetaNode
    {
        public int ChannelCount;
        public Rsc7AnimChannel[] Channels;
        public Rsc7AnimBoneId BoneId;

        public void Read(MetaNodeReader reader)
        {
            Channels = reader.ReadNodeArray("Channels", Rsc7AnimChannel.Create);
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
                    case Rsc7AnimChannelType.StaticFloat:
                    case Rsc7AnimChannelType.RawFloat:
                    case Rsc7AnimChannelType.QuantizeFloat:
                    case Rsc7AnimChannelType.IndirectQuantizeFloat:
                    case Rsc7AnimChannelType.LinearFloat:
                        v[c] = channel.EvaluateFloat(frame);
                        c++;
                        break;
                    case Rsc7AnimChannelType.StaticVector3:
                        channel.EvaluateVector(frame, c, ref v);
                        c += 3;
                        break;
                    case Rsc7AnimChannelType.StaticQuaternion:
                        channel.EvaluateVector(frame, c, ref v);
                        c += 4;
                        break;
                    case Rsc7AnimChannelType.CachedQuaternion1:
                    case Rsc7AnimChannelType.CachedQuaternion2:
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

    public enum Rsc7AnimChannelType : int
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
        _Count = 9,
    }
    public class Rsc7AnimChannel : MetaNode
    {
        public Rsc7AnimChannelType Type;
        public int Track;
        public int Index;
        public int DataOffset;
        public int FrameOffset;
        public int FrameBits;
        public virtual int RefIndex => Index;//used for root channel refs

        public virtual void ReadHeader(Rsc7AnimSequenceReader reader) { }
        public virtual void ReadFrame(Rsc7AnimSequenceReader reader) { }
        public virtual void WriteHeader(Rsc7AnimSequenceWriter writer) { }
        public virtual void WriteFrame(Rsc7AnimSequenceWriter writer) { }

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

        public static Rsc7AnimChannel Create(string typeName)
        {
            if (Enum.TryParse(typeName, out Rsc7AnimChannelType type))
            {
                return Create(type);
            }
            return null;
        }
        public static Rsc7AnimChannel Create(Rsc7AnimChannelType type)
        {
            switch (type)
            {
                case Rsc7AnimChannelType.StaticQuaternion: return new Rsc7AnimChannelStaticQuaternion();
                case Rsc7AnimChannelType.StaticVector3: return new Rsc7AnimChannelStaticVector3();
                case Rsc7AnimChannelType.StaticFloat: return new Rsc7AnimChannelStaticFloat();
                case Rsc7AnimChannelType.RawFloat: return new Rsc7AnimChannelRawFloat();
                case Rsc7AnimChannelType.QuantizeFloat: return new Rsc7AnimChannelQuantizeFloat();
                case Rsc7AnimChannelType.IndirectQuantizeFloat: return new Rsc7AnimChannelIndirectQuantizeFloat();
                case Rsc7AnimChannelType.LinearFloat: return new Rsc7AnimChannelLinearFloat();
                case Rsc7AnimChannelType.CachedQuaternion1: return new Rsc7AnimChannelCachedQuaternion(type);
                case Rsc7AnimChannelType.CachedQuaternion2: return new Rsc7AnimChannelCachedQuaternion(type);
                default: return null;
            }
        }
    }
    public class Rsc7AnimChannelStaticQuaternion : Rsc7AnimChannel
    {
        public Vector4 Value;
        public Rsc7AnimChannelStaticQuaternion() { Type = Rsc7AnimChannelType.StaticQuaternion; }
        public override void ReadHeader(Rsc7AnimSequenceReader reader)
        {
            var xyz = reader.ReadVector3();
            Value = new Vector4(xyz, MathF.Sqrt(Math.Max(1.0f - xyz.LengthSquared(), 0.0f)));
        }
        public override void WriteHeader(Rsc7AnimSequenceWriter writer)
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
    public class Rsc7AnimChannelStaticVector3 : Rsc7AnimChannel
    {
        public Vector3 Value;
        public Rsc7AnimChannelStaticVector3() { Type = Rsc7AnimChannelType.StaticVector3; }
        public override void ReadHeader(Rsc7AnimSequenceReader reader)
        {
            Value = reader.ReadVector3();
        }
        public override void WriteHeader(Rsc7AnimSequenceWriter writer)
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
    public class Rsc7AnimChannelStaticFloat : Rsc7AnimChannel
    {
        public float Value;
        public Rsc7AnimChannelStaticFloat() { Type = Rsc7AnimChannelType.StaticFloat; }
        public override void ReadHeader(Rsc7AnimSequenceReader reader)
        {
            Value = reader.ReadSingle();
        }
        public override void WriteHeader(Rsc7AnimSequenceWriter writer)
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
    public class Rsc7AnimChannelRawFloat : Rsc7AnimChannel
    {
        public float[] Values;
        public Rsc7AnimChannelRawFloat() { Type = Rsc7AnimChannelType.RawFloat; FrameBits = 32; }
        public override void ReadHeader(Rsc7AnimSequenceReader reader)
        {
            Values = new float[reader.NumFrames];
        }
        public override void ReadFrame(Rsc7AnimSequenceReader reader)
        {
            uint bits = reader.ReadFrameBits(32);
            float v = BufferUtil.GetUintFloat(bits);
            Values[reader.Frame] = v;
        }
        public override void WriteFrame(Rsc7AnimSequenceWriter writer)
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
    public class Rsc7AnimChannelQuantizeFloat : Rsc7AnimChannel
    {
        public float Quantum;
        public float Offset;
        public float[] Values;
        public uint[] ValueList;
        public Rsc7AnimChannelQuantizeFloat() { Type = Rsc7AnimChannelType.QuantizeFloat; }
        public override void ReadHeader(Rsc7AnimSequenceReader reader)
        {
            FrameBits = reader.ReadInt32();
            Quantum = reader.ReadSingle();
            Offset = reader.ReadSingle();
            Values = new float[reader.NumFrames];
            ValueList = new uint[reader.NumFrames];
        }
        public override void ReadFrame(Rsc7AnimSequenceReader reader)
        {
            uint bits = reader.ReadFrameBits(FrameBits);
            float val = (bits * Quantum) + Offset;
            Values[reader.Frame] = val;
            ValueList[reader.Frame] = bits;
        }
        public override void WriteHeader(Rsc7AnimSequenceWriter writer)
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
        public override void WriteFrame(Rsc7AnimSequenceWriter writer)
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
    public class Rsc7AnimChannelIndirectQuantizeFloat : Rsc7AnimChannel
    {
        public int ValueBits;
        public int NumInts;
        public float Quantum;
        public float Offset;
        public float[] Values;
        public uint[] ValueList;
        public uint[] Frames;
        public Rsc7AnimChannelIndirectQuantizeFloat() { Type = Rsc7AnimChannelType.IndirectQuantizeFloat; }
        public override void ReadHeader(Rsc7AnimSequenceReader reader)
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
        public override void ReadFrame(Rsc7AnimSequenceReader reader)
        {
            Frames[reader.Frame] = reader.ReadFrameBits(FrameBits);
        }
        public override void WriteHeader(Rsc7AnimSequenceWriter writer)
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
        public override void WriteFrame(Rsc7AnimSequenceWriter writer)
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
            return Values[Frames[frame % Frames.Length]];
        }
    }
    public class Rsc7AnimChannelLinearFloat : Rsc7AnimChannel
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
        public Rsc7AnimChannelLinearFloat() { Type = Rsc7AnimChannelType.LinearFloat; }
        public override void ReadHeader(Rsc7AnimSequenceReader reader)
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
        public override void WriteHeader(Rsc7AnimSequenceWriter writer)
        {
            //TODO: fix this!
            var numFrames = writer.NumFrames;
            var numChunks = (ushort)((64 + numFrames - 1) / 64);//default value, if chunks used, chunkSize is always 64!
            byte chunkSize = 64; //seems to always be 64 for this 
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
    public class Rsc7AnimChannelCachedQuaternion : Rsc7AnimChannel
    {
        public int QuatIndex;
        public Rsc7AnimChannelCachedQuaternion(Rsc7AnimChannelType type) { Type = type; }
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
            switch (c)
            {
                case 3:
                    v.W = (float)Math.Sqrt(Math.Max(1.0f - (v.X*v.X + v.Y*v.Y + v.Z*v.Z), 0.0));
                    switch (QuatIndex)
                    {
                        case 0: v = new Vector4(v.W, v.X, v.Y, v.Z); break;
                        case 1: v = new Vector4(v.X, v.W, v.Y, v.Z); break;
                        case 2: v = new Vector4(v.X, v.Y, v.W, v.Z); break;
                        case 3: break;//v = new Vector4(v.X, v.Y, v.Z, v.W);
                        default:
                            break;
                    }
                    switch (Index)
                    {
                        case 3:
                            break;
                        default:
                            break;
                    }
                    break;
                case 4:
                    switch (QuatIndex)
                    {
                        case 0:
                            break;
                        default:
                            break;
                    }
                    switch (Index)
                    {
                        case 4:
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
        }
    }


    public class Rsc7Clip : AnimationClip, Rsc7Block
    {
        public virtual ulong BlockLength => 0x50;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        public ulong VFT;
        public ulong Unknown_08h;//0
        public Rsc7ClipType Type;
        public uint Unknown_14h;//0
        public Rsc7StrA NameRef;
        public ulong Unknown_28h = 0x50000000;//0x50000000  owner pointer?
        public uint Unknown_30h;//0,1  //flag?
        public uint Unknown_34h;//0
        public Rsc7Ptr<Rsc7ClipTagList> TagList;
        public Rsc7Ptr<Rsc7ClipPropertyMap> PropertyMap;
        public ulong Unknown_48h = 1;//1  //probably usage count

        public JenkHash NameHash;//used by the parent clip dictionary

        public virtual void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            Type = (Rsc7ClipType)reader.ReadUInt32();
            Unknown_14h = reader.ReadUInt32();
            NameRef = reader.ReadStrA();
            Unknown_28h = reader.ReadUInt64();
            Unknown_30h = reader.ReadUInt32();
            Unknown_34h = reader.ReadUInt32();
            TagList = reader.ReadPtr<Rsc7ClipTagList>();
            PropertyMap = reader.ReadPtr<Rsc7ClipPropertyMap>();
            Unknown_48h = reader.ReadUInt64();

            Name = NameRef.Value ?? "";
            JenkIndex.Ensure(Path.GetFileNameWithoutExtension(Name), "GTA5");
            JenkIndex.Ensure(Path.GetFileName(Path.GetDirectoryName(Name)), "GTA5");

            if (Unknown_08h != 0)
            { }
            if (Unknown_14h != 0)
            { }
            if (Unknown_28h != 0x50000000)
            { }
            switch (Unknown_30h)
            {
                case 0:
                case 1:
                    break;
                default:
                    break;
            }
            if (Unknown_34h != 0)
            { }
            if (Unknown_48h != 1)
            { }
        }
        public virtual void Write(Rsc7DataWriter writer)
        {
            NameRef = new(Name);

            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_08h);
            writer.WriteUInt32((uint)Type);
            writer.WriteUInt32(Unknown_14h);
            writer.WriteStrA(NameRef);
            writer.WriteUInt64(Unknown_28h);
            writer.WriteUInt32(Unknown_30h);
            writer.WriteUInt32(Unknown_34h);
            writer.WritePtr(TagList);
            writer.WritePtr(PropertyMap);
            writer.WriteUInt64(Unknown_48h);
        }

        public override void Read(MetaNodeReader reader)
        {
            Name = reader.ReadString("Name");
            NameHash = new(reader.ReadString("Hash"));
            Unknown_30h = reader.ReadUInt32("Unknown30");
            TagList = new(new(reader.ReadNodeArray<Rsc7ClipTag>("Tags")));
            PropertyMap = new(new(reader.ReadNodeArray<Rsc7ClipProperty>("Properties")));

            NameHash = new JenkHash(Path.GetFileNameWithoutExtension(Name));
            JenkIndex.Ensure(Path.GetFileNameWithoutExtension(Name), "GTA5");
            JenkIndex.Ensure(Path.GetFileName(Path.GetDirectoryName(Name)), "GTA5");
        }
        public override void Write(MetaNodeWriter writer)
        {
            writer.WriteString("@type", Type.ToString());
            writer.WriteString("Name", Name);
            writer.WriteString("Hash", NameHash.ToString());
            if (Unknown_30h != 0) writer.WriteUInt32("Unknown30", Unknown_30h);
            writer.WriteNodeArray("Tags", TagList.Item?.Tags.Items);
            writer.WriteNodeArray("Properties", PropertyMap.Item?.Properties);
        }

        public static Rsc7Clip Create(string typeName)
        {
            if (Enum.TryParse(typeName, out Rsc7ClipType type))
            {
                return Create(type);
            }
            return null;
        }
        public static Rsc7Clip Create(Rsc7DataReader reader)
        {
            reader.Position += 16;
            var type = (Rsc7ClipType)reader.ReadByte();
            reader.Position -= 17;
            return Create(type);
        }
        public static Rsc7Clip Create(Rsc7ClipType type)
        {
            switch (type)
            {
                case Rsc7ClipType.Single: return new Rsc7ClipSingle();
                case Rsc7ClipType.Multi: return new Rsc7ClipMulti();
                default: return null; // throw new Exception("Unknown clip type");
            }
        }

        public override string ToString()
        {
            return Name;
        }
    }
    public class Rsc7ClipSingle : Rsc7Clip
    {
        public override ulong BlockLength => 0x70;
        public Rsc7Ptr<Rsc7Anim> AnimationRef;
        //public float StartTime; //inherited from AnimationClip
        //public float EndTime; //inherited from AnimationClip
        //public float Speed; //inherited from AnimationClip
        public uint Unknown_64h;//0
        public ulong Unknown_68h;//0
        public JenkHash AnimationHash;//used by XML

        public Rsc7ClipSingle()
        {
            Type = Rsc7ClipType.Single;
        }

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);
            AnimationRef = reader.ReadPtr<Rsc7Anim>();
            StartTime = reader.ReadSingle();
            EndTime = reader.ReadSingle();
            Speed = reader.ReadSingle();
            Unknown_64h = reader.ReadUInt32();
            Unknown_68h = reader.ReadUInt64();

            Animation = AnimationRef.Item;
            AnimationHash = AnimationRef.Item?.Hash ?? 0;

            if (Unknown_64h != 0)
            { }
            if (Unknown_68h != 0)
            { }
            //if (AnimationHash != JenkHash.GenHash(Path.GetFileNameWithoutExtension(AnimationRef.Item?.Name??"")))
            //{ }//no hit
        }
        public override void Write(Rsc7DataWriter writer)
        {
            base.Write(writer);
            writer.WritePtr(AnimationRef);
            writer.WriteSingle(StartTime);
            writer.WriteSingle(EndTime);
            writer.WriteSingle(Speed);
            writer.WriteUInt32(Unknown_64h);
            writer.WriteUInt64(Unknown_68h);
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
    public class Rsc7ClipMulti : Rsc7Clip
    {
        public override ulong BlockLength => 0x70;
        public Rsc7Lst<Rsc7ClipMultiClip> Clips;
        public float Duration;
        public uint Unknown_64h = 1;
        public ulong Unknown_68h;//0

        public Rsc7ClipMulti()
        {
            Type = Rsc7ClipType.Multi;
        }

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);
            Clips = reader.ReadLst<Rsc7ClipMultiClip>();
            Duration = reader.ReadSingle();
            Unknown_64h = reader.ReadUInt32();
            Unknown_68h = reader.ReadUInt64();

            if (Unknown_64h != 1)
            { }
            if (Unknown_68h != 0)
            { }
        }
        public override void Write(Rsc7DataWriter writer)
        {
            base.Write(writer);
            writer.WriteLst(Clips);
            writer.WriteSingle(Duration);
            writer.WriteUInt32(Unknown_64h);
            writer.WriteUInt64(Unknown_68h);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Clips = new(reader.ReadNodeArray<Rsc7ClipMultiClip>("Clips"));
            Duration = reader.ReadSingle("Duration");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteNodeArray("Clips", Clips.Items);
            writer.WriteSingle("Duration", Duration);
        }
    }
    public class Rsc7ClipMultiClip : AnimationClip, Rsc7Block
    {
        public ulong BlockLength => 0x18;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        //public float StartTime;//inherited from AnimationClip
        //public float EndTime;//inherited from AnimationClip
        //public float Speed;//inherited from AnimationClip
        public uint Unknown_0Ch;//0
        public Rsc7Ptr<Rsc7Anim> AnimationRef;
        public JenkHash AnimationHash;//used by XML

        public void Read(Rsc7DataReader reader)
        {
            StartTime = reader.ReadSingle();
            EndTime = reader.ReadSingle();
            Speed = reader.ReadSingle();
            Unknown_0Ch = reader.ReadUInt32();
            AnimationRef = reader.ReadPtr<Rsc7Anim>();

            Animation = AnimationRef.Item;
            AnimationHash = AnimationRef.Item?.Hash ?? 0;

            if (Unknown_0Ch != 0)
            { }
            //if (AnimationRef.Item != null)
            //{
            //    if (AnimationHash != JenkHash.GenHash(Path.GetFileNameWithoutExtension(AnimationRef.Item?.Name ?? "")))
            //    { }//no hit
            //}
        }
        public void Write(Rsc7DataWriter writer)
        {
            writer.WriteSingle(StartTime);
            writer.WriteSingle(EndTime);
            writer.WriteSingle(Speed);
            writer.WriteUInt32(Unknown_0Ch);
            writer.WritePtr(AnimationRef);
        }

        public override void Read(MetaNodeReader reader)
        {
            AnimationHash = new(reader.ReadString("Animation"));
            StartTime = reader.ReadSingle("StartTime");
            EndTime = reader.ReadSingle("EndTime");
            Speed = reader.ReadSingle("Speed");
        }
        public override void Write(MetaNodeWriter writer)
        {
            writer.WriteString("Animation", AnimationHash.ToString());
            writer.WriteSingle("StartTime", StartTime);
            writer.WriteSingle("EndTime", EndTime);
            writer.WriteSingle("Speed", Speed);
        }
    }
    public enum Rsc7ClipType : uint
    {
        Single = 1,
        Multi = 2,
    }


    public class Rsc7ClipPropertyMap : Rsc7BlockBase
    {
        public override ulong BlockLength => 0x10;
        public Rsc7PtrArr<Rsc7ClipPropertyMapItem> Items;//.Unknown=0x01000000
        public Rsc7ClipProperty[] Properties => Rsc7DataMap.Flatten(Items.Items, e => e?.Property.Item).ToArray();

        public Rsc7ClipPropertyMap()
        { }
        public Rsc7ClipPropertyMap(Rsc7ClipProperty[] items)
        {
            var entries = new List<Rsc7ClipPropertyMapItem>();
            foreach (var item in items)
            {
                var entry = new Rsc7ClipPropertyMapItem();
                entry.Hash = item?.Name ?? 0;
                entry.Property = new(item);
                entries.Add(entry);
            }
            if (entries.Count > 0)
            {
                var newlst = Rsc7DataMap.Build(entries, false);
                Items = new Rsc7PtrArr<Rsc7ClipPropertyMapItem>(newlst.ToArray()) { Capacity = (ushort)entries.Count, Unknown = 0x01000000 };
            }
            else
            {
                Items = new(new Rsc7ClipPropertyMapItem[11]) { Capacity = 0, Unknown = 0x01000000 };
            }
        }

        public override void Read(Rsc7DataReader reader)
        {
            Items = reader.ReadPtrArr<Rsc7ClipPropertyMapItem>();

            if (Items.Unknown != 0x01000000)
            { }

            //var properties = Properties;
            //if (properties != null)
            //{
            //    foreach (var p in properties)
            //    {
            //        if (p.Type != Rsc7ClipPropertyType.Property)
            //        { }//no hit
            //    }
            //}
        }
        public override void Write(Rsc7DataWriter writer)
        {
            writer.WritePtrArr(Items);
        }
    }
    public class Rsc7ClipPropertyMapItem : Rsc7BlockBase, Rsc7DataMapEntry<Rsc7ClipPropertyMapItem>
    {
        public override ulong BlockLength => 0x20;
        public uint MapKey { get => Hash; set => Hash = value; }
        public Rsc7ClipPropertyMapItem MapNext { get => Next.Item; set => Next = new(value); }
        public JenkHash Hash;
        public uint Unknown_04h;//0
        public Rsc7Ptr<Rsc7ClipProperty> Property;
        public Rsc7Ptr<Rsc7ClipPropertyMapItem> Next;
        public ulong Unknown_18h;//0

        public override void Read(Rsc7DataReader reader)
        {
            Hash = reader.ReadUInt32();
            Unknown_04h = reader.ReadUInt32();
            Property = reader.ReadPtr<Rsc7ClipProperty>();
            Next = reader.ReadPtr<Rsc7ClipPropertyMapItem>();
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
        public override void Write(Rsc7DataWriter writer)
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
    public class Rsc7ClipProperty : Rsc7BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x40;
        public ulong VFT;
        public ulong Unknown_08h;//0
        public ulong Unknown_10h;//0
        public JenkHash Name;
        public uint Unknown_1Ch;//0
        public Rsc7PtrArr<Rsc7ClipPropertyAttribute> Attributes;
        public ulong Unknown_30h;//0
        public uint Signature;//? TODO...
        public uint Unknown_3Ch;//0

        public override void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            Unknown_10h = reader.ReadUInt64();
            Name = reader.ReadUInt32();
            Unknown_1Ch = reader.ReadUInt32();
            Attributes = reader.ReadPtrArr(Rsc7ClipPropertyAttribute.Create);
            Unknown_30h = reader.ReadUInt64();
            Signature = reader.ReadUInt32();
            Unknown_3Ch = reader.ReadUInt32();

            if (Unknown_08h != 0)
            { }
            if (Unknown_10h != 0)
            { }
            if (Unknown_1Ch != 0)
            { }
            if (Unknown_30h != 0)
            { }
            if (Unknown_3Ch != 0)
            { }
        }
        public override void Write(Rsc7DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_08h);
            writer.WriteUInt64(Unknown_10h);
            writer.WriteUInt32(Name);
            writer.WriteUInt32(Unknown_1Ch);
            writer.WritePtrArr(Attributes);
            writer.WriteUInt64(Unknown_30h);
            writer.WriteUInt32(Signature);
            writer.WriteUInt32(Unknown_3Ch);
        }

        public virtual void Read(MetaNodeReader reader)
        {
            Name = new JenkHash(reader.ReadString("Name"));
            Signature = reader.ReadUInt32("Signature");
            Attributes = new(reader.ReadNodeArray("Attributes", Rsc7ClipPropertyAttribute.Create));
        }
        public virtual void Write(MetaNodeWriter writer)
        {
            writer.WriteString("Name", Name.ToString());
            if (Signature != 0) writer.WriteUInt32("Signature", Signature);
            if (Attributes.Items?.Length > 0) writer.WriteNodeArray("Attributes", Attributes.Items);
        }
    }
    public class Rsc7ClipPropertyAttribute : Rsc7BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x20;
        public ulong VFT;
        public Rsc7ClipPropertyAttributeType Type;
        public uint Unknown_0Ch;//0
        public ulong Unknown_10h;//0
        public JenkHash Name;
        public uint Unknown_1Ch;//0

        public override void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Type = (Rsc7ClipPropertyAttributeType)reader.ReadUInt32();
            Unknown_0Ch = reader.ReadUInt32();
            Unknown_10h = reader.ReadUInt64();
            Name = reader.ReadUInt32();
            Unknown_1Ch = reader.ReadUInt32();

            if (Unknown_0Ch != 0)
            { }
            if (Unknown_10h != 0)
            { }
            if (Unknown_1Ch != 0)
            { }
        }
        public override void Write(Rsc7DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WriteUInt32((uint)Type);
            writer.WriteUInt32(Unknown_0Ch);
            writer.WriteUInt64(Unknown_10h);
            writer.WriteUInt32(Name);
            writer.WriteUInt32(Unknown_1Ch);
        }

        public virtual void Read(MetaNodeReader reader)
        {
            Type = reader.ReadEnum<Rsc7ClipPropertyAttributeType>("@type");
            Name = new JenkHash(reader.ReadString("Name"));
        }
        public virtual void Write(MetaNodeWriter writer)
        {
            writer.WriteString("@type", Type.ToString());
            writer.WriteString("Name", Name.ToString());
        }

        public static Rsc7ClipPropertyAttribute Create(string typeName)
        {
            if (Enum.TryParse(typeName, out Rsc7ClipPropertyAttributeType type))
            {
                return Create(type);
            }
            return null;
        }
        public static Rsc7ClipPropertyAttribute Create(Rsc7DataReader reader)
        {
            reader.Position += 8;
            var type = (Rsc7ClipPropertyAttributeType)reader.ReadByte();
            reader.Position -= 9;
            return Create(type);
        }
        public static Rsc7ClipPropertyAttribute Create(Rsc7ClipPropertyAttributeType type)
        {
            switch (type)
            {
                case Rsc7ClipPropertyAttributeType.Float: return new Rsc7ClipPropertyAttributeFloat();
                case Rsc7ClipPropertyAttributeType.Int: return new Rsc7ClipPropertyAttributeInt();
                case Rsc7ClipPropertyAttributeType.Bool: return new Rsc7ClipPropertyAttributeBool();
                case Rsc7ClipPropertyAttributeType.String: return new Rsc7ClipPropertyAttributeString();
                case Rsc7ClipPropertyAttributeType.Vector3: return new Rsc7ClipPropertyAttributeVector3();
                case Rsc7ClipPropertyAttributeType.Vector4: return new Rsc7ClipPropertyAttributeVector4();
                case Rsc7ClipPropertyAttributeType.HashString: return new Rsc7ClipPropertyAttributeHashString();
                default: return new Rsc7ClipPropertyAttribute(); // throw new Exception("Unknown clip property attribute type");
            }
        }

        public override string ToString()
        {
            return $"{Name} : {Type}";
        }
    }
    public class Rsc7ClipPropertyAttributeFloat : Rsc7ClipPropertyAttribute
    {
        public override ulong BlockLength => 0x30;
        public float Value;
        public uint Unknown_24h;//0
        public uint Unknown_28h;//0
        public uint Unknown_2Ch;//0

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);
            Value = reader.ReadSingle();
            Unknown_24h = reader.ReadUInt32();
            Unknown_28h = reader.ReadUInt32();
            Unknown_2Ch = reader.ReadUInt32();

            if (Unknown_24h != 0)
            { }
            if (Unknown_28h != 0)
            { }
            if (Unknown_2Ch != 0)
            { }
        }
        public override void Write(Rsc7DataWriter writer)
        {
            base.Write(writer);
            writer.WriteSingle(Value);
            writer.WriteUInt32(Unknown_24h);
            writer.WriteUInt32(Unknown_28h);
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
    public class Rsc7ClipPropertyAttributeInt : Rsc7ClipPropertyAttribute
    {
        public override ulong BlockLength => 0x30;
        public int Value;
        public uint Unknown_24h;//0
        public uint Unknown_28h;//0
        public uint Unknown_2Ch;//0

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);
            Value = reader.ReadInt32();
            Unknown_24h = reader.ReadUInt32();
            Unknown_28h = reader.ReadUInt32();
            Unknown_2Ch = reader.ReadUInt32();

            if (Unknown_24h != 0)
            { }
            if (Unknown_28h != 0)
            { }
            if (Unknown_2Ch != 0)
            { }
        }
        public override void Write(Rsc7DataWriter writer)
        {
            base.Write(writer);
            writer.WriteInt32(Value);
            writer.WriteUInt32(Unknown_24h);
            writer.WriteUInt32(Unknown_28h);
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
    public class Rsc7ClipPropertyAttributeBool : Rsc7ClipPropertyAttribute
    {
        public override ulong BlockLength => 0x30;
        public uint Value;//0,1
        public uint Unknown_24h;//0
        public uint Unknown_28h;//0
        public uint Unknown_2Ch;//0

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);
            Value = reader.ReadUInt32();
            Unknown_24h = reader.ReadUInt32();
            Unknown_28h = reader.ReadUInt32();
            Unknown_2Ch = reader.ReadUInt32();

            if (Unknown_24h != 0)
            { }
            if (Unknown_28h != 0)
            { }
            if (Unknown_2Ch != 0)
            { }
        }
        public override void Write(Rsc7DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt32(Value);
            writer.WriteUInt32(Unknown_24h);
            writer.WriteUInt32(Unknown_28h);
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
    public class Rsc7ClipPropertyAttributeString : Rsc7ClipPropertyAttribute
    {
        public override ulong BlockLength => 0x30;
        public Rsc7StrA Value;

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);
            Value = reader.ReadStrA();
        }
        public override void Write(Rsc7DataWriter writer)
        {
            base.Write(writer);
            writer.WriteStrA(Value);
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
    public class Rsc7ClipPropertyAttributeVector3 : Rsc7ClipPropertyAttribute
    {
        public override ulong BlockLength => 0x30;
        public Vector4 Value;//probably just ignore the last component

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);
            Value = reader.ReadVector4();
        }
        public override void Write(Rsc7DataWriter writer)
        {
            base.Write(writer);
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
    public class Rsc7ClipPropertyAttributeVector4 : Rsc7ClipPropertyAttribute
    {
        public override ulong BlockLength => 0x30;
        public Vector4 Value;

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);
            Value = reader.ReadVector4();
        }
        public override void Write(Rsc7DataWriter writer)
        {
            base.Write(writer);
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
    public class Rsc7ClipPropertyAttributeHashString : Rsc7ClipPropertyAttribute
    {
        public override ulong BlockLength => 0x30;
        public JenkHash Value;
        public uint Unknown_24h;//0
        public uint Unknown_28h;//0
        public uint Unknown_2Ch;//0

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);
            Value = reader.ReadUInt32();
            Unknown_24h = reader.ReadUInt32();
            Unknown_28h = reader.ReadUInt32();
            Unknown_2Ch = reader.ReadUInt32();

            if (Unknown_24h != 0)
            { }
            if (Unknown_28h != 0)
            { }
            if (Unknown_2Ch != 0)
            { }
        }
        public override void Write(Rsc7DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt32(Value);
            writer.WriteUInt32(Unknown_24h);
            writer.WriteUInt32(Unknown_28h);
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
    public enum Rsc7ClipPropertyAttributeType : uint
    {
        Float = 1,
        Int = 2,
        Bool = 3,
        String = 4,
        Vector3 = 6,
        Vector4 = 8,
        HashString = 12,
    }

    public class Rsc7ClipTagList : Rsc7BlockBase
    {
        public override ulong BlockLength => 0x20;
        public Rsc7PtrArr<Rsc7ClipTag> Tags;
        public ulong HasBlockTag;//0,1
        public ulong Unknown_18h;//0

        public Rsc7ClipTagList()
        { }
        public Rsc7ClipTagList(Rsc7ClipTag[] tags)
        {
            Tags = new(tags);
            bool hasblock = false;
            if (tags != null)
            {
                foreach (var tag in tags)
                {
                    tag.Owner = new(this);
                    if (tag.Name == 0xE433D77D)//"block"
                    {
                        hasblock = true;
                    }
                }
            }
            HasBlockTag = hasblock ? 1u : 0;
        }

        public override void Read(Rsc7DataReader reader)
        {
            Tags = reader.ReadPtrArr<Rsc7ClipTag>();
            HasBlockTag = reader.ReadUInt64();
            Unknown_18h = reader.ReadUInt64();

            if (Unknown_18h != 0)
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
            //    }
            //}
        }
        public override void Write(Rsc7DataWriter writer)
        {
            writer.WritePtrArr(Tags);
            writer.WriteUInt64(HasBlockTag);
            writer.WriteUInt64(Unknown_18h);
        }

    }
    public class Rsc7ClipTag : Rsc7ClipProperty
    {
        public override ulong BlockLength => 0x50;
        public float StartPhase;
        public float EndPhase;
        public Rsc7Ptr<Rsc7ClipTagList> Owner;

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);
            StartPhase = reader.ReadSingle();
            EndPhase = reader.ReadSingle();
            Owner = reader.ReadPtr<Rsc7ClipTagList>();
        }
        public override void Write(Rsc7DataWriter writer)
        {
            base.Write(writer);
            writer.WriteSingle(StartPhase);
            writer.WriteSingle(EndPhase);
            writer.WritePtr(Owner);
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
