using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Games.RDR2.RSC8
{
    public class Rsc8WaypointRecordList : Rsc8FileBase, MetaNode
    {
        public override ulong BlockLength => 0x30;
        public uint Unknown_10h;//0
        public uint Unknown_14h;//0
        public Rsc8RawArr<Rsc8WaypointRecord> Entries;
        public uint EntriesCount;
        public uint Unknown_24h;//0
        public uint Unknown_28h;//0
        public uint Unknown_2Ch;//0

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            Unknown_10h = reader.ReadUInt32();
            Unknown_14h = reader.ReadUInt32();
            Entries = reader.ReadRawArrPtr<Rsc8WaypointRecord>();
            EntriesCount = reader.ReadUInt32();
            Unknown_24h = reader.ReadUInt32();
            Unknown_28h = reader.ReadUInt32();
            Unknown_2Ch = reader.ReadUInt32();
            Entries = reader.ReadRawArrItems(Entries, EntriesCount);
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt32(Unknown_10h);
            writer.WriteUInt32(Unknown_14h);
            writer.WriteRawArrPtr(Entries);
            writer.WriteUInt32(EntriesCount);
            writer.WriteUInt32(Unknown_24h);
            writer.WriteUInt32(Unknown_28h);
            writer.WriteUInt32(Unknown_2Ch);
        }
        public void Read(MetaNodeReader reader)
        {
            Entries = new(reader.ReadStructArray<Rsc8WaypointRecord>("Entries"));
            EntriesCount = (uint)(Entries.Items?.Length ?? 0);
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteStructArray("Entries", Entries.Items);
        }
    }
    public struct Rsc8WaypointRecord
    {
        public Vector3 Position;
        public ushort Flags;
        public byte Heading;
        public byte MoveBlendRatio;
        public byte FreeSpaceOnLeft;
        public byte FreeSpaceOnRight;
        public ushort Unused;
        public override string ToString()
        {
            return $"{Position} : {Flags} {Heading} {MoveBlendRatio} {FreeSpaceOnLeft} {FreeSpaceOnRight} {Unused}";
        }
    }


    public class Rsc8VehicleRecordList : Rsc8FileBase, MetaNode
    {
        public override ulong BlockLength => 0x20;
        public Rsc8Arr<Rsc8VehicleRecord> Entries;

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            Entries = reader.ReadArr<Rsc8VehicleRecord>();
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteArr(Entries);
        }
        public void Read(MetaNodeReader reader)
        {
            Entries = new(reader.ReadStructArray<Rsc8VehicleRecord>("Entries"));
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteStructArray("Entries", Entries.Items);
        }
    }
    public struct Rsc8VehicleRecord
    {
        public uint Time;
        public short VelocityX; //factor to convert to m/s is 273.0583 .. or 1/0.0036622214, or 32767/120
        public short VelocityY;
        public short VelocityZ;
        public sbyte RightX;
        public sbyte RightY;
        public sbyte RightZ;
        public sbyte ForwardX;
        public sbyte ForwardY;
        public sbyte ForwardZ;
        public sbyte SteeringAngle; // factor to convert to game angle is 20  (ie radians)
        public sbyte GasPedalPower; //-100 to +100, negative = reverse
        public sbyte BrakePedalPower;//0 to 100
        public byte HandbrakeUsed;//0 or 1
        public Vector3 Position;

        public Vector3 Velocity
        {
            get
            {
                return new Vector3(VelocityX / 273.0583f, VelocityY / 273.0583f, VelocityZ / 273.0583f);
            }
            set
            {
                VelocityX = (short)Math.Round(value.X * 273.0583f);
                VelocityY = (short)Math.Round(value.Y * 273.0583f);
                VelocityZ = (short)Math.Round(value.Z * 273.0583f);
            }
        }
        public Vector3 Forward
        {
            get
            {
                return new Vector3(ForwardX / 127.0f, ForwardY / 127.0f, ForwardZ / 127.0f);
            }
            set
            {
                ForwardX = (sbyte)Math.Round(value.X * 127.0f);
                ForwardY = (sbyte)Math.Round(value.Y * 127.0f);
                ForwardZ = (sbyte)Math.Round(value.Z * 127.0f);
            }
        }
        public Vector3 Right
        {
            get
            {
                return new Vector3(RightX / 127.0f, RightY / 127.0f, RightZ / 127.0f);
            }
            set
            {
                RightX = (sbyte)Math.Round(value.X * 127.0f);
                RightY = (sbyte)Math.Round(value.Y * 127.0f);
                RightZ = (sbyte)Math.Round(value.Z * 127.0f);
            }
        }
        public float Steering
        {
            get
            {
                return SteeringAngle / 20.0f;
            }
            set
            {
                SteeringAngle = (sbyte)Math.Round(value * 20.0f);
            }
        }
        public float GasPedal
        {
            get
            {
                return GasPedalPower / 100.0f;
            }
            set
            {
                GasPedalPower = (sbyte)Math.Round(value * 100.0f);
            }
        }
        public float BrakePedal
        {
            get
            {
                return BrakePedalPower / 100.0f;
            }
            set
            {
                BrakePedalPower = (sbyte)Math.Round(value * 100.0f);
            }
        }
        public bool Handbrake
        {
            get
            {
                return HandbrakeUsed == 1;
            }
            set
            {
                HandbrakeUsed = value ? (byte)1 : (byte)0;
            }
        }

    }


}
