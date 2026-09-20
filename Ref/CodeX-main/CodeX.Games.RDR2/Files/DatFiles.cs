using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Games.RDR2.Files
{



    public class SlodIndexListDatFile : FilePack
    {
        public SlodIndexListItem[] Items;

        public override void Load(byte[] data)
        {
            if (data == null) return;
            var itemcount = data.Length / 44;
            Items = BufferUtil.ReadArray<SlodIndexListItem>(data, 0, itemcount);
        }
        public override byte[] Save()
        {
            return BufferUtil.GetByteArray(Items);
        }

        public override void Read(MetaNodeReader reader)
        {
            Items = reader.ReadStructArray<SlodIndexListItem>("Items");
        }
        public override void Write(MetaNodeWriter writer)
        {
            if (Items != null)
            {
                var nodes = new ItemNode[Items.Length];
                for (int i = 0; i < nodes.Length; i++) nodes[i] = new ItemNode(Items[i], i);
                writer.WriteNodeArray("Items", nodes);
            }
        }

        private class ItemNode : MetaNode
        {
            //utility class to write array indexes as attributes for these items.
            private SlodIndexListItem Item;
            private int Index;
            public ItemNode() { }
            public ItemNode(SlodIndexListItem item, int index)
            {
                Item = item;
                Index = index;
            }
            public void Read(MetaNodeReader reader) { } //this class is not used for reading.
            public void Write(MetaNodeWriter writer)
            {
                writer.WriteInt32("@slodGUID", Index);//let's call it slodGUID to match what's in treeinfo
                writer.WriteStructFields(Item);
            }
        }
    }
    public struct SlodIndexListItem
    {
        public float XCenter;//eg -0.119
        public float XScale;//eg -0.367
        public float YCenter;//eg 9.09
        public float YScale;//eg 9.454
        public float LodDistMin;//eg 550
        public float LodDistMax;//eg 5000
        public int ArraySlice; //eg -1, 183, etc.
        public float Unk0;//eg 0.4717, 0.695
        public float Unk1;//eg 1, 0.99999
        public float AlphaRef;//eg 0.004
        public float AlphaScale;//eg 0.75, 0.55, 1

        public override string ToString()
        {
            return $"{ArraySlice} : {LodDistMin}, {LodDistMax} : {Unk0}, {Unk1}, {AlphaRef}, {AlphaScale} : {XScale} : {XCenter} : {YScale} : {YCenter}";
        }
    }


    public class ImposterExtentsDatFile : FilePack
    {
        public ImposterExtentsItem[] Items;

        public override void Load(byte[] data)
        {
            if (data == null) return;
            var itemcount = BufferUtil.ReadInt(data, 0);
            if (data.Length != (itemcount * 76 + 4)) return;
            Items = BufferUtil.ReadArray<ImposterExtentsItem>(data, 4, itemcount);
        }
        public override byte[] Save()
        {
            if (Items == null) return null;
            var data = new byte[4 + Items.Length * 76];
            BufferUtil.WriteInt(data, 0, Items.Length);
            BufferUtil.WriteArray(data, 4, Items);
            return data;
        }

        public override void Read(MetaNodeReader reader)
        {
            Items = reader.ReadStructArray<ImposterExtentsItem>("Items");
        }
        public override void Write(MetaNodeWriter writer)
        {
            writer.WriteStructArray("Items", Items);
        }
    }
    public struct ImposterExtentsItem
    {
        public JenkHash Hash;
        public short MinY;
        public short MinYb;
        public short MaxY;
        public short MaxYb;
        public short MinX1;
        public short MinX1b;
        public short MaxX1;
        public short MaxX1b;
        public short MinX2;
        public short MinX2b;
        public short MaxX2;
        public short MaxX2b;
        public short MinX3;
        public short MinX3b;
        public short MaxX3;
        public short MaxX3b;
        public short MinX4;
        public short MinX4b;
        public short MaxX4;
        public short MaxX4b;
        public short MinX5;
        public short MinX5b;
        public short MaxX5;
        public short MaxX5b;
        public short MinX6;
        public short MinX6b;
        public short MaxX6;
        public short MaxX6b;
        public short MinX7;
        public short MinX7b;
        public short MaxX7;
        public short MaxX7b;
        public short MinX8;
        public short MinX8b;
        public short MaxX8;
        public short MaxX8b;

        public short[] MinX => new[] { MinX1, MinX2, MinX3, MinX4, MinX5, MinX6, MinX7, MinX8 };
        public short[] MaxX => new[] { MaxX1, MaxX2, MaxX3, MaxX4, MaxX5, MaxX6, MaxX7, MaxX8 };
        public short[] MinXb => new[] { MinX1b, MinX2b, MinX3b, MinX4b, MinX5b, MinX6b, MinX7b, MinX8b };
        public short[] MaxXb => new[] { MaxX1b, MaxX2b, MaxX3b, MaxX4b, MaxX5b, MaxX6b, MaxX7b, MaxX8b };

        public override string ToString()
        {
            return $"{Hash} : {MinY}, {MinYb}, {MaxY}, {MaxYb}, {MinX1}, {MinX1b}, {MaxX1}, {MaxX1b}, {MinX2}, {MinX2b}, {MaxX2}, {MaxX2b}, {MinX3}, {MinX3b}, {MaxX3}, {MaxX3b}, {MinX4}, {MinX4b}, {MaxX4}, {MaxX4b}, {MinX5}, {MinX5b}, {MaxX5}, {MaxX5b}, {MinX6}, {MinX6b}, {MaxX6}, {MaxX6b}, {MinX7}, {MinX7b}, {MaxX7}, {MaxX7b}, {MinX8}, {MinX8b}, {MaxX8}, {MaxX8b}";
        }
    }






}
