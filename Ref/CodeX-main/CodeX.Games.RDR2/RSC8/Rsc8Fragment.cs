using System;
using System.Numerics;
using System.Text;
using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.RDR2.RSC8
{
    [TC(typeof(EXP))] public class Rsc8Fragment : Rsc8FileBase, MetaNode
    {
        public override ulong BlockLength => 0xC0;
        public Vector3 BoundingSphereCenter { get; set; }
        public float BoundingSphereRadius { get; set; }
        public Rsc8Ptr<Rsc8FragDrawable> Drawable { get; set; }
        public Rsc8RawPtrArr<Rsc8FragDrawable> DrawableArray { get; set; }
        public Rsc8RawPtrArr<Rsc8StrBlock> DrawableArrayNames { get; set; }
        public uint DrawableArrayCount { get; set; }
        public int DrawableArrayFlag { get; set; }
        public Rsc8Str NameRef { get; set; }
        public Rsc8PtrArr<Rsc8EnvironmentCloth> EnvironmentCloth { get; set; }
        public Rsc8PtrArr<Rsc8CharacterCloth> CharacterCloth { get; set; }
        public ulong Unknown_68h;//0
        public Rsc8Ptr<Rsc8FragBoneTransforms> BoneTransforms { get; set; }
        public byte Unknown_78h;//0
        public byte NmAssetID { get; set; }
        public ushort PaneModelInfosCount { get; set; }
        public uint BreakAndDamageFlags { get; set; }
        public uint Unknown_80h = 0xFFFFFFFF;
        public float Unknown_84h { get; set; }//???
        public Rsc8RawPtrArr<Rsc8FragPaneModelInfo> PaneModelInfos { get; set; } // GTAV: Rsc7FragGlassWindow
        public Rsc8Ptr<Rsc8FragPhysLODGroup> PhysicsLODGroup { get; set; }
        public Rsc8PtrArr<Rsc8FragDrawable> DrawableCloth { get; set; }
        public ulong Unknown_A8h;//0
        public ulong VehicleGlassWindowsPointer;//0
        public ulong Unknown_B8h;//0

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            BoundingSphereCenter = reader.ReadVector3();
            BoundingSphereRadius = reader.ReadSingle();
            Drawable = reader.ReadPtr<Rsc8FragDrawable>();
            DrawableArray = reader.ReadRawPtrArrPtr<Rsc8FragDrawable>();
            DrawableArrayNames = reader.ReadRawPtrArrPtr<Rsc8StrBlock>();
            DrawableArrayCount = reader.ReadUInt32();
            DrawableArrayFlag = reader.ReadInt32();
            NameRef = reader.ReadStr();
            EnvironmentCloth = reader.ReadPtrArr<Rsc8EnvironmentCloth>();
            CharacterCloth = reader.ReadPtrArr<Rsc8CharacterCloth>();
            Unknown_68h = reader.ReadUInt64();
            BoneTransforms = reader.ReadPtr(r => new Rsc8FragBoneTransforms(this));
            Unknown_78h = reader.ReadByte();
            NmAssetID = reader.ReadByte(); // RDR2\common_0.rpf\data\naturalmotion
            PaneModelInfosCount = reader.ReadUInt16();
            BreakAndDamageFlags = reader.ReadUInt32();
            Unknown_80h = reader.ReadUInt32();
            Unknown_84h = reader.ReadSingle();
            PaneModelInfos = reader.ReadRawPtrArrPtr<Rsc8FragPaneModelInfo>();
            PhysicsLODGroup = reader.ReadPtr<Rsc8FragPhysLODGroup>();
            DrawableCloth = reader.ReadPtrArr<Rsc8FragDrawable>();
            Unknown_A8h = reader.ReadUInt64();
            VehicleGlassWindowsPointer = reader.ReadUInt64();
            Unknown_B8h = reader.ReadUInt64();

            if (PaneModelInfosCount != 0)
            {
                PaneModelInfos = reader.ReadRawPtrArrItems(PaneModelInfos, PaneModelInfosCount);
            }

            if (DrawableArrayCount != 0)
            {
                DrawableArray = reader.ReadRawPtrArrItems(DrawableArray, DrawableArrayCount);
                DrawableArrayNames = reader.ReadRawPtrArrItems(DrawableArrayNames, DrawableArrayCount);
                if (DrawableArrayCount > 1)
                { } //no hit
                if (DrawableArrayFlag != 0)
                { } //no hit
            }
            else if (DrawableArrayFlag != -1)
            { } //no hit



#if DEBUG

            if (VFT != 0)
            { }//no hit
            if (Unknown_68h != 0)
            { }//no hit
            if (Unknown_78h != 0)
            { }//no hit
            switch (NmAssetID)
            {
                case 0:
                case 1:
                case 4:
                case 5:
                case 6:
                case 7:
                case 8:
                case 9:
                case 10:
                    break; // only in ped fragtypes!
                case 255:
                    break;
                default:
                    break;//no hit
            }
            if (Unknown_80h != 0xFFFFFFFF)
            { }//no hit
            switch (Unknown_84h)//???
            {
                case -1.0f:
                case -0.4f:
                case 0.0f:
                case 0.001f:
                case 0.1f:
                case 0.2f:
                case 0.4f:
                case 0.5f:
                case 1.0f:
                case 2.0f:
                case 5.0f:
                case 100.0f:
                case 200.0f:
                case 400.0f:
                case 1000.0f:
                    break;
                default:
                    break;//no hit
            }
            if (Unknown_A8h != 0)
            { }//no hit
            if (VehicleGlassWindowsPointer != 0)
            { }//no hit
            if (Unknown_B8h != 0)
            { }//no hit

            //if (Drawable.Item?.Bounds.Item != null)
            //{ }//no hit
            //if (DrawableArray.Items != null)
            //{
            //    foreach (var d in DrawableArray.Items)
            //    {
            //        if (d?.Bounds.Item != null)
            //        { }//no hit
            //    }
            //}
            //if (DrawableCloth.Items != null)
            //{
            //    foreach (var d in DrawableCloth.Items)
            //    {
            //        if (d?.Bounds.Item != null)
            //        { }//no hit
            //    }
            //}

            //var skel = Drawable.Item?.SkeletonData.Item;
            //void testSkel(Rsc8FragDrawable[] arr, bool testeq = false)
            //{
            //    if (arr == null) return;
            //    foreach (var d in arr)
            //    {
            //        if (d == null) continue;
            //        if (testeq)
            //        {
            //            if (d.SkeletonData.Item == skel)
            //            { }//no hit
            //        }
            //        else
            //        {
            //            if (d.SkeletonData.Item != skel)
            //            { }//no hit
            //        }
            //    }
            //}
            //testSkel(DrawableArray.Items, true);
            //testSkel(DrawableCloth.Items, true);
            //testSkel(PhysicsLODGroup.Item?.PhysicsLOD1.Item?.Drawables1.Items);
            //testSkel(PhysicsLODGroup.Item?.PhysicsLOD1.Item?.Drawables2.Items);
            //testSkel(PhysicsLODGroup.Item?.PhysicsLOD2.Item?.Drawables1.Items);
            //testSkel(PhysicsLODGroup.Item?.PhysicsLOD2.Item?.Drawables2.Items);
            //testSkel(PhysicsLODGroup.Item?.PhysicsLOD3.Item?.Drawables1.Items);
            //testSkel(PhysicsLODGroup.Item?.PhysicsLOD3.Item?.Drawables2.Items);


#endif
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteVector3(BoundingSphereCenter);
            writer.WriteSingle(BoundingSphereRadius);
            writer.WritePtr(Drawable);
            writer.WriteRawPtrArr(DrawableArray);
            writer.WriteRawPtrArr(DrawableArrayNames);
            writer.WriteUInt32(DrawableArrayCount);
            writer.WriteInt32(DrawableArrayFlag);
            writer.WriteStr(NameRef);
            writer.WritePtrArr(EnvironmentCloth);
            writer.WritePtrArr(CharacterCloth);
            writer.WriteUInt64(Unknown_68h);
            writer.WritePtr(BoneTransforms);
            writer.WriteByte(Unknown_78h);
            writer.WriteByte(NmAssetID);
            writer.WriteUInt16(PaneModelInfosCount);
            writer.WriteUInt32(BreakAndDamageFlags);
            writer.WriteUInt32(Unknown_80h);
            writer.WriteSingle(Unknown_84h);
            writer.WriteRawPtrArr(PaneModelInfos);
            writer.WritePtr(PhysicsLODGroup);
            writer.WritePtrArr(DrawableCloth);
            writer.WriteUInt64(Unknown_A8h);
            writer.WriteUInt64(VehicleGlassWindowsPointer);
            writer.WriteUInt64(Unknown_B8h);
        }
        public void Read(MetaNodeReader reader)
        {
            NameRef = new(reader.ReadString("Name"));
            BoundingSphereCenter = reader.ReadVector3("BoundingSphereCenter");
            BoundingSphereRadius = reader.ReadSingle("BoundingSphereRadius");
            NmAssetID = reader.ReadByte("NmAssetID");
            BreakAndDamageFlags = reader.ReadUInt32("BreakAndDamageFlags");
            Unknown_84h = reader.ReadSingle("Unknown_84h");
            Drawable = new(reader.ReadNode<Rsc8FragDrawable>("Drawable"));
            var names = reader.ReadStringArray("DrawableArrayNames");
            var namescount = names?.Length ?? 0;
            var nameblocks = (namescount != 0) ? new Rsc8StrBlock[names.Length] : null;
            for (int i = 0; i < namescount; i++)
            {
                nameblocks[i] = new(names[i]);//TODO: improve this
            }
            DrawableArrayNames = new(nameblocks);
            DrawableArray = new(reader.ReadNodeArray<Rsc8FragDrawable>("DrawableArray"));
            DrawableArrayCount = (uint)(DrawableArray.Items?.Length ?? 0);
            DrawableArrayFlag = (DrawableArrayCount == 0) ? -1 : 0;
            EnvironmentCloth = new(reader.ReadNodeArray<Rsc8EnvironmentCloth>("EnvironmentCloth"));
            CharacterCloth = new(reader.ReadNodeArray<Rsc8CharacterCloth>("CharacterCloth"));
            BoneTransforms = new(new(reader.ReadMatrix3x4Array("BoneTransforms")));
            PaneModelInfos = new(reader.ReadNodeArray<Rsc8FragPaneModelInfo>("PaneModelInfos"));
            PaneModelInfosCount = (ushort)(PaneModelInfos.Items?.Length ?? 0);
            PhysicsLODGroup = new(reader.ReadNode<Rsc8FragPhysLODGroup>("PhysicsLODGroup"));
            DrawableCloth = new(reader.ReadNodeArray<Rsc8FragDrawable>("DrawableCloth"));


            var skel = Drawable.Item?.SkeletonData.Item;
            void applySkel(Rsc8FragDrawable[] arr)
            {
                if (arr == null) return;
                foreach (var d in arr)
                {
                    if (d == null) continue;
                    d.SkeletonData = new(skel);
                }
            }
            if (PhysicsLODGroup.Item != null)
            {
                applySkel(PhysicsLODGroup.Item.PhysicsLOD1.Item?.Drawables1.Items);
                applySkel(PhysicsLODGroup.Item.PhysicsLOD1.Item?.Drawables2.Items);
                applySkel(PhysicsLODGroup.Item.PhysicsLOD2.Item?.Drawables1.Items);
                applySkel(PhysicsLODGroup.Item.PhysicsLOD2.Item?.Drawables2.Items);
                applySkel(PhysicsLODGroup.Item.PhysicsLOD3.Item?.Drawables1.Items);
                applySkel(PhysicsLODGroup.Item.PhysicsLOD3.Item?.Drawables2.Items);
            }

        }
        public void Write(MetaNodeWriter writer)
        {
            if (Drawable.Item != null) Drawable.Item.FragSkeletonExport = true;
            if (DrawableArray.Items != null)
            {
                foreach (var d in DrawableArray.Items)
                {
                    if (d != null) d.FragSkeletonExport = true;
                }
            }
            if (DrawableCloth.Items != null)
            {
                foreach (var d in DrawableCloth.Items)
                {
                    if (d != null) d.FragSkeletonExport = true;
                }
            }

            writer.WriteUInt32("@version", 0);
            writer.WriteString("Name", NameRef.Value);
            writer.WriteVector3("BoundingSphereCenter", BoundingSphereCenter);
            writer.WriteSingle("BoundingSphereRadius", BoundingSphereRadius);
            writer.WriteByte("NmAssetID", NmAssetID);
            writer.WriteUInt32("BreakAndDamageFlags", BreakAndDamageFlags);
            writer.WriteSingle("Unknown_84h", Unknown_84h);
            writer.WriteNode("Drawable", Drawable.Item);
            var names = (DrawableArrayNames.Items != null) ? new string[DrawableArrayNames.Items.Length] : null;
            var namescount = names?.Length ?? 0;
            for (int i = 0; i < namescount; i++)
            {
                names[i] = DrawableArrayNames.Items[i].Value;//TODO: improve this
            }
            writer.WriteStringArray("DrawableArrayNames", names);
            writer.WriteNodeArray("DrawableArray", DrawableArray.Items);
            writer.WriteNodeArray("EnvironmentCloth", EnvironmentCloth.Items);
            writer.WriteNodeArray("CharacterCloth", CharacterCloth.Items);
            writer.WriteMatrix3x4Array("BoneTransforms", BoneTransforms.Item?.Items);
            writer.WriteNodeArray("PaneModelInfos", PaneModelInfos.Items);
            writer.WriteNode("PhysicsLODGroup", PhysicsLODGroup.Item);
            writer.WriteNodeArray("DrawableCloth", DrawableCloth.Items);
        }
    }

    [TC(typeof(EXP))] public class Rsc8FragPhysLODGroup : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x30;
        public ulong VFT;//0
        public ulong Unknown_08h;//0
        public Rsc8Ptr<Rsc8FragPhysLOD> PhysicsLOD1 { get; set; }
        public Rsc8Ptr<Rsc8FragPhysLOD> PhysicsLOD2 { get; set; }
        public Rsc8Ptr<Rsc8FragPhysLOD> PhysicsLOD3 { get; set; }
        public ulong Unknown_28h;//0

        public override void Read(Rsc8DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            PhysicsLOD1 = reader.ReadPtr<Rsc8FragPhysLOD>();
            PhysicsLOD2 = reader.ReadPtr<Rsc8FragPhysLOD>();
            PhysicsLOD3 = reader.ReadPtr<Rsc8FragPhysLOD>();
            Unknown_28h = reader.ReadUInt64();

            if (VFT != 0)
            { }//no hit
            if (Unknown_08h != 0)
            { }//no hit
            if (Unknown_28h != 0)
            { }//no hit
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_08h);
            writer.WritePtr(PhysicsLOD1);
            writer.WritePtr(PhysicsLOD2);
            writer.WritePtr(PhysicsLOD3);
            writer.WriteUInt64(Unknown_28h);
        }
        public void Read(MetaNodeReader reader)
        {
            PhysicsLOD1 = new(reader.ReadNode<Rsc8FragPhysLOD>("PhysicsLOD1"));
            PhysicsLOD2 = new(reader.ReadNode<Rsc8FragPhysLOD>("PhysicsLOD2"));
            PhysicsLOD3 = new(reader.ReadNode<Rsc8FragPhysLOD>("PhysicsLOD3"));
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteNode("PhysicsLOD1", PhysicsLOD1.Item);
            writer.WriteNode("PhysicsLOD2", PhysicsLOD2.Item);
            writer.WriteNode("PhysicsLOD3", PhysicsLOD3.Item);
        }
    }

    [TC(typeof(EXP))] public class Rsc8FragPhysLOD : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x160;
        public ulong VFT;//0
        public ulong Unknown_08h;//0
        public ulong Unknown_10h;//0
        public float Unknown_18h;//0
        public float Unknown_1Ch { get; set; }
        public Rsc8Ptr<Rsc8FragPhysArticulatedBodyType> ArticulatedBodyType { get; set; }
        public Rsc8RawArr<float> ChildrenUnkFloats0 { get; set; }
        public Vector4 Unknown_30h;//0
        public Vector4 Unknown_40h { get; set; }//position offset?
        public Vector4 Unknown_50h;//0
        public Vector4 DampingLinearC;//0
        public Vector4 DampingLinearV;//0
        public Vector4 DampingLinearV2;//0
        public Vector4 DampingAngularC;//0
        public Vector4 DampingAngularV;//0
        public Vector4 DampingAngularV2;//0
        public ulong Unknown_C0h;//0
        public Rsc8RawPtrArr<Rsc8FragPhysGroup> Groups { get; set; }
        public Rsc8Ptr<Rsc8FragPhysArchetype> Archetype { get; set; }
        public Rsc8Ptr<Rsc8FragTypeConnections> FragTypeConnections { get; set; }
        public Rsc8Ptr<Rsc8Bounds> Bounds { get; set; }
        public Rsc8RawArr<Vector4> ChildrenInertiaTensors { get; set; }
        public Rsc8RawArr<Vector4> ChildrenUnkVecs { get; set; }
        public ulong RuntimeTypeExtension;//0
        public Rsc8RawArr<ushort> UnknownData1 { get; set; }
        public Rsc8RawArr<ushort> UnknownData2 { get; set; }
        public Rsc8RawArr<ushort> ChildrenUnkShorts { get; set; }
        public Rsc8RawPtrArr<Rsc8FragDrawable> Drawables1 { get; set; }
        public Rsc8RawPtrArr<Rsc8FragDrawable> Drawables2 { get; set; }
        public Rsc8RawArr<float> ChildrenUnkFloats1 { get; set; }
        public Rsc8RawArr<float> ChildrenUnkFloats2 { get; set; }
        public uint UnknownData1Count { get; set; }
        public uint UnknownData2Count { get; set; }
        public ushort GroupsCount { get; set; }
        public ushort RootGroupsCount { get; set; }
        public ushort Unknown_144h = 1; // 0x1
        public ushort ChildrenCount { get; set; }
        public ulong Unknown_148h;//0
        public ulong Unknown_150h;//0
        public ulong Unknown_158h;//0

        public override void Read(Rsc8DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            Unknown_10h = reader.ReadUInt64();
            Unknown_18h = reader.ReadSingle();
            Unknown_1Ch = reader.ReadSingle();
            ArticulatedBodyType = reader.ReadPtr<Rsc8FragPhysArticulatedBodyType>();
            ChildrenUnkFloats0 = reader.ReadRawArrPtr<float>();
            Unknown_30h = reader.ReadVector4();                                         //subclass..?
            Unknown_40h = reader.ReadVector4();
            Unknown_50h = reader.ReadVector4();
            DampingLinearC = reader.ReadVector4();
            DampingLinearV = reader.ReadVector4();
            DampingLinearV2 = reader.ReadVector4();
            DampingAngularC = reader.ReadVector4();
            DampingAngularV = reader.ReadVector4();
            DampingAngularV2 = reader.ReadVector4();
            Unknown_C0h = reader.ReadUInt64();                                          //subclass..?
            Groups = reader.ReadRawPtrArrPtr<Rsc8FragPhysGroup>();
            Archetype = reader.ReadPtr<Rsc8FragPhysArchetype>();
            FragTypeConnections = reader.ReadPtr<Rsc8FragTypeConnections>();
            Bounds = reader.ReadPtr(Rsc8Bounds.Create);
            ChildrenInertiaTensors = reader.ReadRawArrPtr<Vector4>();
            ChildrenUnkVecs = reader.ReadRawArrPtr<Vector4>();
            RuntimeTypeExtension = reader.ReadUInt64();
            UnknownData1 = reader.ReadRawArrPtr<ushort>();
            UnknownData2 = reader.ReadRawArrPtr<ushort>();
            ChildrenUnkShorts = reader.ReadRawArrPtr<ushort>();
            Drawables1 = reader.ReadRawPtrArrPtr<Rsc8FragDrawable>();
            Drawables2 = reader.ReadRawPtrArrPtr<Rsc8FragDrawable>();
            ChildrenUnkFloats1 = reader.ReadRawArrPtr<float>();
            ChildrenUnkFloats2 = reader.ReadRawArrPtr<float>();
            UnknownData1Count = reader.ReadUInt32();                                    //subclass..?
            UnknownData2Count = reader.ReadUInt32();
            GroupsCount = reader.ReadUInt16();
            RootGroupsCount = reader.ReadUInt16();
            Unknown_144h = reader.ReadUInt16();
            ChildrenCount = reader.ReadUInt16();
            Unknown_148h = reader.ReadUInt64();
            Unknown_150h = reader.ReadUInt64();
            Unknown_158h = reader.ReadUInt64();
            
            ChildrenUnkFloats0 = reader.ReadRawArrItems(ChildrenUnkFloats0, ChildrenCount); //subclass..?
            Groups = reader.ReadRawPtrArrItems(Groups, GroupsCount);
            ChildrenInertiaTensors = reader.ReadRawArrItems(ChildrenInertiaTensors, ChildrenCount);
            ChildrenUnkVecs = reader.ReadRawArrItems(ChildrenUnkVecs, ChildrenCount);
            UnknownData1 = reader.ReadRawArrItems(UnknownData1, UnknownData1Count);
            UnknownData2 = reader.ReadRawArrItems(UnknownData2, UnknownData2Count);
            ChildrenUnkShorts = reader.ReadRawArrItems(ChildrenUnkShorts, ChildrenCount);
            Drawables1 = reader.ReadRawPtrArrItems(Drawables1, ChildrenCount);
            Drawables2 = reader.ReadRawPtrArrItems(Drawables2, ChildrenCount);
            ChildrenUnkFloats1 = reader.ReadRawArrItems(ChildrenUnkFloats1, ChildrenCount);
            ChildrenUnkFloats2 = reader.ReadRawArrItems(ChildrenUnkFloats2, ChildrenCount);


            if (Archetype.Item?.Bounds.Item != Bounds.Item)
            { }//no hit
            if (VFT != 0)
            { }//no hit
            if (Unknown_08h != 0)
            { }//no hit
            if (Unknown_10h != 0)
            { }//no hit
            if (Unknown_18h != 0)
            { }//no hit
            switch (Unknown_1Ch)
            {
                case -1:
                case 0:
                case 250:
                case 200:
                case 5:
                case 50:
                case 60:
                case 24:
                case 220:
                case 30:
                case 210:
                case 90:
                case 10:
                    break;//etc
                default:
                    break;
            }
            if (Unknown_30h != Vector4.Zero)
            { }//no hit
            if (Unknown_50h != Vector4.Zero)
            { }//no hit
            if (DampingLinearC != Vector4.Zero)
            { }//no hit
            if (DampingLinearV != Vector4.Zero)
            { }//no hit
            if (DampingLinearV2 != Vector4.Zero)
            { }//no hit
            if (DampingAngularC != Vector4.Zero)
            { }//no hit
            if (DampingAngularV != Vector4.Zero)
            { }//no hit
            if (DampingAngularV2 != Vector4.Zero)
            { }//no hit
            if (Unknown_C0h != 0)
            { }//no hit
            if (RuntimeTypeExtension != 0)
            { }//no hit
            if (Unknown_144h != 1)
            { }//no hit
            if (Unknown_148h != 0)
            { }//no hit
            if (Unknown_150h != 0)
            { }//no hit
            if (Unknown_158h != 0)
            { }//no hit


            //var rootcount = 0;
            //if (Groups.Items != null)
            //{
            //    foreach (var group in Groups.Items)
            //    {
            //        if (group.ParentIndex == 0xffff) rootcount++;
            //    }
            //}
            //if (rootcount != RootGroupsCount)
            //{ }//no hit
            //if (Groups.Items != null)
            //{
            //    for (int i = 0; i < Groups.Items.Length; i++)
            //    {
            //        var group = Groups.Items[i];
            //        var cgc = 0;
            //        var cci = -1;
            //        for (int j = 0; j < Groups.Items.Length; j++)
            //        {
            //            var gg = Groups.Items[j];
            //            if (gg.ParentIndex == i)
            //            {
            //                cgc++;
            //                if (cci < 0) cci = j;
            //            }
            //        }
            //        if (group.ChildGroupCount != cgc)
            //        { }//no hit
            //        if (group.ChildGroupIndex != (ushort)cci)
            //        { }//no hit
            //    }
            //}

            //if (Bounds.Item is not Rsc8BoundComposite)
            //{ }//no hit
            //if (Bounds.Item is Rsc8BoundComposite bcomp)
            //{
            //    var barr = bcomp.Bounds.Items;
            //    var darr = Drawables1.Items;
            //    var bcnt = barr?.Length ?? 0;
            //    var dcnt = darr?.Length ?? 0;
            //    if (dcnt > bcnt)
            //    { }//some hits?
            //    var cnt = Math.Min(dcnt, bcnt);
            //    for (int i = 0; i < cnt; i++)
            //    {
            //        var b = barr[i];
            //        var d = darr[i];
            //        if (d?.Bounds.Item != b)
            //        { }//no hit
            //    }
            //}
            //if (Drawables2.Items != null)
            //{
            //    foreach (var d in Drawables2.Items)
            //    {
            //        if (d?.Bounds.Item != null)
            //        { }//hits here - these bounds need to be in XML!
            //    }
            //}

        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_08h);
            writer.WriteUInt64(Unknown_10h);
            writer.WriteSingle(Unknown_18h);
            writer.WriteSingle(Unknown_1Ch);
            writer.WritePtr(ArticulatedBodyType);
            writer.WriteRawArrPtr(ChildrenUnkFloats0);
            writer.WriteVector4(Unknown_30h);
            writer.WriteVector4(Unknown_40h);
            writer.WriteVector4(Unknown_50h);
            writer.WriteVector4(DampingLinearC);
            writer.WriteVector4(DampingLinearV);
            writer.WriteVector4(DampingLinearV2);
            writer.WriteVector4(DampingAngularC);
            writer.WriteVector4(DampingAngularV);
            writer.WriteVector4(DampingAngularV2);
            writer.WriteUInt64(Unknown_C0h);
            writer.WriteRawPtrArr(Groups);
            writer.WritePtr(Archetype);
            writer.WritePtr(FragTypeConnections);
            writer.WritePtr(Bounds);
            writer.WriteRawArrPtr(ChildrenInertiaTensors);
            writer.WriteRawArrPtr(ChildrenUnkVecs);
            writer.WriteUInt64(RuntimeTypeExtension);
            writer.WriteRawArrPtr(UnknownData1);
            writer.WriteRawArrPtr(UnknownData2);
            writer.WriteRawArrPtr(ChildrenUnkShorts);
            writer.WriteRawPtrArr(Drawables1);
            writer.WriteRawPtrArr(Drawables2);
            writer.WriteRawArrPtr(ChildrenUnkFloats1);
            writer.WriteRawArrPtr(ChildrenUnkFloats2);
            writer.WriteUInt32(UnknownData1Count);
            writer.WriteUInt32(UnknownData2Count);
            writer.WriteUInt16(GroupsCount);
            writer.WriteUInt16(RootGroupsCount);
            writer.WriteUInt16(Unknown_144h);
            writer.WriteUInt16(ChildrenCount);
            writer.WriteUInt64(Unknown_148h);
            writer.WriteUInt64(Unknown_150h);
            writer.WriteUInt64(Unknown_158h);
        }
        public void Read(MetaNodeReader reader)
        {
            Unknown_1Ch = reader.ReadSingle("Unknown1C");
            Unknown_40h = reader.ReadVector4("Unknown40");
            Archetype = new(reader.ReadNode<Rsc8FragPhysArchetype>("Archetype"));
            Groups = new(reader.ReadNodeArray<Rsc8FragPhysGroup>("Groups"));
            UnknownData1 = new(reader.ReadUInt16Array("UnknownData1"));
            UnknownData2 = new(reader.ReadUInt16Array("UnknownData2"));
            ChildrenUnkFloats0 = new(reader.ReadSingleArray("ChildrenUnkFloats0"));
            ChildrenUnkFloats1 = new(reader.ReadSingleArray("ChildrenUnkFloats1"));
            ChildrenUnkFloats2 = new(reader.ReadSingleArray("ChildrenUnkFloats2"));
            ChildrenUnkShorts = new(reader.ReadUInt16Array("ChildrenUnkShorts"));
            ChildrenUnkVecs = new(reader.ReadVector4Array("ChildrenUnkVecs"));
            ChildrenInertiaTensors = new(reader.ReadVector4Array("ChildrenInertiaTensors"));
            Drawables1 = new(reader.ReadNodeArray<Rsc8FragDrawable>("Drawables1"));
            Drawables2 = new(reader.ReadNodeArray<Rsc8FragDrawable>("Drawables2"));
            Bounds = new(reader.ReadNode("Bounds", Rsc8Bounds.Create));
            ArticulatedBodyType = new(reader.ReadNode<Rsc8FragPhysArticulatedBodyType>("ArticulatedBodyType"));
            var conns = reader.ReadStructArray<Rsc8FragTypeConnection>("FragTypeConnections");
            FragTypeConnections = new((conns != null) ? new(conns) : null);

            UnknownData1Count = (uint)(UnknownData1.Items?.Length ?? 0);
            UnknownData2Count = (uint)(UnknownData2.Items?.Length ?? 0);
            GroupsCount = (ushort)(Groups.Items?.Length ?? 0);
            ChildrenCount = (ushort)(ChildrenUnkFloats0.Items?.Length ?? 0);//CHECK!
            if (Archetype.Item != null)
            {
                Archetype.Item.Bounds = new(Bounds.Item);
            }
            if (Bounds.Item is Rsc8BoundComposite bcomp)//assign bounds children to drawables
            {
                var darr = Drawables1.Items; //(Drawables2 have their own bounds)
                var dcnt = darr?.Length ?? 0;
                var barr = bcomp.Bounds.Items;
                var bcnt = barr?.Length ?? 0;
                if (bcnt != dcnt)
                { }
                var cnt = Math.Min(dcnt, bcnt);
                for (int i = 0; i < cnt; i++)
                {
                    var d = darr[i];
                    var b = barr[i];
                    if (d != null)
                    {
                        d.Bounds = new(b);
                    }
                }
            }
            else
            { }//don't go here

            var rootcount = 0;
            if (Groups.Items != null)
            {
                for (int i = 0; i < Groups.Items.Length; i++)
                {
                    var group = Groups.Items[i];
                    if (group.ParentIndex == 0xFFFF) rootcount++;
                    var cgc = 0;
                    var cci = -1;
                    for (int j = 0; j < Groups.Items.Length; j++)//ouch, but ok
                    {
                        var gg = Groups.Items[j];
                        if (gg.ParentIndex == i)
                        {
                            cgc++;
                            if (cci < 0) cci = j;
                        }
                    }
                    group.ChildGroupCount = (ushort)cgc;
                    group.ChildGroupIndex = (ushort)cci;
                }
            }
            RootGroupsCount = (ushort)rootcount;

        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteSingle("Unknown1C", Unknown_1Ch);
            writer.WriteVector4("Unknown40", Unknown_40h);
            writer.WriteNode("Archetype", Archetype.Item);
            writer.WriteNodeArray("Groups", Groups.Items);
            writer.WriteUInt16Array("UnknownData1", UnknownData1.Items);
            writer.WriteUInt16Array("UnknownData2", UnknownData2.Items);
            writer.WriteSingleArray("ChildrenUnkFloats0", ChildrenUnkFloats0.Items);
            writer.WriteSingleArray("ChildrenUnkFloats1", ChildrenUnkFloats1.Items);
            writer.WriteSingleArray("ChildrenUnkFloats2", ChildrenUnkFloats2.Items);
            writer.WriteUInt16Array("ChildrenUnkShorts", ChildrenUnkShorts.Items);
            writer.WriteVector4Array("ChildrenUnkVecs", ChildrenUnkVecs.Items);
            writer.WriteVector4Array("ChildrenInertiaTensors", ChildrenInertiaTensors.Items);
            writer.WriteNodeArray("Drawables1", Drawables1.Items);
            writer.WriteNodeArray("Drawables2", Drawables2.Items);
            writer.WriteNode("Bounds", Bounds.Item);
            writer.WriteNode("ArticulatedBodyType", ArticulatedBodyType.Item);
            writer.WriteStructArray("FragTypeConnections", FragTypeConnections.Item?.Items.Items);
        }
    }

    [TC(typeof(EXP))] public class Rsc8FragTypeConnections : Rsc8BlockBase
    {
        public override ulong BlockLength => 0x10;
        public Rsc8Arr<Rsc8FragTypeConnection> Items { get; set; }

        public Rsc8FragTypeConnections() { }
        public Rsc8FragTypeConnections(Rsc8FragTypeConnection[] items)
        {
            Items = new(items);
        }

        public override void Read(Rsc8DataReader reader)
        {
            Items = reader.ReadArr<Rsc8FragTypeConnection>();

            //if (Items.Items != null)
            //{
            //    foreach (var item in Items.Items)
            //    {
            //        if (item.Unknown00 != 0)
            //        { }//no hit
            //        if (item.Unknown08 != 0)
            //        { }//no hit
            //    }
            //}
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteArr(Items);
        }
    }

    [TC(typeof(EXP))] public struct Rsc8FragTypeConnection
    {
        public ulong Unknown00;//0
        public ulong Unknown08;//0
        public ushort Unknown10;
        public ushort Unknown12;
        public float Unknown14;

        public override string ToString()
        {
            return $"{Unknown00}, {Unknown08}, {Unknown10}, {Unknown12}, {Unknown14}";
        }
    }

    [TC(typeof(EXP))] public class Rsc8FragDrawable : Rsc8DrawableBase
    {
        public override ulong BlockLength => base.BlockLength + 0xA0;//0x150
        public Matrix4x4 FragMatrix { get; set; }
        public Rsc8Ptr<Rsc8Bounds> Bounds { get; set; }
        public Rsc8PtrArr<Rsc8Bounds> ExtraBounds { get; set; } // maybe not - pointers inside array are always null
        public Rsc8RawArr<Matrix4x4> ExtraMatrices { get; set; }
        public ushort ExtraMatricesCount { get; set; }
        public ushort Unknown_112h = 1; // 0x1
        public uint Unknown_114h;//0
        public ulong LocatorPointer; // 0x0000000000000000
        public ulong Unknown_120h; // 0x0000000000000000
        public ulong Unknown_128h; // 0x0000000000000000
        public Rsc8Str FragName { get; set; }
        public Rsc8Arr<ulong> FragAnimations { get; set; } // always empty
        public ulong Unknown_148h { get; set; }//0
        public bool FragSkeletonExport;//used by CodeX to control exporting the skeleton only for root drawables

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            FragMatrix = reader.ReadStruct<Matrix4x4>();
            Bounds = reader.ReadPtr(Rsc8Bounds.Create);
            ExtraBounds = reader.ReadPtrArr(Rsc8Bounds.Create);
            ExtraMatrices = reader.ReadRawArrPtr<Matrix4x4>();
            ExtraMatricesCount = reader.ReadUInt16();
            Unknown_112h = reader.ReadUInt16();
            Unknown_114h = reader.ReadUInt32();
            LocatorPointer = reader.ReadUInt64();
            Unknown_120h = reader.ReadUInt64();
            Unknown_128h = reader.ReadUInt64();
            FragName = reader.ReadStr();
            FragAnimations = reader.ReadArr<ulong>();
            Unknown_148h = reader.ReadUInt64();

            if (Bounds.Item != null)
            {
                Bounds.Item.Owner = this;
                Collider = Bounds.Item;
            }
            if (ExtraBounds.Count > 0)
            {
                foreach (var item in ExtraBounds.Items)
                {
                    if (item != null)
                    {
                        item.Owner = this;//no hit...
                    }
                }
            }
            if (ExtraMatricesCount > 0)
            {
                ExtraMatrices = reader.ReadRawArrItems(ExtraMatrices, ExtraMatricesCount);
            }


            if (ExtraBounds.Count != ExtraBounds.Capacity)
            { }//no hit
            if (ExtraMatricesCount != ExtraBounds.Count)
            { }//no hit
            if (Unknown_112h != 1)
            { }//no hit
            if (Unknown_114h != 0)
            { }//no hit
            if (LocatorPointer != 0)
            { }//no hit
            if (Unknown_120h != 0)
            { }//no hit
            if (Unknown_128h != 0)
            { }//no hit
            if (FragAnimations.Position != 0)
            { }//no hit
            if (FragAnimations.Count != 0)
            { }//no hit
            if (FragAnimations.Capacity != 0)
            { }//no hit
            if (FragAnimations.Unknown != 0)
            { }//no hit
            if (Unknown_148h != 0)
            { }//no hit
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteStruct(FragMatrix);
            writer.WritePtr(Bounds);
            writer.WritePtrArr(ExtraBounds);
            writer.WriteRawArrPtr(ExtraMatrices);
            writer.WriteUInt16(ExtraMatricesCount);
            writer.WriteUInt16(Unknown_112h);
            writer.WriteUInt32(Unknown_114h);
            writer.WriteUInt64(LocatorPointer);
            writer.WriteUInt64(Unknown_120h);
            writer.WriteUInt64(Unknown_128h);
            writer.WriteStr(FragName);
            writer.WriteArr(FragAnimations);
            writer.WriteUInt64(Unknown_148h);
        }
        public override void Read(MetaNodeReader reader)
        {
            var name = reader.ReadString("FragName");
            FragName = new(string.IsNullOrEmpty(name) ? null : name);
            FragMatrix = reader.ReadMatrix4x4("FragMatrix");
            ExtraMatrices = new(reader.ReadMatrix4x4Array("ExtraMatrices"));
            ExtraMatricesCount = (ushort)(ExtraMatrices.Items?.Length ?? 0);
            base.Read(reader);
            Bounds = new(reader.ReadNode("Bounds", Rsc8Bounds.Create));//if the parent is a composite - owner will set it!
            //ExtraBounds = new(reader.ReadNodeArray("ExtraBounds", Rsc8Bounds.Create));
            ExtraBounds = new((ExtraMatricesCount != 0) ? new Rsc8Bounds[ExtraMatricesCount] : null);
        }
        public override void Write(MetaNodeWriter writer)
        {
            var skel = SkeletonData;
            if (FragSkeletonExport == false)
            {
                SkeletonData = new();//only allow root drawables to export a skeleton..
            }

            writer.WriteString("FragName", FragName.Value);
            writer.WriteMatrix4x4("FragMatrix", FragMatrix);
            writer.WriteMatrix4x4Array("ExtraMatrices", ExtraMatrices.Items);
            base.Write(writer);
            if (Bounds.Item?.Parent == null)
            {
                writer.WriteNode("Bounds", Bounds.Item);//when the parent isn't a composite, need to output this. otherwise, owner will set it
            }
            //writer.WriteNodeArray("ExtraBounds", ExtraBounds.Items);

            SkeletonData = skel;//make sure to restore the old skeleton after exporting...
        }

        public override string ToString()
        {
            return FragName.Value ?? base.ToString();
        }
    }

    [TC(typeof(EXP))] public class Rsc8FragBoneTransforms : Rsc8BlockBase
    {
        public override ulong BlockLength => (ulong)(0x20 + ((Items?.Length ?? 0) * 0x30));
        public ulong Unknown_00h;//0
        public ulong Unknown_08h;//0
        public byte ItemCount1 { get; set; }
        public byte ItemCount2 { get; set; }
        public ushort Unknown_12h;//0
        public uint Unknown_14h;//0
        public ulong Unknown_18h;//0
        public Matrix3x4[] Items { get; set; }
        public uint BoneCount;//needed since the actual bones count could be more than 255 (counts are only bytes!)

        public Rsc8FragBoneTransforms() { }
        public Rsc8FragBoneTransforms(Rsc8Fragment owner)
        {
            var skel = owner?.Drawable.Item?.SkeletonData.Item;
            var bones = skel?.BoneData.Items;
            BoneCount = (uint)(bones?.Length ?? 0);//crazy that we have to do this really
        }
        public Rsc8FragBoneTransforms(Matrix3x4[] items)
        {
            Items = items;
            ItemCount1 = (byte)(items?.Length ?? 0);
            ItemCount2 = ItemCount1;
            BoneCount = (uint)(items?.Length ?? 0);
        }

        public override void Read(Rsc8DataReader reader)
        {
            Unknown_00h = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            ItemCount1 = reader.ReadByte();
            ItemCount2 = reader.ReadByte();
            Unknown_12h = reader.ReadUInt16();
            Unknown_14h = reader.ReadUInt32();
            Unknown_18h = reader.ReadUInt64();
            Items = reader.ReadStructArray<Matrix3x4>(BoneCount);

            if ((BoneCount & 0xFF) != ItemCount1)
            { }//no hit
            if (Unknown_00h != 0)
            { }//no hit
            if (Unknown_08h != 0)
            { }//no hit
            if (ItemCount1 != ItemCount2)
            { }//no hit
            if (Unknown_12h != 0)
            { }//no hit
            if (Unknown_14h != 0)
            { }//no hit
            if (Unknown_18h != 0)
            { }//no hit
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(Unknown_00h);
            writer.WriteUInt64(Unknown_08h);
            writer.WriteByte(ItemCount1);
            writer.WriteByte(ItemCount2);
            writer.WriteUInt16(Unknown_12h);
            writer.WriteUInt32(Unknown_14h);
            writer.WriteUInt64(Unknown_18h);
            writer.WriteStructArray(Items);
        }
    }

    [TC(typeof(EXP))] public class Rsc8FragPhysArchetype : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => 0xD0;
        public ulong VFT;//0
        public ulong Unknown_08h; // 0x0000000000000000
        public ulong ArchetypeType = 2;
        public Rsc8Str Name { get; set; }
        public Rsc8Ptr<Rsc8Bounds> Bounds { get; set; }
        public Rsc8BoundFlags TypeFlags { get; set; }
        public ulong IncludeFlags { get; set; } = 0xffffffffffffffff;//Rsc8BoundFlags mask?
        public ushort PropertyFlags;//0
        public ushort NumRefs = 1;
        public uint Unknown_3Ch;//0
        public Vector4 Mass { get; set; } //in pounds, of course
        public Vector4 MassInv { get; set; }
        public float GravityFactor { get; set; }
        public float MaxSpeed { get; set; }
        public float MaxAngSpeed { get; set; }
        public float BuoyancyFactor { get; set; }
        public Vector4 LinearC { get; set; }   // 0.0 0.0 0.0 0x7f800001
        public Vector4 LinearV { get; set; }   // 0.0 0.0 0.0 0x7f800001
        public Vector4 LinearV2 { get; set; }  // 0.0 0.0 0.0 0x7f800001
        public Vector4 AngularC { get; set; }  // 0.0 0.0 0.0 0x7f800001
        public Vector4 AngularV { get; set; }  // 0.0 0.0 0.0 0x7f800001
        public Vector4 AngularV2 { get; set; } // 0.0 0.0 0.0 0x7f800001

        public override void Read(Rsc8DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            ArchetypeType = reader.ReadUInt64();            // rage__phArchetypeBase
            Name = reader.ReadStr();                        // rage__phArchetype
            Bounds = reader.ReadPtr(Rsc8Bounds.Create);
            TypeFlags = (Rsc8BoundFlags)reader.ReadUInt64();
            IncludeFlags = reader.ReadUInt64();
            PropertyFlags = reader.ReadUInt16();
            NumRefs = reader.ReadUInt16();
            Unknown_3Ch = reader.ReadUInt32();
            Mass = reader.ReadVector4();                    // rage__phArchetypePhys
            MassInv = reader.ReadVector4();
            GravityFactor = reader.ReadSingle();
            MaxSpeed = reader.ReadSingle();
            MaxAngSpeed = reader.ReadSingle();
            BuoyancyFactor = reader.ReadSingle();
            LinearC = reader.ReadVector4();                 // rage__phArchetypeDamp
            LinearV = reader.ReadVector4();
            LinearV2 = reader.ReadVector4();
            AngularC = reader.ReadVector4();
            AngularV = reader.ReadVector4();
            AngularV2 = reader.ReadVector4();

            if (VFT != 0)
            { }//no hit
            if (Unknown_08h != 0)
            { }//no hit
            if (ArchetypeType != 2)
            { }//no hit
            if (Bounds.Item == null)
            { }//no hit
            if (IncludeFlags != 0xffffffffffffffff)
            { }//no hit
            if (PropertyFlags != 0)
            { }//no hit
            if (NumRefs != 1)
            { }//no hit
            if (Unknown_3Ch != 0)
            { }//no hit
            //if ((MassInv - (Vector4.One / Mass)).LengthSquared() > 1e-5f)
            //{ }//no hit
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_08h);
            writer.WriteUInt64(ArchetypeType);
            writer.WriteStr(Name);
            writer.WritePtr(Bounds);
            writer.WriteUInt64((ulong)TypeFlags);
            writer.WriteUInt64(IncludeFlags);
            writer.WriteUInt16(PropertyFlags);
            writer.WriteUInt16(NumRefs);
            writer.WriteUInt32(Unknown_3Ch);
            writer.WriteVector4(Mass);
            writer.WriteVector4(MassInv);
            writer.WriteSingle(GravityFactor);
            writer.WriteSingle(MaxSpeed);
            writer.WriteSingle(MaxAngSpeed);
            writer.WriteSingle(BuoyancyFactor);
            writer.WriteVector4(LinearC);
            writer.WriteVector4(LinearV);
            writer.WriteVector4(LinearV2);
            writer.WriteVector4(AngularC);
            writer.WriteVector4(AngularV);
            writer.WriteVector4(AngularV2);
        }
        public void Read(MetaNodeReader reader)
        {
            Name = new(reader.ReadString("Name"));
            TypeFlags = reader.ReadEnum("TypeFlags", Rsc8BoundFlags.NONE);
            Mass = reader.ReadVector4("Mass");                    // rage__phArchetypePhys
            MassInv = reader.ReadVector4("MassInv");
            GravityFactor = reader.ReadSingle("GravityFactor");
            MaxSpeed = reader.ReadSingle("MaxSpeed");
            MaxAngSpeed = reader.ReadSingle("MaxAngSpeed");
            BuoyancyFactor = reader.ReadSingle("BuoyancyFactor");
            LinearC = reader.ReadVector4("LinearC");                 // rage__phArchetypeDamp
            LinearV = reader.ReadVector4("LinearV");
            LinearV2 = reader.ReadVector4("LinearV2");
            AngularC = reader.ReadVector4("AngularC");
            AngularV = reader.ReadVector4("AngularV");
            AngularV2 = reader.ReadVector4("AngularV2");
            //Bounds = new(reader.ReadNode("Bounds", Rsc8Bounds.Create));//this will get updated by the parent
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteString("Name", Name.Value);
            writer.WriteEnum("TypeFlags", TypeFlags);
            writer.WriteVector4("Mass", Mass);
            writer.WriteVector4("MassInv", MassInv);
            writer.WriteSingle("GravityFactor", GravityFactor);
            writer.WriteSingle("MaxSpeed", MaxSpeed);
            writer.WriteSingle("MaxAngSpeed", MaxAngSpeed);
            writer.WriteSingle("BuoyancyFactor", BuoyancyFactor);
            writer.WriteVector4("LinearC", LinearC);
            writer.WriteVector4("LinearV", LinearV);
            writer.WriteVector4("LinearV2", LinearV2);
            writer.WriteVector4("AngularC", AngularC);
            writer.WriteVector4("AngularV", AngularV);
            writer.WriteVector4("AngularV2", AngularV2);
            //writer.WriteNode("Bounds", Bounds.Item);
        }

        public override string ToString()
        {
            return $"PhysArchetype: {Name.Value}";
        }
    }

    [TC(typeof(EXP))] public class Rsc8FragPhysGroup : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x90;
        public byte Unknown_00h { get; set; }//0-8, 0x10,0x14,0x18,0x20,0x40,0x80,0x81,0x84 
        public byte Unknown_01h { get; set; }//0,1,2,3
        public ushort Unknown_02h { get; set; }//0
        public ushort ChildGroupIndex { get; set; }//auto-assigned in xml - index of first group with this parent
        public ushort ParentIndex { get; set; }
        public ushort ChildIndex { get; set; }
        public ushort ChildCount { get; set; }
        public ushort ChildGroupCount { get; set; }//auto-assigned in xml - count of groups with this parent
        public ushort BoneId { get; set; }//aka BoneTag
        public Half Unknown_10h { get; set; } //eg 0
        public Half Unknown_12h { get; set; } //eg -1;
        public Half Unknown_14h { get; set; } //eg 0.25;
        public Half Unknown_16h { get; set; } //eg 0.25;
        public Half Unknown_18h { get; set; } //eg 0
        public Half Unknown_1Ah { get; set; } //eg -1;
        public Half Unknown_1Ch { get; set; } //eg 1;
        public Half Unknown_1Eh { get; set; } //eg 1;
        public Half Unknown_20h { get; set; } //eg 1;
        public Half Unknown_22h { get; set; } //eg 0
        public Half Unknown_24h { get; set; } //eg 0
        public Half Unknown_26h { get; set; } //eg 0
        public Half Unknown_28h { get; set; } //eg 0
        public Half Unknown_2Ah { get; set; } //eg -1;
        public Half Unknown_2Ch { get; set; } //eg 0
        public Half Unknown_2Eh { get; set; } //eg -1;
        public Half Unknown_30h { get; set; } //eg 0
        public Half Unknown_32h { get; set; } //eg 100;
        public Half Unknown_34h { get; set; } //eg 1000;
        public Half Unknown_36h { get; set; } //eg 0
        public Half Unknown_38h { get; set; } //eg 1;
        public Half Unknown_3Ah { get; set; } //eg 1;
        public Half Unknown_3Ch { get; set; } //eg 1;
        public Half Unknown_3Eh { get; set; } //eg 1;
        public Half Unknown_40h { get; set; } //eg 1;
        public Half Unknown_42h { get; set; } //eg 1;
        public Half Unknown_44h { get; set; } //eg 1;
        public Half Unknown_46h { get; set; } //eg 1;
        public Half Unknown_48h { get; set; } //eg 1;
        public Half Unknown_4Ah { get; set; } //eg 1;
        public ushort Unknown_4Ch { get; set; }//0,3,7,8
        public byte Unknown_4Eh { get; set; }//maybe an index? increments with each item
        public string Name { get; set; }//56 chars embedded here
        public byte Unknown_87h { get; set; }//0
        public ulong Unknown_88h { get; set; }//0

        public override void Read(Rsc8DataReader reader)
        {
            Unknown_00h = reader.ReadByte();
            Unknown_01h = reader.ReadByte();
            Unknown_02h = reader.ReadUInt16();
            ChildGroupIndex = reader.ReadUInt16();
            ParentIndex = reader.ReadUInt16();
            ChildIndex = reader.ReadUInt16();
            ChildCount = reader.ReadUInt16();
            ChildGroupCount = reader.ReadUInt16();
            BoneId = reader.ReadUInt16();
            Unknown_10h = reader.ReadHalf();
            Unknown_12h = reader.ReadHalf();
            Unknown_14h = reader.ReadHalf();
            Unknown_16h = reader.ReadHalf();
            Unknown_18h = reader.ReadHalf();
            Unknown_1Ah = reader.ReadHalf();
            Unknown_1Ch = reader.ReadHalf();
            Unknown_1Eh = reader.ReadHalf();
            Unknown_20h = reader.ReadHalf();
            Unknown_22h = reader.ReadHalf();
            Unknown_24h = reader.ReadHalf();
            Unknown_26h = reader.ReadHalf();
            Unknown_28h = reader.ReadHalf();
            Unknown_2Ah = reader.ReadHalf();
            Unknown_2Ch = reader.ReadHalf();
            Unknown_2Eh = reader.ReadHalf();
            Unknown_30h = reader.ReadHalf();
            Unknown_32h = reader.ReadHalf();
            Unknown_34h = reader.ReadHalf();
            Unknown_36h = reader.ReadHalf();
            Unknown_38h = reader.ReadHalf();
            Unknown_3Ah = reader.ReadHalf();
            Unknown_3Ch = reader.ReadHalf();
            Unknown_3Eh = reader.ReadHalf();
            Unknown_40h = reader.ReadHalf();
            Unknown_42h = reader.ReadHalf();
            Unknown_44h = reader.ReadHalf();
            Unknown_46h = reader.ReadHalf();
            Unknown_48h = reader.ReadHalf();
            Unknown_4Ah = reader.ReadHalf();
            Unknown_4Ch = reader.ReadUInt16();
            Unknown_4Eh = reader.ReadByte();
            Name = Encoding.ASCII.GetString(reader.ReadBytes(56)).Trim('\0');
            Unknown_87h = reader.ReadByte();
            Unknown_88h = reader.ReadUInt64();


            switch (Unknown_00h)
            {
                case 0:
                case 1:
                case 2:
                case 3:
                case 4:
                case 5:
                case 6:
                case 8:
                case 0x10:
                case 0x14:
                case 0x18:
                case 0x20:
                case 0x40:
                case 0x80:
                case 0x81:
                case 0x84:
                    break;
                default:
                    break;//no hit
            }
            switch (Unknown_01h)
            {
                case 0:
                case 1:
                case 2:
                case 3:
                    break;
                default:
                    break;//no hit
            }
            if (Unknown_02h != 0)
            { }//no hit
            if ((ChildCount == 0) && (ChildIndex != 0xFFFF))
            { }//no hit
            if ((ChildCount != 0) && (ChildIndex == 0xFFFF))
            { }//no hit
            if ((ChildGroupCount == 0) && (ChildGroupIndex != 0xFFFF))
            { }//no hit
            if ((ChildGroupCount != 0) && (ChildGroupIndex == 0xFFFF))
            { }//no hit
            switch (Unknown_4Ch)
            {
                case 0:
                case 3:
                case 7:
                case 8:
                    break;
                default:
                    break;//no hit
            }
            if (Unknown_87h != 0)
            { }//no hit
            if (Unknown_88h != 0)
            { }//no hit

        }
        public override void Write(Rsc8DataWriter writer)
        {
            var nameBuffer = new byte[56];
            var nameBytes = Encoding.ASCII.GetBytes(Name);
            Array.Copy(nameBytes, nameBuffer, Math.Min(nameBytes.Length, 56));

            writer.WriteByte(Unknown_00h);
            writer.WriteByte(Unknown_01h);
            writer.WriteUInt16(Unknown_02h);
            writer.WriteUInt16(ChildGroupIndex);
            writer.WriteUInt16(ParentIndex);
            writer.WriteUInt16(ChildIndex);
            writer.WriteUInt16(ChildCount);
            writer.WriteUInt16(ChildGroupCount);
            writer.WriteUInt16(BoneId);
            writer.WriteHalf(Unknown_10h);
            writer.WriteHalf(Unknown_12h);
            writer.WriteHalf(Unknown_14h);
            writer.WriteHalf(Unknown_16h);
            writer.WriteHalf(Unknown_18h);
            writer.WriteHalf(Unknown_1Ah);
            writer.WriteHalf(Unknown_1Ch);
            writer.WriteHalf(Unknown_1Eh);
            writer.WriteHalf(Unknown_20h);
            writer.WriteHalf(Unknown_22h);
            writer.WriteHalf(Unknown_24h);
            writer.WriteHalf(Unknown_26h);
            writer.WriteHalf(Unknown_28h);
            writer.WriteHalf(Unknown_2Ah);
            writer.WriteHalf(Unknown_2Ch);
            writer.WriteHalf(Unknown_2Eh);
            writer.WriteHalf(Unknown_30h);
            writer.WriteHalf(Unknown_32h);
            writer.WriteHalf(Unknown_34h);
            writer.WriteHalf(Unknown_36h);
            writer.WriteHalf(Unknown_38h);
            writer.WriteHalf(Unknown_3Ah);
            writer.WriteHalf(Unknown_3Ch);
            writer.WriteHalf(Unknown_3Eh);
            writer.WriteHalf(Unknown_40h);
            writer.WriteHalf(Unknown_42h);
            writer.WriteHalf(Unknown_44h);
            writer.WriteHalf(Unknown_46h);
            writer.WriteHalf(Unknown_48h);
            writer.WriteHalf(Unknown_4Ah);
            writer.WriteUInt16(Unknown_4Ch);
            writer.WriteByte(Unknown_4Eh);
            writer.WriteBytes(nameBuffer);
            writer.WriteByte(Unknown_87h);
            writer.WriteUInt64(Unknown_88h);
        }
        public void Read(MetaNodeReader reader)
        {
            Name = reader.ReadString("Name");
            Unknown_00h = reader.ReadByte("Unknown00");
            Unknown_01h = reader.ReadByte("Unknown01");
            ParentIndex = reader.ReadUInt16("ParentIndex");
            ChildIndex = reader.ReadUInt16("ChildIndex");
            ChildCount = reader.ReadUInt16("ChildCount");
            BoneId = reader.ReadUInt16("BoneId");
            Unknown_10h = (Half)reader.ReadSingle("Unknown10");
            Unknown_12h = (Half)reader.ReadSingle("Unknown12");
            Unknown_14h = (Half)reader.ReadSingle("Unknown14");
            Unknown_16h = (Half)reader.ReadSingle("Unknown16");
            Unknown_18h = (Half)reader.ReadSingle("Unknown18");
            Unknown_1Ah = (Half)reader.ReadSingle("Unknown1A");
            Unknown_1Ch = (Half)reader.ReadSingle("Unknown1C");
            Unknown_1Eh = (Half)reader.ReadSingle("Unknown1E");
            Unknown_20h = (Half)reader.ReadSingle("Unknown20");
            Unknown_22h = (Half)reader.ReadSingle("Unknown22");
            Unknown_24h = (Half)reader.ReadSingle("Unknown24");
            Unknown_26h = (Half)reader.ReadSingle("Unknown26");
            Unknown_28h = (Half)reader.ReadSingle("Unknown28");
            Unknown_2Ah = (Half)reader.ReadSingle("Unknown2A");
            Unknown_2Ch = (Half)reader.ReadSingle("Unknown2C");
            Unknown_2Eh = (Half)reader.ReadSingle("Unknown2E");
            Unknown_30h = (Half)reader.ReadSingle("Unknown30");
            Unknown_32h = (Half)reader.ReadSingle("Unknown32");
            Unknown_34h = (Half)reader.ReadSingle("Unknown34");
            Unknown_36h = (Half)reader.ReadSingle("Unknown36");
            Unknown_38h = (Half)reader.ReadSingle("Unknown38");
            Unknown_3Ah = (Half)reader.ReadSingle("Unknown3A");
            Unknown_3Ch = (Half)reader.ReadSingle("Unknown3C");
            Unknown_3Eh = (Half)reader.ReadSingle("Unknown3E");
            Unknown_40h = (Half)reader.ReadSingle("Unknown40");
            Unknown_42h = (Half)reader.ReadSingle("Unknown42");
            Unknown_44h = (Half)reader.ReadSingle("Unknown44");
            Unknown_46h = (Half)reader.ReadSingle("Unknown46");
            Unknown_48h = (Half)reader.ReadSingle("Unknown48");
            Unknown_4Ah = (Half)reader.ReadSingle("Unknown4A");
            Unknown_4Ch = reader.ReadUInt16("Unknown4C");
            Unknown_4Eh = reader.ReadByte("Unknown4E");
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteString("Name", Name);
            writer.WriteByte("Unknown00", Unknown_00h);
            writer.WriteByte("Unknown01", Unknown_01h);
            writer.WriteUInt16("ParentIndex", ParentIndex);
            writer.WriteUInt16("ChildIndex", ChildIndex);
            writer.WriteUInt16("ChildCount", ChildCount);
            writer.WriteUInt16("BoneId", BoneId);
            writer.WriteSingle("Unknown10", (float)Unknown_10h);
            writer.WriteSingle("Unknown12", (float)Unknown_12h);
            writer.WriteSingle("Unknown14", (float)Unknown_14h);
            writer.WriteSingle("Unknown16", (float)Unknown_16h);
            writer.WriteSingle("Unknown18", (float)Unknown_18h);
            writer.WriteSingle("Unknown1A", (float)Unknown_1Ah);
            writer.WriteSingle("Unknown1C", (float)Unknown_1Ch);
            writer.WriteSingle("Unknown1E", (float)Unknown_1Eh);
            writer.WriteSingle("Unknown20", (float)Unknown_20h);
            writer.WriteSingle("Unknown22", (float)Unknown_22h);
            writer.WriteSingle("Unknown24", (float)Unknown_24h);
            writer.WriteSingle("Unknown26", (float)Unknown_26h);
            writer.WriteSingle("Unknown28", (float)Unknown_28h);
            writer.WriteSingle("Unknown2A", (float)Unknown_2Ah);
            writer.WriteSingle("Unknown2C", (float)Unknown_2Ch);
            writer.WriteSingle("Unknown2E", (float)Unknown_2Eh);
            writer.WriteSingle("Unknown30", (float)Unknown_30h);
            writer.WriteSingle("Unknown32", (float)Unknown_32h);
            writer.WriteSingle("Unknown34", (float)Unknown_34h);
            writer.WriteSingle("Unknown36", (float)Unknown_36h);
            writer.WriteSingle("Unknown38", (float)Unknown_38h);
            writer.WriteSingle("Unknown3A", (float)Unknown_3Ah);
            writer.WriteSingle("Unknown3C", (float)Unknown_3Ch);
            writer.WriteSingle("Unknown3E", (float)Unknown_3Eh);
            writer.WriteSingle("Unknown40", (float)Unknown_40h);
            writer.WriteSingle("Unknown42", (float)Unknown_42h);
            writer.WriteSingle("Unknown44", (float)Unknown_44h);
            writer.WriteSingle("Unknown46", (float)Unknown_46h);
            writer.WriteSingle("Unknown48", (float)Unknown_48h);
            writer.WriteSingle("Unknown4A", (float)Unknown_4Ah);
            writer.WriteUInt16("Unknown4C", Unknown_4Ch);
            writer.WriteByte("Unknown4E", Unknown_4Eh);
        }

        public override string ToString()
        {
            return $"Group: {Name}";
        }
    }

    [TC(typeof(EXP))] public class Rsc8FragPhysArticulatedBodyType : Rsc8BlockBase, MetaNode // rage__phArticulatedBodyType
    {
        public override ulong BlockLength => 0xB0;
        public ulong VFT;//0
        public ulong Unknown_08h; // 0x0000000000000000
        public uint[] ItemIndices { get; set; } // array of 22 uints
        public uint Unknown_68h; // 0x00000000
        public float Unknown_6Ch = 1.0f; // 1.0f
        public ulong Unknown_70h; // 0x0000000000000000
        public Rsc8RawPtrArr<Rsc8FragPhysJoint> Joints { get; set; }
        public Rsc8RawArr<Vector4> UnknownVectors { get; set; }//0?
        public byte UnknownCount { get; set; }//JointsCount+1
        public byte JointsCount { get; set; }
        public byte[] ItemFlags { get; set; } //array of 22 bytes, could be joint types?
        public ulong Unknown_A0h; // 0x0000000000000000
        public ulong Unknown_A8h; // 0x0000000000000000

        public override void Read(Rsc8DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            ItemIndices = reader.ReadStructArray<uint>(22);
            Unknown_68h = reader.ReadUInt32();
            Unknown_6Ch = reader.ReadSingle();
            Unknown_70h = reader.ReadUInt64();
            Joints = reader.ReadRawPtrArrPtr<Rsc8FragPhysJoint>();
            UnknownVectors = reader.ReadRawArrPtr<Vector4>();
            UnknownCount = reader.ReadByte();
            JointsCount = reader.ReadByte();
            ItemFlags = reader.ReadBytes(22);
            Unknown_A0h = reader.ReadUInt64();
            Unknown_A8h = reader.ReadUInt64();

            Joints = reader.ReadRawPtrArrItems(Joints, JointsCount, Rsc8FragPhysJoint.Create);
            UnknownVectors = reader.ReadRawArrItems(UnknownVectors, UnknownCount);

            if (VFT != 0)
            { }//no hit
            if (Unknown_08h != 0)
            { }//no hit
            if (Unknown_68h != 0)
            { }//no hit
            if (Unknown_6Ch != 1.0f)
            { }//no hit
            if (Unknown_70h != 0)
            { }//no hit
            if (Unknown_A0h != 0)
            { }//no hit
            if (Unknown_A8h != 0)
            { }//no hit
            if (UnknownVectors.Items != null)
            { }//no hit
            if (UnknownCount != JointsCount+1)
            { }//no hit
        }
        public override void Write(Rsc8DataWriter writer)
        {
            JointsCount = (byte)(Joints.Items?.Length ?? 0);
            UnknownCount = (byte)(JointsCount + 1);
            if (ItemIndices == null) ItemIndices = new uint[22];
            else if (ItemIndices.Length != 22) 
            {
                var arr = ItemIndices;
                Array.Resize(ref arr, 22);
                ItemIndices = arr;
            }
            if (ItemFlags == null) ItemFlags = new byte[22];
            else if (ItemFlags.Length != 22) 
            {
                var arr = ItemFlags;
                Array.Resize(ref arr, 22);
                ItemFlags = arr;
            }

            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_08h);
            writer.WriteStructArray(ItemIndices);
            writer.WriteUInt32(Unknown_68h);
            writer.WriteSingle(Unknown_6Ch);
            writer.WriteUInt64(Unknown_70h);
            writer.WriteRawPtrArr(Joints);
            writer.WriteRawArrPtr(UnknownVectors);
            writer.WriteByte(UnknownCount);
            writer.WriteByte(JointsCount);
            writer.WriteBytes(ItemFlags);
            writer.WriteUInt64(Unknown_A0h);
            writer.WriteUInt64(Unknown_A8h);
        }
        public void Read(MetaNodeReader reader)
        {
            ItemIndices = reader.ReadUInt32Array("ItemIndices");
            ItemFlags = reader.ReadByteArray("ItemFlags");
            Joints = new(reader.ReadNodeArray("Joints", Rsc8FragPhysJoint.Create));
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteUInt32Array("ItemIndices", ItemIndices);
            writer.WriteByteArray("ItemFlags", ItemFlags);
            writer.WriteNodeArray("Joints", Joints.Items);
        }
    }

    [TC(typeof(EXP))] public class Rsc8FragPhysJoint : Rsc8BlockBase, MetaNode // rage__phJointType
    {
        public override ulong BlockLength => 0x20;
        public ulong VFT;//0
        public ulong Unknown_08h;//0
        public float Unknown_10h = 0.825f; // 0x3F533333 (0.825f)
        public byte Unknown_14h;//0
        public JointType Type { get; set; }
        public ushort Unknown_16h;//0
        public uint FragIndex1 { get; set; }
        public uint FragIndex2 { get; set; }

        public enum JointType : byte
        {
            DOF1 = 0,
            DOF3 = 1,
        }

        public override void Read(Rsc8DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            Unknown_10h = reader.ReadSingle();
            Unknown_14h = reader.ReadByte();
            Type = (JointType)reader.ReadByte();
            Unknown_16h = reader.ReadUInt16();
            FragIndex1 = reader.ReadUInt32();
            FragIndex2 = reader.ReadUInt32();

            if (VFT != 0)
            { }//no hit
            if (Unknown_08h != 0)
            { }//no hit
            if (Unknown_10h != 0.825f)
            { }//no hit
            if (Unknown_14h != 0)
            { }//no hit
            if (Unknown_16h != 0)
            { }//no hit
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_08h);
            writer.WriteSingle(Unknown_10h);
            writer.WriteByte(Unknown_14h);
            writer.WriteByte((byte)Type);
            writer.WriteUInt16(Unknown_16h);
            writer.WriteUInt32(FragIndex1);
            writer.WriteUInt32(FragIndex2);
        }
        public virtual void Read(MetaNodeReader reader)
        {
            FragIndex1 = reader.ReadUInt32("FragIndex1");
            FragIndex2 = reader.ReadUInt32("FragIndex2");
        }
        public virtual void Write(MetaNodeWriter writer)
        {
            writer.WriteString("@type", Type.ToString());
            writer.WriteUInt32("FragIndex1", FragIndex1);
            writer.WriteUInt32("FragIndex2", FragIndex2);
        }

        public static Rsc8FragPhysJoint Create(string typeName)
        {
            if (Enum.TryParse(typeName, out JointType type))
            {
                return Create(type);
            }
            return null;
        }
        public static Rsc8FragPhysJoint Create(JointType type)
        {
            switch (type)
            {
                case JointType.DOF1: return new Rsc8FragPhysJoint1Dof() { Type = type };
                case JointType.DOF3: return new Rsc8FragPhysJoint3Dof() { Type = type };
                default: return null;// throw new Exception("Unknown type");
            }
        }
        public static Rsc8FragPhysJoint Create(Rsc8DataReader reader)
        {
            reader.Position += 21;
            var type = (JointType)reader.ReadByte();
            reader.Position -= 22;
            return Create(type);
        }

    }

    [TC(typeof(EXP))] public class Rsc8FragPhysJoint1Dof : Rsc8FragPhysJoint
    {
        public override ulong BlockLength => 0xB0;
        public Vector4 Unknown_20h { get; set; }
        public Vector4 Unknown_30h { get; set; }
        public Vector4 Unknown_40h { get; set; }
        public Vector4 Unknown_50h { get; set; }
        public Vector4 Unknown_60h { get; set; }
        public Vector4 Unknown_70h { get; set; }
        public Vector4 Unknown_80h { get; set; }
        public Vector4 Unknown_90h { get; set; }
        public Vector4 Unknown_A0h { get; set; }

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            Unknown_20h = reader.ReadVector4();
            Unknown_30h = reader.ReadVector4();
            Unknown_40h = reader.ReadVector4();
            Unknown_50h = reader.ReadVector4();
            Unknown_60h = reader.ReadVector4();
            Unknown_70h = reader.ReadVector4();
            Unknown_80h = reader.ReadVector4();
            Unknown_90h = reader.ReadVector4();
            Unknown_A0h = reader.ReadVector4();
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteVector4(Unknown_20h);
            writer.WriteVector4(Unknown_30h);
            writer.WriteVector4(Unknown_40h);
            writer.WriteVector4(Unknown_50h);
            writer.WriteVector4(Unknown_60h);
            writer.WriteVector4(Unknown_70h);
            writer.WriteVector4(Unknown_80h);
            writer.WriteVector4(Unknown_90h);
            writer.WriteVector4(Unknown_A0h);
        }
        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Unknown_20h = reader.ReadVector4("Unknown20");
            Unknown_30h = reader.ReadVector4("Unknown30");
            Unknown_40h = reader.ReadVector4("Unknown40");
            Unknown_50h = reader.ReadVector4("Unknown50");
            Unknown_60h = reader.ReadVector4("Unknown60");
            Unknown_70h = reader.ReadVector4("Unknown70");
            Unknown_80h = reader.ReadVector4("Unknown80");
            Unknown_90h = reader.ReadVector4("Unknown90");
            Unknown_A0h = reader.ReadVector4("UnknownA0");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteVector4("Unknown20", Unknown_20h);
            writer.WriteVector4("Unknown30", Unknown_30h);
            writer.WriteVector4("Unknown40", Unknown_40h);
            writer.WriteVector4("Unknown50", Unknown_50h);
            writer.WriteVector4("Unknown60", Unknown_60h);
            writer.WriteVector4("Unknown70", Unknown_70h);
            writer.WriteVector4("Unknown80", Unknown_80h);
            writer.WriteVector4("Unknown90", Unknown_90h);
            writer.WriteVector4("UnknownA0", Unknown_A0h);
        }
    }

    [TC(typeof(EXP))] public class Rsc8FragPhysJoint3Dof : Rsc8FragPhysJoint
    {
        public override ulong BlockLength => 0xF0;
        public Vector4 Unknown_20h { get; set; }
        public Vector4 Unknown_30h { get; set; }
        public Vector4 Unknown_40h { get; set; }
        public Vector4 Unknown_50h { get; set; }
        public Vector4 Unknown_60h { get; set; }
        public Vector4 Unknown_70h { get; set; }
        public Vector4 Unknown_80h { get; set; }
        public Vector4 Unknown_90h { get; set; }
        public Vector4 Unknown_A0h { get; set; }
        public Vector4 Unknown_B0h { get; set; } // 0x00000000
        public Vector4 Unknown_C0h { get; set; } = new Vector4(1e8f); // 0x4CBEBC20  1e8f
        public Vector4 Unknown_D0h { get; set; } = new Vector4(-1e8f); // 0xCCBEBC20 -1e8f
        public Vector4 Unknown_E0h { get; set; } // 0x00000000

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            Unknown_20h = reader.ReadVector4();
            Unknown_30h = reader.ReadVector4();
            Unknown_40h = reader.ReadVector4();
            Unknown_50h = reader.ReadVector4();
            Unknown_60h = reader.ReadVector4();
            Unknown_70h = reader.ReadVector4();
            Unknown_80h = reader.ReadVector4();
            Unknown_90h = reader.ReadVector4();
            Unknown_A0h = reader.ReadVector4();
            Unknown_B0h = reader.ReadVector4();
            Unknown_C0h = reader.ReadVector4();
            Unknown_D0h = reader.ReadVector4();
            Unknown_E0h = reader.ReadVector4();

            if (Unknown_B0h != Vector4.Zero)
            { }//no hit
            if (Unknown_C0h != new Vector4(1e8f))
            { }//no hit
            if (Unknown_D0h != new Vector4(-1e8f))
            { }//no hit
            if (Unknown_E0h != Vector4.Zero)
            { }//no hit

        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteVector4(Unknown_20h);
            writer.WriteVector4(Unknown_30h);
            writer.WriteVector4(Unknown_40h);
            writer.WriteVector4(Unknown_50h);
            writer.WriteVector4(Unknown_60h);
            writer.WriteVector4(Unknown_70h);
            writer.WriteVector4(Unknown_80h);
            writer.WriteVector4(Unknown_90h);
            writer.WriteVector4(Unknown_A0h);
            writer.WriteVector4(Unknown_B0h);
            writer.WriteVector4(Unknown_C0h);
            writer.WriteVector4(Unknown_D0h);
            writer.WriteVector4(Unknown_E0h);
        }
        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Unknown_20h = reader.ReadVector4("Unknown20");
            Unknown_30h = reader.ReadVector4("Unknown30");
            Unknown_40h = reader.ReadVector4("Unknown40");
            Unknown_50h = reader.ReadVector4("Unknown50");
            Unknown_60h = reader.ReadVector4("Unknown60");
            Unknown_70h = reader.ReadVector4("Unknown70");
            Unknown_80h = reader.ReadVector4("Unknown80");
            Unknown_90h = reader.ReadVector4("Unknown90");
            Unknown_A0h = reader.ReadVector4("UnknownA0");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteVector4("Unknown20", Unknown_20h);
            writer.WriteVector4("Unknown30", Unknown_30h);
            writer.WriteVector4("Unknown40", Unknown_40h);
            writer.WriteVector4("Unknown50", Unknown_50h);
            writer.WriteVector4("Unknown60", Unknown_60h);
            writer.WriteVector4("Unknown70", Unknown_70h);
            writer.WriteVector4("Unknown80", Unknown_80h);
            writer.WriteVector4("Unknown90", Unknown_90h);
            writer.WriteVector4("UnknownA0", Unknown_A0h);
        }
    }

    [TC(typeof(EXP))] public class Rsc8FragPaneModelInfo: Rsc8BlockBase, MetaNode // rage__bgPaneModelInfoBase
    {
        public override ulong BlockLength => 0x1A0;
        public Matrix4x4 Projection { get; set; }
        public Rsc8DrawableVertexFormat VertexFormat { get; set; }
        public uint Unknown_17Ch { get; set; }//0
        public float Unknown_180h { get; set; }
        public ushort Unknown_184h { get; set; }
        public byte Unknown_186h { get; set; }
        public byte FragIndex { get; set; }//maybe
        public float Thickness { get; set; }
        public Vector3 Tangent { get; set; }
        public float Unknown_198h { get; set; }
        public uint Unknown_19Ch { get; set; }

        //public Rsc8FragPhysGroup Group { get; set; }
        //public Rsc8FragPhysLOD GroupLOD { get; set; }

        public override void Read(Rsc8DataReader reader)
        {
            Projection = reader.ReadStruct<Matrix4x4>();
            VertexFormat = reader.ReadBlock<Rsc8DrawableVertexFormat>();
            Unknown_17Ch = reader.ReadUInt32();
            Unknown_180h = reader.ReadSingle();
            Unknown_184h = reader.ReadUInt16();
            Unknown_186h = reader.ReadByte();
            FragIndex = reader.ReadByte();
            Thickness = reader.ReadSingle();
            Tangent = reader.ReadVector3();
            Unknown_198h = reader.ReadSingle();
            Unknown_19Ch = reader.ReadUInt32();

            if (Unknown_17Ch != 0)
            { }//no hit
            switch (Unknown_180h)
            {
                case 0:
                case 3.7252903E-09f:
                case 0.01171875f:
                case 0.0200195313f:
                case 0.373535156f:
                case 9.313226E-10f:
                case 1.86264515E-09f:
                case 0.0122051f:
                case 0.0107414946f:
                case 0.0009765597f:
                case 0.0009765625f:
                case 0.01073947f:
                    break;//etc.
                default:
                    break;
            }
            if (Unknown_184h != 2)
            { }//no hit
            if (Unknown_186h != 0)
            { }//no hit
            switch (Unknown_198h)
            {
                case 0:
                case -0.999999464f:
                case 0.999983251f:
                case -0.9993822f:
                case 0.9999999f:
                case 0.70988667f:
                case 0.347967654f:
                case -0.7250622f:
                case -0.999381959f:
                case 9.429326E-07f:
                case -0.9999999f:
                case -0.000179225884f:
                case -9.429326E-07f:
                    break;//etc.
                default:
                    break;
            }
            if (Unknown_19Ch != 0)
            { }//no hit

        }
        public override void Write(Rsc8DataWriter writer)
        {
            if (VertexFormat == null) VertexFormat = new();//don't go here!
            writer.WriteStruct(Projection);
            VertexFormat.Write(writer);
            writer.WriteUInt32(Unknown_17Ch);
            writer.WriteSingle(Unknown_180h);
            writer.WriteUInt16(Unknown_184h);
            writer.WriteByte(Unknown_186h);
            writer.WriteByte(FragIndex);
            writer.WriteSingle(Thickness);
            writer.WriteVector3(Tangent);
            writer.WriteSingle(Unknown_198h);
            writer.WriteUInt32(Unknown_19Ch);
        }
        public void Read(MetaNodeReader reader)
        {
            Projection = reader.ReadMatrix4x4("Projection");
            var vertexLayout = reader.ReadNode<VertexLayout>("VertexLayout");
            var vertexCount = reader.ReadInt32("VertexCount");
            var csemantic = reader.ReadUInt32("ColourSemantic");
            VertexFormat = new(vertexLayout, vertexCount, csemantic);
            Unknown_180h = reader.ReadSingle("Unknown180");
            Unknown_184h = reader.ReadUInt16("Unknown184");
            FragIndex = reader.ReadByte("FragIndex");
            Thickness = reader.ReadSingle("Thickness");
            Tangent = reader.ReadVector3("Tangent");
            Unknown_198h = reader.ReadSingle("Unknown198");
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteMatrix4x4("Projection", Projection);
            var vfmt = VertexFormat;
            if (vfmt != null)
            {
                writer.WriteNode("VertexLayout", vfmt.GetEngineLayout());
                writer.WriteInt32("VertexCount", (int)vfmt.VertexCount);
                if (vfmt.ColourSemanticIndex != 0) writer.WriteUInt32("ColourSemantic", vfmt.ColourSemanticIndex);
            }
            writer.WriteSingle("Unknown180", Unknown_180h);
            writer.WriteUInt16("Unknown184", Unknown_184h);
            writer.WriteByte("FragIndex", FragIndex);
            writer.WriteSingle("Thickness", Thickness);
            writer.WriteVector3("Tangent", Tangent);
            writer.WriteSingle("Unknown198", Unknown_198h);
        }
    }
}
