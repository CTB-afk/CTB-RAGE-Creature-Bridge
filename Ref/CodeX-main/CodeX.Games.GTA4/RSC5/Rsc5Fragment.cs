using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace CodeX.Games.GTA4.RSC5
{
    public class Rsc5Fragment : Piece, Rsc5Block
    {
        public ulong BlockLength => 0x204;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        public uint VFT { get; set; }
        public Rsc5Ptr<Rsc5BlockMap> BlockMap { get; set; }
        public float maxInertiaNormalized { get; set; }
        public float maxInertia { get; set; }
        public Vector4 centerRadius { get; set; }
        public Vector4 centerOfMass { get; set; }
        public Vector4 centerOfMass2 { get; set; }
        public Vector4 unbrokenCGOffset { get; set; }
        public Vector4 dampingLinearC { get; set; }
        public Vector4 dampingLinearV { get; set; }
        public Vector4 dampingLinearV2 { get; set; }
        public Vector4 dampingAngularC { get; set; }
        public Vector4 dampingAngularV { get; set; }
        public Vector4 dampingAngularV2 { get; set; }
        public Rsc5Str name { get; set; }
        public Rsc5Ptr<Rsc5FragDrawable> drawable { get; set; }
        public uint unk0 { get; set; }
        public uint unk1 { get; set; }
        public int unkInt { get; set; }
        public int unkInt2 { get; set; }
        public uint childPtr { get; set; } //pointer to a child?
        public uint groupNamesPtr { get; set; } //string array
        public uint groupsPtr { get; set; } //fragTypeGroup array
        public uint childrenPtr { get; set; } //fragTypeChild array
        public uint unkArray { get; set; }
        public ushort unkArrayCount { get; set; }
        public ushort unkArraySize { get; set; }
        public uint unkPtr { get; set; }
        public Rsc5Ptr<Rsc5FragPhysArchetype> archetype { get; set; }
        public Rsc5Ptr<Rsc5FragPhysArchetype> archetype2 { get; set; }
        public Rsc5Ptr<Rsc5Bounds> bound { get; set; }
        public uint childInertiaPtr { get; set; } //vector3 array
        public uint childInertiaDamagedPtr { get; set; } //vector3 array
        public uint matricesPtr { get; set; } //matrix3x4 array
        public uint selfCollisionIndices1Ptr { get; set; } //byte array
        public uint selfCollisionIndices2Ptr { get; set; } //byte array
        public uint modelIndex { get; set; } //?
        public uint collisionEventsPtr { get; set; } //evtSet array
        public Rsc5Arr<uint> _f0 { get; set; }
        public uint _f8 { get; set; }
        public uint _fC { get; set; }//ptr
        public uint _EventSet { get; set; } //same as collisionEventsPtr
        public ulong[] _f14 { get; set; }//[20]x(uint a, uint b)
        public uint _fB4 { get; set; }
        public float _fB8 { get; set; }
        public uint _fBC { get; set; }
        public uint _fC0 { get; set; }
        public uint _fC4 { get; set; }
        public uint _fC8 { get; set; } //4 separate bytes
        public uint frame { get; set; } //crFrame ptr
        public uint f1DC { get; set; } //obj2 ptr
        public uint f1E0 { get; set; } //obj2 ptr
        public uint f1E4 { get; set; } //unk ptr
        public uint estimatedCacheSize { get; set; }
        public uint estimatedArticulatedCacheSize { get; set; }
        public byte selfCollisionCount { get; set; }
        public byte selfCollisionCountAllocated { get; set; }
        public byte groupCount { get; set; }
        public byte childCount { get; set; }
        public byte fragTypeGroupCount { get; set; }
        public byte damageRegions { get; set; }
        public byte childCount2 { get; set; }
        public byte flags { get; set; }
        public byte entityClass { get; set; }
        public byte becomeRope { get; set; }
        public byte artAssetId { get; set; }
        public byte attachBottomEnd { get; set; }
        public int unkInt3 { get; set; }
        public float minMoveForce { get; set; }

        public string[] groupNames { get; set; }
        public Rsc5FragTypeGroup[] groups { get; set; }
        public Rsc5FragTypeChild[] children { get; set; }
        public Vector4[] childInertia { get; set; }
        public Vector4[] childInertiaDamaged { get; set; }
        public Matrix3x4[] matrices { get; set; }
        public byte[] selfCollisionIndices1 { get; set; }
        public byte[] selfCollisionIndices2 { get; set; }


        public void Read(Rsc5DataReader reader)
        {
            {
                VFT = reader.ReadUInt32();
                BlockMap = reader.ReadPtr<Rsc5BlockMap>();
                maxInertiaNormalized = reader.ReadSingle();
                maxInertia = reader.ReadSingle();
                centerRadius = reader.ReadVector4();
                centerOfMass = reader.ReadVector4();
                centerOfMass2 = reader.ReadVector4();
                unbrokenCGOffset = reader.ReadVector4();
                dampingLinearC = reader.ReadVector4();
                dampingLinearV = reader.ReadVector4();
                dampingLinearV2 = reader.ReadVector4();
                dampingAngularC = reader.ReadVector4();
                dampingAngularV = reader.ReadVector4();
                dampingAngularV2 = reader.ReadVector4();
                name = reader.ReadStr();
                drawable = reader.ReadPtr<Rsc5FragDrawable>();
                unk0 = reader.ReadUInt32();
                unk1 = reader.ReadUInt32();
                unkInt = reader.ReadInt32();
                unkInt2 = reader.ReadInt32();
                childPtr = reader.ReadUInt32();//pointer to a child?
                groupNamesPtr = reader.ReadUInt32();//string array
                groupsPtr = reader.ReadUInt32();//fragTypeGroup array
                childrenPtr = reader.ReadUInt32();//fragTypeChild array
                unkArray = reader.ReadUInt32();
                unkArrayCount = reader.ReadUInt16();
                unkArraySize = reader.ReadUInt16();
                unkPtr = reader.ReadUInt32();
                archetype = reader.ReadPtr<Rsc5FragPhysArchetype>();
                archetype2 = reader.ReadPtr<Rsc5FragPhysArchetype>();
                bound = reader.ReadPtr(Rsc5Bounds.Create);
                childInertiaPtr = reader.ReadUInt32();//vector3 array
                childInertiaDamagedPtr = reader.ReadUInt32();//vector3 array
                matricesPtr = reader.ReadUInt32();//matrix3x4 array
                selfCollisionIndices1Ptr = reader.ReadUInt32();//byte array
                selfCollisionIndices2Ptr = reader.ReadUInt32();//byte array
                modelIndex = reader.ReadUInt32();//?
                collisionEventsPtr = reader.ReadUInt32();//evtSet array
                {
                    _f0 = reader.ReadArr<uint>();
                    _f8 = reader.ReadUInt32();
                    _fC = reader.ReadUInt32();//ptr
                    _EventSet = reader.ReadUInt32();//same as collisionEvents
                    _f14 = reader.ReadArray<ulong>(20);
                    _fB4 = reader.ReadUInt32();
                    _fB8 = reader.ReadSingle();
                    _fBC = reader.ReadUInt32();
                    _fC0 = reader.ReadUInt32();
                    _fC4 = reader.ReadUInt32();
                    _fC8 = reader.ReadUInt32();//4 separate bytes?
                }
                frame = reader.ReadUInt32();//crFrame ptr
                f1DC = reader.ReadUInt32();//obj2 ptr
                f1E0 = reader.ReadUInt32();//obj2 ptr
                f1E4 = reader.ReadUInt32();//unk ptr
                estimatedCacheSize = reader.ReadUInt32();
                estimatedArticulatedCacheSize = reader.ReadUInt32();
                selfCollisionCount = reader.ReadByte();
                selfCollisionCountAllocated = reader.ReadByte();
                groupCount = reader.ReadByte();
                childCount = reader.ReadByte();
                fragTypeGroupCount = reader.ReadByte();
                damageRegions = reader.ReadByte();
                childCount2 = reader.ReadByte();
                flags = reader.ReadByte();
                entityClass = reader.ReadByte();
                becomeRope = reader.ReadByte();
                artAssetId = reader.ReadByte();
                attachBottomEnd = reader.ReadByte();
                unkInt3 = reader.ReadInt32();
                minMoveForce = reader.ReadSingle();
            }


            if (groupNamesPtr != 0)
            {
                var groupNamesPtrs = reader.ReadArray<uint>(groupCount, groupNamesPtr);
                groupNames = new string[groupCount];
                for (int i = 0; i < groupCount; i++)
                {
                    if (groupNamesPtrs[i] != 0)
                    {
                        reader.Position = groupNamesPtrs[i];
                        groupNames[i] = reader.ReadStringNullTerminated();
                    }
                }
            }
            if (groupsPtr != 0)
            {
                var groupsPtrs = reader.ReadArray<uint>(groupCount, groupsPtr);
                groups = new Rsc5FragTypeGroup[groupCount];
                for (int i = 0; i < groupCount; i++)
                {
                    if (groupsPtrs[i] != 0)
                    {
                        reader.Position = groupsPtrs[i];
                        groups[i] = reader.ReadBlock<Rsc5FragTypeGroup>();
                    }
                }
            }
            if (childrenPtr != 0)
            {
                var childrenPtrs = reader.ReadArray<uint>(childCount, childrenPtr);
                children = new Rsc5FragTypeChild[childCount];
                for (int i = 0; i < childCount; i++)
                {
                    if (childrenPtrs[i] != 0)
                    {
                        reader.Position = childrenPtrs[i];
                        children[i] = reader.ReadBlock<Rsc5FragTypeChild>();
                    }
                }
            }
            if (childInertiaPtr != 0)
            {
                childInertia = reader.ReadArray<Vector4>(childCount, childInertiaPtr);
            }
            if (childInertiaDamagedPtr != 0)
            {
                childInertiaDamaged = reader.ReadArray<Vector4>(childCount, childInertiaDamagedPtr);
            }
            if (matricesPtr != 0)
            {
                matrices = reader.ReadArray<Matrix3x4>(childCount, matricesPtr);
            }
            if (selfCollisionIndices1Ptr != 0)
            {
                selfCollisionIndices1 = reader.ReadArray<byte>(selfCollisionCount, selfCollisionIndices1Ptr);
            }
            if (selfCollisionIndices2Ptr != 0)
            {
                selfCollisionIndices2 = reader.ReadArray<byte>(selfCollisionCount, selfCollisionIndices2Ptr);
            }


            BuildPiece();
        }

        public void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
        }



        public void BuildPiece()
        {
            var d = drawable.Item;
            var b = bound.Item;
            var bbmin = Vector3.Zero;
            var bbmax = Vector3.Zero;
            var loddist0 = 250.0f;
            var loddist1 = 500.0f;
            var loddist2 = 1000.0f;
            var loddist3 = 9999.0f;
            var lodlists = new List<Model>[4];
            for (int l = 0; l < 4; l++)
            {
                lodlists[l] = new List<Model>();
            }
            if (d != null)
            {
                if (d.Lods != null)
                {
                    for (int l = 0; l < 4; l++)
                    {
                        var lodlist = lodlists[l];
                        var dlod = d.Lods[l];
                        if (dlod == null) continue;
                        lodlist.AddRange(dlod.Models);
                    }
                }
                bbmin = d.BoundingBoxMin.XYZ();
                bbmax = d.BoundingBoxMax.XYZ();
                loddist0 = Math.Max(d.LodDistHigh, 250.0f);//TODO: maybe fix this
                loddist1 = Math.Max(d.LodDistMed, 500.0f);
                loddist2 = Math.Max(d.LodDistLow, 1000.0f);
                loddist3 = Math.Max(d.LodDistVlow, 9999.0f);
            }
            if (b != null)
            {
                bbmin = b.BoxMin.XYZ();
                bbmax = b.BoxMax.XYZ();
            }


            if (children != null)
            {
                var sg = d?.ShaderGroup ?? new Rsc5Ptr<Rsc5ShaderGroup>();
                for (int i = 0; i < children.Length; i++)
                {
                    //var cmat = (Fragment.matrices != null) ? Fragment.matrices[i] : Matrix3x4.Identity;
                    //var cmat4 = new Matrix() { Row1 = cmat.Row1, Row2 = cmat.Row2, Row3 = cmat.Row3, Row4 = Vector4.UnitW };
                    var child = children[i];
                    if (child == null) continue;
                    for (int l = 0; l < 4; l++)
                    {
                        var lodlist = lodlists[l];
                        var d1 = child.drawable.Item;
                        if (d1?.Lods != null)
                        {
                            //var dbb = new BoundingBox(d1.BoundingBoxMin.XYZ(), d1.BoundingBoxMax.XYZ());
                            //var dbbt = dbb.Transform(cmat4);
                            //bbmin = Vector3.Min(bbmin, dbb.Minimum);
                            //bbmax = Vector3.Max(bbmax, dbb.Maximum);
                            d1.ShaderGroup = sg;
                            d1.AssignShaders();
                            var dlod = d1.Lods[l];
                            if (dlod == null) continue;
                            lodlist.AddRange(dlod.Models);
                        }
                        //todo: show d2?
                    }
                }
            }

            Lods = new PieceLod[4];
            Lods[0] = new PieceLod() { LodDist = loddist0, Models = lodlists[0].ToArray() };
            Lods[1] = new PieceLod() { LodDist = loddist1, Models = lodlists[1].ToArray() };
            Lods[2] = new PieceLod() { LodDist = loddist2, Models = lodlists[2].ToArray() };
            Lods[3] = new PieceLod() { LodDist = loddist3, Models = lodlists[3].ToArray() };
            Skeleton = d.Skeleton;
            BoundingSphere = new BoundingSphere((bbmin + bbmax) * 0.5f, (bbmax - bbmin).Length() * 0.5f);
            BoundingBox = new BoundingBox(bbmin, bbmax);
            Collider = b;
            UpdateAllModels();

        }


    }

    public class Rsc5FragDrawable : Rsc5DrawableBase
    {
        //TODO: determine what's different here
        

    }

    public class Rsc5FragPhysArchetype : Rsc5BlockBase
    {
        public override ulong BlockLength => throw new NotImplementedException();

        public override void Read(Rsc5DataReader reader)
        {
        }

        public override void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
        }
    }

    public class Rsc5FragTypeGroup : Rsc5BlockBase
    {
        public override ulong BlockLength => throw new NotImplementedException();

        public override void Read(Rsc5DataReader reader)
        {
        }

        public override void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
        }
    }

    public class Rsc5FragTypeChild : Rsc5BlockBase
    {
        public override ulong BlockLength => 156;//is this right?
        public uint VFT { get; set; }
        public byte[] pad { get; set; }//[140] (juicy stuff)
        public Rsc5Ptr<Rsc5FragDrawable> drawable { get; set; }
        public Rsc5Ptr<Rsc5FragDrawable> drawable2 { get; set; }


        public override void Read(Rsc5DataReader reader)
        {
            VFT = reader.ReadUInt32();
            pad = reader.ReadArray<byte>(140);
            drawable = reader.ReadPtr<Rsc5FragDrawable>();
            drawable2 = reader.ReadPtr<Rsc5FragDrawable>();

            if (drawable.Item != null)
            {
                if (drawable.Item.AllModels != null)
                { }
            }
        }

        public override void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
        }
    }


}
