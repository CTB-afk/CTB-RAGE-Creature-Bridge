using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace CodeX.Core.Formats.Nif
{



    public abstract class NiObject
    {
        public NiFile File;
        public uint BlockSize;
        public uint BlockID;

        public virtual void Read(NifReader r)
        { }

        public static NiObject Create(string type, uint size)
        {
            switch (type)
            {
                #region Ni
                case "NiNode": return new NiNode();
                case "NiFloatExtraData": return new NiFloatExtraData();
                case "NiBinaryExtraData": return new NiBinaryExtraData();
                case "NiStringExtraData": return new NiStringExtraData();
                case "NiStringsExtraData": return new NiStringsExtraData();
                case "NiIntegerExtraData": return new NiIntegerExtraData();
                case "NiBooleanExtraData": return new NiBooleanExtraData();
                case "NiTextKeyExtraData": return new NiTextKeyExtraData();
                case "NiIntegersExtraData": return new NiIntegersExtraData();
                case "NiTransformData": return new NiTransformData();
                case "NiPosData": return new NiPosData();
                case "NiBoolData": return new NiBoolData();
                case "NiFloatData": return new NiFloatData();
                case "NiColorData": return new NiColorData();
                case "NiMorphData": return new NiMorphData();
                case "NiKeyframeData": return new NiKeyframeData();
                case "NiTriShape": return new NiTriShape();
                case "NiTriShapeData": return new NiTriShapeData();
                case "NiTriStrips": return new NiTriStrips();
                case "NiTriStripsData": return new NiTriStripsData();
                case "NiSourceTexture": return new NiSourceTexture();
                case "NiTexturingProperty": return new NiTexturingProperty();
                case "NiMaterialProperty": return new NiMaterialProperty();
                case "NiVertexColorProperty": return new NiVertexColorProperty();
                case "NiAlphaProperty": return new NiAlphaProperty();
                case "NiStencilProperty": return new NiStencilProperty();
                case "NiSpecularProperty": return new NiSpecularProperty();
                case "NiZBufferProperty": return new NiZBufferProperty();
                case "NiDitherProperty": return new NiDitherProperty();
                case "NiFogProperty": return new NiFogProperty();
                case "NiWireframeProperty": return new NiWireframeProperty();
                case "NiControllerManager": return new NiControllerManager();
                case "NiControllerSequence": return new NiControllerSequence();
                case "NiKeyframeController": return new NiKeyframeController();
                case "NiAlphaController": return new NiAlphaController();
                case "NiFlipController": return new NiFlipController();
                case "NiVisController": return new NiVisController();
                case "NiMaterialColorController": return new NiMaterialColorController();
                case "NiGeomMorpherController": return new NiGeomMorpherController();
                case "NiTextureTransformController": return new NiTextureTransformController();
                case "NiMultiTargetTransformController": return new NiMultiTargetTransformController();
                case "NiBSBoneLODController": return new NiBSBoneLODController();
                case "NiTransformController": return new NiTransformController();
                case "NiFloatExtraDataController": return new NiFloatExtraDataController();
                case "NiBoolInterpolator": return new NiBoolInterpolator();
                case "NiBoolTimelineInterpolator": return new NiBoolTimelineInterpolator();
                case "NiFloatInterpolator": return new NiFloatInterpolator();
                case "NiPoint3Interpolator": return new NiPoint3Interpolator();
                case "NiTransformInterpolator": return new NiTransformInterpolator();
                case "NiBlendBoolInterpolator": return new NiBlendBoolInterpolator();
                case "NiBlendFloatInterpolator": return new NiBlendFloatInterpolator();
                case "NiBlendPoint3Interpolator": return new NiBlendPoint3Interpolator();
                case "NiBlendTransformInterpolator": return new NiBlendTransformInterpolator();
                case "NiLookAtInterpolator": return new NiLookAtInterpolator();
                case "NiPathInterpolator": return new NiPathInterpolator();
                case "NiBSplineCompFloatInterpolator": return new NiBSplineCompFloatInterpolator();
                case "NiBSplineCompPoint3Interpolator": return new NiBSplineCompPoint3Interpolator();
                case "NiBSplineTransformInterpolator": return new NiBSplineTransformInterpolator();
                case "NiBSplineCompTransformInterpolator": return new NiBSplineCompTransformInterpolator();
                case "NiBSplineData": return new NiBSplineData();
                case "NiBSplineBasisData": return new NiBSplineBasisData();
                case "NiStringPalette": return new NiStringPalette();
                case "NiDefaultAVObjectPalette": return new NiDefaultAVObjectPalette();
                case "NiSkinInstance": return new NiSkinInstance();
                case "NiSkinData": return new NiSkinData();
                case "NiSkinPartition": return new NiSkinPartition();
                case "NiBillboardNode": return new NiBillboardNode();
                case "NiAmbientLight": return new NiAmbientLight();
                case "NiDirectionalLight": return new NiDirectionalLight();
                case "NiCamera": return new NiCamera();
                case "NiSwitchNode": return new NiSwitchNode();
                case "NiExtraData": return new NiExtraData();
                case "NiLightDimmerController": return new NiLightDimmerController();
                case "NiLightRadiusController": return new NiLightRadiusController();
                case "NiLightColorController": return new NiLightColorController();
                case "NiPointLight": return new NiPointLight();
                case "NiTextureEffect": return new NiTextureEffect();
                case "NiSourceCubeMap": return new NiSourceCubeMap();
                case "NiPixelData": return new NiPixelData();
                case "NiPalette": return new NiPalette();
                #endregion
                #region NiParticleSystem
                case "NiParticleSystem": return new NiParticleSystem();
                case "NiMeshParticleSystem": return new NiMeshParticleSystem();
                case "NiMeshPSysData": return new NiMeshPSysData();
                case "NiPSysData": return new NiPSysData();
                case "NiPSysBoxEmitter": return new NiPSysBoxEmitter();
                case "NiPSysMeshEmitter": return new NiPSysMeshEmitter();
                case "NiPSysSphereEmitter": return new NiPSysSphereEmitter();
                case "NiPSysCylinderEmitter": return new NiPSysCylinderEmitter();
                case "NiPSysEmitterCtlr": return new NiPSysEmitterCtlr();
                case "NiPSysUpdateCtlr": return new NiPSysUpdateCtlr();
                case "NiPSysModifierActiveCtlr": return new NiPSysModifierActiveCtlr();
                case "NiPSysInitialRotSpeedVarCtlr": return new NiPSysInitialRotSpeedVarCtlr();
                case "NiPSysEmitterLifeSpanCtlr": return new NiPSysEmitterLifeSpanCtlr();
                case "NiPSysEmitterInitialRadiusCtlr": return new NiPSysEmitterInitialRadiusCtlr();
                case "NiPSysEmitterSpeedCtlr": return new NiPSysEmitterSpeedCtlr();
                case "NiPSysEmitterDeclinationVarCtlr": return new NiPSysEmitterDeclinationVarCtlr();
                case "NiPSysEmitterDeclinationCtlr": return new NiPSysEmitterDeclinationCtlr();
                case "NiPSysEmitterPlanarAngleCtlr": return new NiPSysEmitterPlanarAngleCtlr();
                case "NiPSysGravityStrengthCtlr": return new NiPSysGravityStrengthCtlr();
                case "NiPSysInitialRotSpeedCtlr": return new NiPSysInitialRotSpeedCtlr();
                case "NiPSysResetOnLoopCtlr": return new NiPSysResetOnLoopCtlr();
                case "NiPSysSpawnModifier": return new NiPSysSpawnModifier();
                case "NiPSysAgeDeathModifier": return new NiPSysAgeDeathModifier();
                case "NiPSysGrowFadeModifier": return new NiPSysGrowFadeModifier();
                case "NiPSysRotationModifier": return new NiPSysRotationModifier();
                case "NiPSysPositionModifier": return new NiPSysPositionModifier();
                case "NiPSysBoundUpdateModifier": return new NiPSysBoundUpdateModifier();
                case "NiPSysDragModifier": return new NiPSysDragModifier();
                case "NiPSysBombModifier": return new NiPSysBombModifier();
                case "NiPSysColorModifier": return new NiPSysColorModifier();
                case "NiPSysGravityModifier": return new NiPSysGravityModifier();
                case "NiPSysMeshUpdateModifier": return new NiPSysMeshUpdateModifier();
                case "NiPSysColliderManager": return new NiPSysColliderManager();
                case "NiPSysPlanarCollider": return new NiPSysPlanarCollider();
                case "NiPSysSphericalCollider": return new NiPSysSphericalCollider();
                #endregion
                #region bhk (havok)
                case "bhkBoxShape": return new bhkBoxShape();
                case "bhkListShape": return new bhkListShape();
                case "bhkMeshShape": return new bhkMeshShape();
                case "bhkPlaneShape": return new bhkPlaneShape();
                case "bhkSphereShape": return new bhkSphereShape();
                case "bhkCapsuleShape": return new bhkCapsuleShape();
                case "bhkCylinderShape": return new bhkCylinderShape();
                case "bhkTransformShape": return new bhkTransformShape();
                case "bhkConvexListShape": return new bhkConvexListShape();
                case "bhkMoppBvTreeShape": return new bhkMoppBvTreeShape();
                case "bhkConvexSweepShape": return new bhkConvexSweepShape();
                case "bhkMultiSphereShape": return new bhkMultiSphereShape();
                case "bhkNiTriStripsShape": return new bhkNiTriStripsShape();
                case "bhkConvexVerticesShape": return new bhkConvexVerticesShape();
                case "bhkConvexTransformShape": return new bhkConvexTransformShape();
                case "bhkPackedNiTriStripsShape": return new bhkPackedNiTriStripsShape();
                case "hkPackedNiTriStripsData": return new hkPackedNiTriStripsData();
                case "bhkCompressedMeshShape": return new bhkCompressedMeshShape();
                case "bhkCompressedMeshShapeData": return new bhkCompressedMeshShapeData();
                case "bhkSimpleShapePhantom": return new bhkSimpleShapePhantom();
                case "bhkRigidBody": return new bhkRigidBody();
                case "bhkRigidBodyT": return new bhkRigidBodyT();
                case "bhkHingeConstraint": return new bhkHingeConstraint();
                case "bhkLimitedHingeConstraint": return new bhkLimitedHingeConstraint();
                case "bhkMalleableConstraint": return new bhkMalleableConstraint();
                case "bhkRagdollConstraint": return new bhkRagdollConstraint();
                case "bhkPrismaticConstraint": return new bhkPrismaticConstraint();
                case "bhkStiffSpringConstraint": return new bhkStiffSpringConstraint();
                case "bhkBreakableConstraint": return new bhkBreakableConstraint();
                case "bhkBallAndSocketConstraint": return new bhkBallAndSocketConstraint();
                case "bhkBallSocketConstraintChain": return new bhkBallSocketConstraintChain();
                case "bhkBlendController": return new bhkBlendController();
                case "bhkBlendCollisionObject": return new bhkBlendCollisionObject();
                case "bhkCollisionObject": return new bhkCollisionObject();
                case "bhkSPCollisionObject": return new bhkSPCollisionObject();
                case "bhkNPCollisionObject": return new bhkNPCollisionObject();
                case "bhkPhysicsSystem": return new bhkPhysicsSystem();
                case "bhkRagdollSystem": return new bhkRagdollSystem();
                #endregion
                #region BS (bethesda)
                case "BSXFlags": return new BSXFlags();
                case "BSBound": return new BSBound();
                case "BSFurnitureMarker": return new BSFurnitureMarker();
                case "BSFurnitureMarkerNode": return new BSFurnitureMarkerNode();
                case "BSWindModifier": return new BSWindModifier();
                case "BSPSysArrayEmitter": return new BSPSysArrayEmitter();
                case "BSParentVelocityModifier": return new BSParentVelocityModifier();
                case "BSKeyframeController": return new BSKeyframeController();
                case "BSFadeNode": return new BSFadeNode();
                case "BSTreeNode": return new BSTreeNode();
                case "BSBlastNode": return new BSBlastNode();
                case "BSDamageStage": return new BSDamageStage();
                case "BSInvMarker": return new BSInvMarker();
                case "BSTriShape": return new BSTriShape();
                case "BSLODTriShape": return new BSLODTriShape();
                case "BSMeshLODTriShape": return new BSMeshLODTriShape();
                case "BSDynamicTriShape": return new BSDynamicTriShape();
                case "BSSubIndexTriShape": return new BSSubIndexTriShape();
                case "BSShaderProperty": return new BSShaderProperty();
                case "BSShaderTextureSet": return new BSShaderTextureSet();
                case "BSSkyShaderProperty": return new BSSkyShaderProperty();
                case "BSWaterShaderProperty": return new BSWaterShaderProperty();
                case "BSEffectShaderProperty": return new BSEffectShaderProperty();
                case "BSLightingShaderProperty": return new BSLightingShaderProperty();
                case "BSLightingShaderPropertyFloatController": return new BSLightingShaderPropertyFloatController();
                case "BSLightingShaderPropertyColorController": return new BSLightingShaderPropertyColorController();
                case "BSLightingShaderPropertyUShortController": return new BSLightingShaderPropertyUShortController();
                case "BSEffectShaderPropertyFloatController": return new BSEffectShaderPropertyFloatController();
                case "BSEffectShaderPropertyColorController": return new BSEffectShaderPropertyColorController();
                case "BSShaderPPLightingProperty": return new BSShaderPPLightingProperty();
                case "BSShaderNoLightingProperty": return new BSShaderNoLightingProperty();
                case "BSBehaviorGraphExtraData": return new BSBehaviorGraphExtraData();
                case "BSValueNode": return new BSValueNode();
                case "BSOrderedNode": return new BSOrderedNode();
                case "BSDismemberSkinInstance": return new BSDismemberSkinInstance();
                case "BSPSysLODModifier": return new BSPSysLODModifier();
                case "BSPSysScaleModifier": return new BSPSysScaleModifier();
                case "BSPSysSubTexModifier": return new BSPSysSubTexModifier();
                case "BSPSysSimpleColorModifier": return new BSPSysSimpleColorModifier();
                case "BSPSysInheritVelocityModifier": return new BSPSysInheritVelocityModifier();
                case "BSPSysStripUpdateModifier": return new BSPSysStripUpdateModifier();
                case "BSPSysRecycleBoundModifier": return new BSPSysRecycleBoundModifier();
                case "BSPSysHavokUpdateModifier": return new BSPSysHavokUpdateModifier();
                case "BSPSysMultiTargetEmitterCtlr": return new BSPSysMultiTargetEmitterCtlr();
                case "BSStripPSysData": return new BSStripPSysData();
                case "BSStripParticleSystem": return new BSStripParticleSystem();
                case "BSMasterParticleSystem": return new BSMasterParticleSystem();
                case "BSLeafAnimNode": return new BSLeafAnimNode();
                case "BSMultiBoundNode": return new BSMultiBoundNode();
                case "BSMultiBound": return new BSMultiBound();
                case "BSMultiBoundOBB": return new BSMultiBoundOBB();
                case "BSMultiBoundAABB": return new BSMultiBoundAABB();
                case "BSMultiBoundData": return new BSMultiBoundData();
                case "BSBoneLODExtraData": return new BSBoneLODExtraData();
                case "BSLagBoneController": return new BSLagBoneController();
                case "BSDecalPlacementVectorExtraData": return new BSDecalPlacementVectorExtraData();
                case "BSNiAlphaPropertyTestRefController": return new BSNiAlphaPropertyTestRefController();
                case "BSProceduralLightningController": return new BSProceduralLightningController();
                case "BSFrustumFOVController": return new BSFrustumFOVController();
                case "BSDistantObjectLargeRefExtraData": return new BSDistantObjectLargeRefExtraData();
                case "BSConnectPoint::Parents": return new BSConnectPointParents();
                case "BSConnectPoint::Children": return new BSConnectPointChildren();
                case "BSSkin::Instance": return new BSSkinInstance();
                case "BSSkin::BoneData": return new BSSkinBoneData();
                case "BSPositionData": return new BSPositionData();
                case "BSPackedCombinedSharedGeomDataExtra": return new BSPackedCombinedSharedGeomDataExtra();
                case "BSEyeCenterExtraData": return new BSEyeCenterExtraData();
                case "BSClothExtraData": return new BSClothExtraData();
                //case "BSDistantObjectExtraData": return new BSDistantObjectExtraData();
                case "BSDistantObjectInstancedNode": return new BSDistantObjectInstancedNode();
                case "TallGrassShaderProperty": return new TallGrassShaderProperty();
                #endregion

                default: return new NiUnknown(size);
            }
        }

        public override string ToString()
        {
            return GetType().Name;
        }
    }


    #region generic/shared/misc classes

    public class NiUnknown : NiObject
    {
        public byte[] Data;

        public NiUnknown(uint size)
        {
            BlockSize = size;
        }
        public override void Read(NifReader r)
        {
            base.Read(r);
            Data = r.ReadBytes((int)BlockSize);
        }
    }
    public class NiObjectNET : NiObject //An object that can be controlled by a controller.
    {
        public string name; //Name of this controllable object, used to refer to the object in .kf files.
        public bool hasOldExtraData; //Extra data for pre-3.0 versions.
        public string oldExtraPropName; //(=NiStringExtraData)
        public uint oldExtraInternalId; //ref
        public string oldExtraString; //Extra string data.
        public byte unknownByte; //Always 0.
        public NiPtr<NiExtraData> extraData; //Extra data object index. (The first in a chain)
        public uint numExtraDataList; //The number of Extra Data objects referenced through the list.
        public NiPtr<NiExtraData>[] extraDataList; //List of extra data indices.
        public NiPtr<NiTimeController> controller; //Controller object index. (The first in a chain)

        public override void Read(NifReader r)
        {
            base.Read(r);

            name = r.ReadIndexString();
            if (r.Version <= NiFileVersion.V2_3)
            {
                hasOldExtraData = r.ReadBoolNi();
                if (hasOldExtraData)
                {
                    oldExtraPropName = r.ReadIndexString();
                    oldExtraInternalId = r.ReadUInt32();
                    oldExtraString = r.ReadIndexString();
                }
                unknownByte = r.ReadByte();
            }
            if ((r.Version >= NiFileVersion.V3_0) && (r.Version <= NiFileVersion.V4_2_2_0))
            {
                extraData = r.ReadPtr<NiExtraData>();
            }
            if (r.Version >= NiFileVersion.V10_0_1_0)
            {
                numExtraDataList = r.ReadUInt32();
                extraDataList = r.ReadPtrArr<NiExtraData>(numExtraDataList);
            }
            if (r.Version >= NiFileVersion.V3_0)
            {
                controller = r.ReadPtr<NiTimeController>();
            }

        }

        public override string ToString()
        {
            return GetType().Name + " : " + (name ?? "(no name)");
        }
    }
    public class NiAVObject : NiObjectNET //Generic node object. 
    {
        public ushort flags; // Some flags; commonly 0x000C or 0x000A.
        public ushort unknownShort1; //Unknown Flag
        public Vector3 translation; //The translation vector
        public Matrix3x3 rotation; //The rotation part of the transformation matrix.
        public float scale; //Scaling part (only uniform scaling is supported).
        public Vector3 velocity; //Unknown function. Always seems to be (0, 0, 0)
        public uint numProperties; //The number of property objects referenced.
        public NiPtr<NiProperty>[] properties; //List of node properties.
        public uint[] unknown1; //Always 2,0,2,0.
        public byte unknown2; //0 or 1.
        public bool hasBoundingBox; //Do we have a bounding box?
        public NiBoundingBox boundingBox; //The bounding box.
        public NiPtr<NiCollisionObject> collisionObject; //Refers to NiCollisionObject, which is usually a bounding box or other simple collision shape.  In Oblivion this links the Havok objects.

        public Matrix4x4 LocalMatrix
        {
            get
            {
                var nrtmat = new Matrix4x4();
                nrtmat.Row1(new Vector4(rotation.Row1, 0));
                nrtmat.Row2(new Vector4(rotation.Row2, 0));
                nrtmat.Row3(new Vector4(rotation.Row3, 0));
                nrtmat.Row4(new Vector4(translation, 1));
                var nscmat = Matrix4x4.CreateScale(scale);
                var nxmat = nscmat * nrtmat;
                return nxmat;
            }
        }

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version >= NiFileVersion.V3_0)
            {
                flags = r.ReadUInt16();
            }
            if ((r.Version >= NiFileVersion.V20_2_0_7) && (r.UserVersion >= 11) && (r.UserVersion2 > 26))
            {
                unknownShort1 = r.ReadUInt16();
            }
            translation = r.ReadVector3();
            rotation = r.ReadMatrix3x3();
            scale = r.ReadSingle();
            if (r.Version <= NiFileVersion.V4_2_2_0)
            {
                velocity = r.ReadVector3();
            }
            if ((r.Version < NiFileVersion.V20_2_0_7) || (r.UserVersion <= 11))
            {
                numProperties = r.ReadUInt32();
                properties = r.ReadPtrArr<NiProperty>(numProperties);
            }
            if (r.Version <= NiFileVersion.V2_3)
            {
                unknown1 = r.ReadUints(4);
                unknown2 = r.ReadByte();
            }
            if ((r.Version >= NiFileVersion.V3_0) && (r.Version <= NiFileVersion.V4_2_2_0))
            {
                hasBoundingBox = r.ReadBoolNi();
                if (hasBoundingBox)
                {
                    boundingBox.Read(r);
                }
            }
            if (r.Version >= NiFileVersion.V10_0_1_0)
            {
                collisionObject = r.ReadPtr<NiCollisionObject>();
            }
        }
    }
    public class NiNode : NiAVObject //Generic node object for grouping.
    {
        public uint numChildren; //The number of child objects.
        public NiPtr<NiAVObject>[] children; //List of child node object indices.
        public uint numEffects; //The number of references to effect objects that follow.
        public NiPtr<NiDynamicEffect>[] effects; //List of node effects. ADynamicEffect?

        public override void Read(NifReader r)
        {
            base.Read(r);
            numChildren = r.ReadUInt32();
            children = r.ReadPtrArr<NiAVObject>(numChildren);

            if (r.UserVersion <= 12 && r.UserVersion2 < 130)
            {
                numEffects = r.ReadUInt32();
                effects = r.ReadPtrArr<NiDynamicEffect>(numEffects);
            }
        }
    }
    public class NiCollisionObject : NiObject
    {
        //This is the most common collision object found in NIF files. It acts as a real object that
        //is visible and possibly (if the body allows for it) interactive. The node itself
        //is simple, it only has three properties.
        //For this type of collision object, bhkRigidBody or bhkRigidBodyT is generally used.
        public NiPtr<NiAVObject> target;

        public override void Read(NifReader r)
        {
            base.Read(r);
            target = r.ReadPtr<NiAVObject>();
        }

    }

    public class NiExtraData : NiObject
    {
        public string name;
        public NiPtr<NiExtraData> nextExtraData;

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version >= NiFileVersion.V10_0_1_0)
            {
                name = r.ReadIndexString();
            }
            if (r.Version <= NiFileVersion.V4_2_2_0)
            {
                nextExtraData = r.ReadPtr<NiExtraData>();
            }
        }

        public override string ToString()
        {
            return name ?? base.ToString();
        }
    }
    public class NiFloatExtraData : NiExtraData
    {
        public float floatData;

        public override void Read(NifReader r)
        {
            base.Read(r);
            floatData = r.ReadSingle();
        }
    }
    public class NiBinaryExtraData : NiExtraData
    {
        public uint dataSize;
        public byte[] data;

        public override void Read(NifReader r)
        {
            base.Read(r);
            dataSize = r.ReadUInt32();
            data = r.ReadBytes((int)dataSize);
        }

        public override string ToString()
        {
            return base.ToString() + " : Size: " + dataSize.ToString();
        }
    }
    public class NiStringExtraData : NiExtraData
    {
        public uint bytesRemaining; //The number of bytes left in the record.  Equals the length of the following string + 4.
        public string stringData; //The string. 

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version <= NiFileVersion.V4_2_2_0)
            {
                bytesRemaining = r.ReadUInt32();
            }
            stringData = r.ReadIndexString();
        }

        public override string ToString()
        {
            return base.ToString() + " : " + stringData ?? "(null)";
        }
    }
    public class NiStringsExtraData : NiExtraData
    {
        uint numStrings; //Number of strings.
        string[] stringsData; //The strings.

        public override void Read(NifReader r)
        {
            base.Read(r);
            numStrings = r.ReadUInt32();
            stringsData = r.ReadString4bArr(numStrings);
        }
    }
    public class NiIntegerExtraData : NiExtraData
    {
        public uint integerData;

        public override void Read(NifReader r)
        {
            base.Read(r);
            integerData = r.ReadUInt32();
        }

        public override string ToString()
        {
            return base.ToString() + " : " + integerData.ToString();
        }
    }
    public class NiIntegersExtraData : NiExtraData
    {
        public uint numIntegers;
        public uint[] integersData;

        public override void Read(NifReader r)
        {
            base.Read(r);
            numIntegers = r.ReadUInt32();
            integersData = r.ReadUints(numIntegers);
        }
    }
    public class NiBooleanExtraData : NiExtraData
    {
        public byte booleanData;

        public override void Read(NifReader r)
        {
            base.Read(r);
            booleanData = r.ReadByte();
        }

        public override string ToString()
        {
            return base.ToString() + " : " + booleanData.ToString();
        }
    }
    public class NiTextKeyExtraData : NiExtraData
    {
        public uint unknownInt1; //Unknown.  Always equals zero in all official files.
        public uint numTextKeys; //The number of text keys that follow.
        public NiKeyIndexString[] textKeys; //List of textual notes and at which time they take effect. Used for designating the start and stop of animations and the triggering of sounds.

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version <= NiFileVersion.V4_2_2_0)
            {
                unknownInt1 = r.ReadUInt32();
            }
            numTextKeys = r.ReadUInt32();
            textKeys = r.ReadNifArray<NiKeyIndexString>(numTextKeys);
        }

        public override string ToString()
        {
            return base.ToString() + " : Count: " + numTextKeys.ToString();
        }
    }
    public abstract class NiKey<T>
    {
        public float time; /*!< The time on the animation timeline that this keyframe takes affect. */
        public T data; /*!< The data being keyed to the timeline. */
        public T forward_tangent; /*!< A piece of data of the same type as is being keyed to the time line used as the forward tangent in quadratic interpolation.  Ignored if key type is set as something else. */
        public T backward_tangent; /*!< A piece of data of the same type as is being keyed to the time line used as the backward tangent in quadratic interpolation.  Ignored if key type is set as something else. */
        public float tension; /*!< The amount of tension to use in tension, bias, continuity interpolation.  Ignored if key type is something else.*/
        public float bias; /*!< The amount of bias to use in tension, bias, continuity interpolation.  Ignored if key type is something else.*/
        public float continuity; /*!< The amount of continuity to use in tension, bias, continuity interpolation.  Ignored if key type is something else.*/

        protected void Read(NifReader r, Func<NifReader, T> readFunc, KeyType type)
        {
            time = r.ReadSingle();
            data = readFunc(r);

            //If key type is not 1, 2, or 3, throw an exception
            if (type < KeyType.LINEAR_KEY || type > KeyType.TBC_KEY)
            {
                type = KeyType.LINEAR_KEY;
                //throw new Exception("Invalid key type.");
            }

            if (type == KeyType.QUADRATIC_KEY)
            {
                forward_tangent = readFunc(r);
                backward_tangent = readFunc(r);
            }
            else if (type == KeyType.TBC_KEY)
            {
                tension = r.ReadSingle();
                bias = r.ReadSingle();
                continuity = r.ReadSingle();
            }
        }
    }
    public class NiKeyIndexString : NiKey<string>, INifReadable
    {
        public void Read(NifReader r)
        {
            Read(r, rdr => rdr.ReadIndexString(), KeyType.LINEAR_KEY);
        }
    }


    public class NiDynamicEffect : NiAVObject
    {
        public bool switchState; //Turns effect on and off?  Switches list to list of unaffected nodes?
        public uint numAffectedNodeListPointers; //The number of affected nodes referenced.
        public uint numAffectedNodes; //The number of affected nodes referenced.
        public uint[] affectedNodeListPointers; //This is probably the list of affected nodes. For some reason i do not know the max exporter seems to write pointers instead of links. But it doesn't matter because at least in version 4.0.0.2 the list is automagically updated by the engine during the load stage.This is probably the list of affected nodes. For some reason i do not know the
        public NiPtr<NiAVObject>[] affectedNodes; //The list of affected nodes?

        public override void Read(NifReader r)
        {
            base.Read(r);

            if (r.UserVersion2 < 130)
            {
                if (r.Version >= NiFileVersion.V10_1_0_106)
                {
                    switchState = r.ReadBoolNi();
                }
                if (r.Version <= NiFileVersion.V4_0_0_2)
                {
                    numAffectedNodeListPointers = r.ReadUInt32();
                }
                if (r.Version >= NiFileVersion.V10_1_0_0)
                {
                    numAffectedNodes = r.ReadUInt32();
                }
                if (r.Version <= NiFileVersion.V4_0_0_2)
                {
                    affectedNodeListPointers = r.ReadUints(numAffectedNodeListPointers);
                }
                if (r.Version >= NiFileVersion.V10_1_0_0)
                {
                    affectedNodes = r.ReadPtrArr<NiAVObject>(numAffectedNodes);
                }
            }
        }
    }
    public class NiLight : NiDynamicEffect
    {
        public float dimmer;
        public Vector3 ambientColor;
        public Vector3 diffuseColor;
        public Vector3 specularColor;

        public override void Read(NifReader r)
        {
            base.Read(r);
            dimmer = r.ReadSingle();
            ambientColor = r.ReadVector3();
            diffuseColor = r.ReadVector3();
            specularColor = r.ReadVector3();
        }
    }
    public class NiAmbientLight : NiLight
    { }
    public class NiDirectionalLight : NiLight
    { }

    public class NiBillboardNode : NiNode
    {
        public BillboardMode billboardMode; //The way the billboard will react to the camera.

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                billboardMode = (BillboardMode)r.ReadUInt16();
            }
        }
    }
    public enum BillboardMode : ushort /*! Determines the way the billboard will react to the camera. */
    {
        ALWAYS_FACE_CAMERA = 0, /*!< The billboard will always face the camera. */
        ROTATE_ABOUT_UP = 1, /*!< The billboard will only rotate around the up axis. */
        RIGID_FACE_CAMERA = 2, /*!< Rigid Face Camera. */
        ALWAYS_FACE_CENTER = 3, /*!< Always Face Center. */
        RIGID_FACE_CENTER = 4, /*!< Rigid Face Center. */
        ROTATE_ABOUT_UP2 = 9, /*!< The billboard will only rotate around the up axis (same as ROTATE_ABOUT_UP?). */
    }

    public class NiCamera : NiAVObject
    {
        public ushort unknownShort;
        public float frustumLeft;
        public float frustumRight;
        public float frustumTop;
        public float frustumBottom;
        public float frustumNear;
        public float frustumFar;
        public bool useOrthographicProjection; //Determines whether perspective is used.  Orthographic means no perspective.
        public float viewportLeft;
        public float viewportRight;
        public float viewportTop;
        public float viewportBottom;
        public float lodAdjust; //Level of detail adjust.
        public NiPtr<NiObject> unknownLink;
        public uint unknownInt; //Unknown.  Changing value crashes viewer.
        public uint unknownInt2; //Unknown.  Changing value crashes viewer.
        public uint unknownInt3; //Unknown.

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                unknownShort = r.ReadUInt16();
            }
            frustumLeft = r.ReadSingle();
            frustumRight = r.ReadSingle();
            frustumTop = r.ReadSingle();
            frustumBottom = r.ReadSingle();
            frustumNear = r.ReadSingle();
            frustumFar = r.ReadSingle();
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                useOrthographicProjection = r.ReadBoolNi();
            }
            viewportLeft = r.ReadSingle();
            viewportRight = r.ReadSingle();
            viewportTop = r.ReadSingle();
            viewportBottom = r.ReadSingle();
            lodAdjust = r.ReadSingle();
            unknownLink = r.ReadPtr<NiObject>();
            unknownInt = r.ReadUInt32();
            if (r.Version >= NiFileVersion.V4_2_1_0)
            {
                unknownInt2 = r.ReadUInt32();
            }
            if (r.Version <= NiFileVersion.V3_1)
            {
                unknownInt3 = r.ReadUInt32();
            }
        }
    }

    public struct NiBoundingBox
    {
        public uint unknownInt; //Usually 1.
        public Vector3 translation; //Translation vector.
        public Matrix3x3 rotation; //Rotation matrix.
        public Vector3 radius; //Radius, per direction.

        public void Read(NifReader r)
        {
            unknownInt = r.ReadUInt32();
            translation = r.ReadVector3();
            rotation = r.ReadMatrix3x3();
            radius = r.ReadVector3();
        }
    }

    public class NiSwitchNode : NiNode
    {
        public ushort unknownFlags1;
        public int unknownInt1; //Index?

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                unknownFlags1 = r.ReadUInt16();
            }
            unknownInt1 = r.ReadInt32();
        }
    }

    public struct NiQuatTransform : INifReadable
    {
        public Vector3 translation; //Translate.
        public Quaternion rotation; //Rotation.
        public float scale; //Scale.
        public byte trsValid0;
        public byte trsValid1;
        public byte trsValid2;

        public void Read(NifReader r)
        {
            translation = r.ReadVector3();
            rotation = r.ReadVector4().ToQuaternion();
            scale = r.ReadSingle();
            if (r.Version <= NiFileVersion.V10_1_0_109)
            {
                trsValid0 = r.ReadByte();
                trsValid1 = r.ReadByte();
                trsValid2 = r.ReadByte();
            }
        }
    }


    #endregion


    #region NiTimeController and animation related classes

    public class NiTimeController : NiObject
    {
        public NiPtr<NiTimeController> nextController;
        public ushort flags;
        public float frequency;
        public float phase;
        public float startTime;
        public float stopTime;
        public NiPtr<NiObjectNET> target;
        public uint unknownInteger;


        public override void Read(NifReader r)
        {
            base.Read(r);
            nextController = r.ReadPtr<NiTimeController>();
            flags = r.ReadUInt16();
            frequency = r.ReadSingle();
            phase = r.ReadSingle();
            startTime = r.ReadSingle();
            stopTime = r.ReadSingle();
            if (r.Version >= NiFileVersion.V3_3_0_13)
            {
                target = r.ReadPtr<NiObjectNET>();
            }
            if (r.Version <= NiFileVersion.V3_1)
            {
                unknownInteger = r.ReadUInt32();
            }
        }
    }
    public class NiInterpController : NiTimeController
    {
        public bool managerControlled;

        public override void Read(NifReader r)
        {
            base.Read(r);
            if ((r.Version >= NiFileVersion.V10_1_0_104) && (r.Version <= NiFileVersion.V10_1_0_108))
            {
                managerControlled = r.ReadBoolNi();
            }
        }
    }
    public class NiSingleInterpController : NiInterpController
    {
        public NiPtr<NiInterpolator> interpolator; //Link to interpolator.

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version >= NiFileVersion.V10_1_0_104) //  .V10_2_0_0)
            {
                interpolator = r.ReadPtr<NiInterpolator>();
            }
        }
    }
    public class NiFloatInterpController : NiSingleInterpController
    { }
    public class NiPoint3InterpController : NiSingleInterpController
    {
        public TargetColor targetColor; //Selects which color to control.
        public NiPtr<NiPosData> data; //Material color controller data object index. Points to NiPosData.

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                targetColor = (TargetColor)r.ReadUInt16();
            }
            if (r.Version <= NiFileVersion.V10_1_0_0)
            {
                data = r.ReadPtr<NiPosData>();
            }
        }
    }
    public class NiKeyframeController : NiSingleInterpController
    {
        public NiPtr<NiKeyframeData> data; //Keyframe controller data index.

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version <= NiFileVersion.V10_1_0_0)
            {
                data = r.ReadPtr<NiKeyframeData>();
            }
        }
    }
    public class NiAlphaController : NiFloatInterpController
    {
        public NiPtr<NiFloatData> data; //Alpha controller data index.

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version <= NiFileVersion.V10_1_0_0)
            {
                data = r.ReadPtr<NiFloatData>();
            }
        }
    }
    public class NiBoolInterpController : NiSingleInterpController
    { }
    public class NiVisController : NiBoolInterpController
    {
        public NiPtr<NiVisData> data; //Visibility controller data object index.

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version <= NiFileVersion.V10_1_0_0)
            {
                data = r.ReadPtr<NiVisData>();
            }
        }
    }
    public class NiFlipController : NiFloatInterpController //Texture flipping controller.
    {
        public TexType textureSlot; //Target texture slot (0=base, 4=glow).
        public uint unknownInt2; //0?
        public float delta; //Time between two flips. delta = (start_time - stop_time) / sources.num_indices
        public uint numSources; //The number of source objects.
        public NiPtr<NiSourceTexture>[] sources; //The texture sources.
        public NiPtr<NiImage>[] images; //The image sources

        public override void Read(NifReader r)
        {
            base.Read(r);
            textureSlot = (TexType)r.ReadInt32();
            if ((r.Version >= NiFileVersion.V4_0_0_0) && (r.Version <= NiFileVersion.V10_1_0_0))
            {
                unknownInt2 = r.ReadUInt32();
            }
            if (r.Version <= NiFileVersion.V10_1_0_0)
            {
                delta = r.ReadSingle();
            }
            numSources = r.ReadUInt32();
            if (r.Version >= NiFileVersion.V4_0_0_0)
            {
                sources = r.ReadPtrArr<NiSourceTexture>(numSources);
            }
            if (r.Version <= NiFileVersion.V3_1)
            {
                images = r.ReadPtrArr<NiImage>(numSources);
            }
        }
    }
    public class NiMaterialColorController : NiPoint3InterpController
    { }
    public class NiGeomMorpherController : NiInterpController
    {
        public ushort extraFlags; //Unknown.
        public byte unknown2; //Unknown.
        public NiPtr<NiMorphData> data; //Geometry morphing data index.
        public byte alwaysUpdate; //Always Update
        public uint numInterpolators; //The number of interpolator objects.
        public NiPtr<NiInterpolator>[] interpolators; //List of interpolators.
        public MorphWeight[] interpolatorWeights; //Weighted Interpolators?
        public uint numUnknownInts; //A count.
        public uint[] unknownInts; //Unknown.

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version >= NiFileVersion.V10_0_1_2)
            {
                extraFlags = r.ReadUInt16();
            }
            //if ((r.Version >= NiFileVersion.V10_1_0_106) && (r.Version <= NiFileVersion.V10_1_0_106))
            //{
            //    //unknown2 = r.ReadByte();
            //}
            data = r.ReadPtr<NiMorphData>();
            if (r.Version >= NiFileVersion.V4_0_0_2)
            {
                alwaysUpdate = r.ReadByte();
            }
            if (r.Version >= NiFileVersion.V10_1_0_106)
            {
                numInterpolators = r.ReadUInt32();
            }
            if ((r.Version >= NiFileVersion.V10_1_0_106) && (r.Version <= NiFileVersion.V20_0_0_5))
            {
                interpolators = r.ReadPtrArr<NiInterpolator>(numInterpolators);
            }
            if (r.Version >= NiFileVersion.V20_1_0_3)
            {
                interpolatorWeights = r.ReadNifArray<MorphWeight>(numInterpolators);
            }
            if ((r.Version >= NiFileVersion.V10_2_0_0 /*V20_0_0_4*/) && (r.Version <= NiFileVersion.V20_0_0_5) && (r.UserVersion2 >= 10))
            {
                if (r.Version < NiFileVersion.V20_0_0_4)
                { }
                numUnknownInts = r.ReadUInt32();
                unknownInts = r.ReadUints(numUnknownInts);
            }




            // Synchronize the interpolator and morphweight structures.
            if (r.Version >= NiFileVersion.V20_2_0_7)
            {
                interpolators = new NiPtr<NiInterpolator>[numInterpolators];
                for (int i = 0; i < numInterpolators; i++)
                {
                    interpolators[i] = interpolatorWeights[i].interpolator;
                }
            }
            else
            {
                interpolatorWeights = new MorphWeight[numInterpolators];
                for (int i = 0; i < numInterpolators; i++)
                {
                    interpolatorWeights[i] = new MorphWeight();
                    interpolatorWeights[i].interpolator = interpolators[i];
                }
            }
        }
    }
    public class NiTextureTransformController : NiFloatInterpController
    {
        public byte unknown2; //Unknown.
        public TexType textureSlot; //The target texture slot.
        public TexTransform operation; //Determines how this controller animates the UV Coordinates. 
        public NiPtr<NiFloatData> data; //Link to NiFloatData.

        public override void Read(NifReader r)
        {
            base.Read(r);
            unknown2 = r.ReadByte();
            textureSlot = (TexType)r.ReadUInt32();
            operation = (TexTransform)r.ReadUInt32();
            if (r.Version <= NiFileVersion.V10_1_0_0)
            {
                data = r.ReadPtr<NiFloatData>();
            }
        }
    }
    public class NiMultiTargetTransformController : NiInterpController
    {
        public ushort numExtraTargets; //The number of target pointers that follow.
        public NiPtr<NiAVObject>[] extraTargets; //IS PTRS### //NiNode Targets to be controlled.

        public override void Read(NifReader r)
        {
            base.Read(r);
            numExtraTargets = r.ReadUInt16();
            extraTargets = r.ReadPtrArr<NiAVObject>(numExtraTargets);
        }
    }
    public class NiBoneLODController : NiTimeController //Level of detail controller for bones.  Priority is arranged from low to high.
    {
        public uint unknownInt1; //Unknown.
        public uint numNodeGroups; //Number of node groups.
        public uint numNodeGroups2; //Number of node groups.
        public NodeGroup[] nodeGroups; //A list of node groups (each group a sequence of bones).
        public uint numShapeGroups; //Number of shape groups.
        public SkinShapeGroup[] shapeGroups1; //List of shape groups.
        public uint numShapeGroups2; //The size of the second list of shape groups.
        public NiPtr<NiTriBasedGeom>[] shapeGroups2; //Group of NiTriShape indices.
        public int unknownInt2; //Unknown.
        public int unknownInt3; //Unknown.

        public override void Read(NifReader r)
        {
            base.Read(r);
            unknownInt1 = r.ReadUInt32();
            numNodeGroups = r.ReadUInt32();
            numNodeGroups2 = r.ReadUInt32();
            nodeGroups = r.ReadNifArray<NodeGroup>(numNodeGroups);
            if ((r.Version >= NiFileVersion.V4_2_2_0) && (r.UserVersion == 0))
            {
                numShapeGroups = r.ReadUInt32();
            }
            if ((r.Version >= NiFileVersion.V10_2_0_0) && (r.Version <= NiFileVersion.V10_2_0_0) && (r.UserVersion == 1))
            {
                numShapeGroups = r.ReadUInt32();
            }
            if ((r.Version >= NiFileVersion.V4_2_2_0) && (r.UserVersion == 0))
            {
                shapeGroups1 = r.ReadNifArray<SkinShapeGroup>(numShapeGroups);
            }
            if ((r.Version >= NiFileVersion.V10_2_0_0) && (r.Version <= NiFileVersion.V10_2_0_0) && (r.UserVersion == 1))
            {
                shapeGroups1 = r.ReadNifArray<SkinShapeGroup>(numShapeGroups);
            }
            if ((r.Version >= NiFileVersion.V4_2_2_0) && (r.UserVersion == 0))
            {
                numShapeGroups2 = r.ReadUInt32();
            }
            if ((r.Version >= NiFileVersion.V10_2_0_0) && (r.Version <= NiFileVersion.V10_2_0_0) && (r.UserVersion == 1))
            {
                numShapeGroups2 = r.ReadUInt32();
            }
            if ((r.Version >= NiFileVersion.V4_2_2_0) && (r.UserVersion == 0))
            {
                shapeGroups2 = r.ReadPtrArr<NiTriBasedGeom>(numShapeGroups2);
            }
            if ((r.Version >= NiFileVersion.V10_2_0_0) && (r.Version <= NiFileVersion.V10_2_0_0) && (r.UserVersion == 1))
            {
                shapeGroups2 = r.ReadPtrArr<NiTriBasedGeom>(numShapeGroups2);
            }
            if ((r.Version >= NiFileVersion.V20_3_0_9) && (r.Version <= NiFileVersion.V20_3_0_9) && (r.UserVersion == 131072))
            {
                unknownInt2 = r.ReadInt32();
                unknownInt3 = r.ReadInt32();
            }
        }
    }
    public class NiBSBoneLODController : NiBoneLODController
    { }
    public class NiTransformController : NiKeyframeController
    { }
    public class NiExtraDataController : NiSingleInterpController
    { }
    public class NiFloatExtraDataController : NiExtraDataController
    {
        public string controllerData; //Refers to a NiFloatExtraData name.
        public byte numExtraBytes; //Number of extra bytes.
        public byte[] unknownBytes;
        public byte[] unknownExtraBytes;

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version >= NiFileVersion.V10_2_0_0)
            {
                controllerData = r.ReadIndexString();
            }
            if (r.Version <= NiFileVersion.V10_1_0_0)
            {
                numExtraBytes = r.ReadByte();
                unknownBytes = r.ReadBytes(7);
                unknownExtraBytes = r.ReadBytes(numExtraBytes);
            }
        }
    }


    public class NiControllerManager : NiTimeController
    {
        public bool cumulative; //Designates whether animation sequences are cumulative?
        public uint numControllerSequences; //The number of controller sequence objects.
        public NiPtr<NiControllerSequence>[] controllerSequences; //Refers to a list of NiControllerSequence object.
        public NiPtr<NiDefaultAVObjectPalette> objectPalette; //Refers to a NiDefaultAVObjectPalette.

        public override void Read(NifReader r)
        {
            base.Read(r);
            cumulative = r.ReadBoolNi();
            numControllerSequences = r.ReadUInt32();
            controllerSequences = r.ReadPtrArr<NiControllerSequence>(numControllerSequences);
            objectPalette = r.ReadPtr<NiDefaultAVObjectPalette>();
        }
    }
    public class NiControllerSequence : NiSequence
    {
        public float weight; //Weight/priority of animation?
        public NiPtr<NiTextKeyExtraData> textKeys2; //Link to NiTextKeyExtraData. Replaces the other Text Keys field in versions 10.1.0.106 and up.
        public CycleType cycleType; //Anim cycle type? Is part of "Flags" in other objects?
        public uint unknownInt0; //Unknown.
        public float frequency; //The animation frequency.
        public float startTime; //The controller sequence start time?
        public float unknownFloat2; //Unknown.
        public float stopTime; //The controller sequence stop time?
        public byte unknownByte; //Unknown.
        public NiPtr<NiControllerManager> manager; //IS PTR### Refers to NiControllerManager which references this object, if any.
        public string targetName; //Name of target node Controller acts on.
        public NiPtr<NiStringPalette> stringPalette; //Refers to NiStringPalette.
        public NiPtr<BSAnimNotes> animNotes; //Unknown
        public short unknownShort1; //Unknown
        public uint unknownInt3; //Unknown, found in some Lazeska and Krazy Rain .KFs (seems to be 64 when present).

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version >= NiFileVersion.V10_1_0_106)
            {
                weight = r.ReadSingle();
                textKeys2 = r.ReadPtr<NiTextKeyExtraData>();
                cycleType = (CycleType)r.ReadInt32();
            }
            if ((r.Version >= NiFileVersion.V10_1_0_106) && (r.Version <= NiFileVersion.V10_1_0_106))
            {
                unknownInt0 = r.ReadUInt32();
            }
            if (r.Version >= NiFileVersion.V10_1_0_106)
            {
                frequency = r.ReadSingle();
                startTime = r.ReadSingle();
            }
            if ((r.Version >= NiFileVersion.V10_2_0_0) && (r.Version <= NiFileVersion.V10_4_0_1))
            {
                unknownFloat2 = r.ReadSingle();
            }
            if (r.Version >= NiFileVersion.V10_1_0_106)
            {
                stopTime = r.ReadSingle();
            }
            if ((r.Version >= NiFileVersion.V10_1_0_106) && (r.Version <= NiFileVersion.V10_1_0_106))
            {
                unknownByte = r.ReadByte();
            }
            if (r.Version >= NiFileVersion.V10_1_0_106)
            {
                manager = r.ReadPtr<NiControllerManager>();
                targetName = r.ReadIndexString();
            }
            if ((r.Version >= NiFileVersion.V10_2_0_0) && (r.Version <= NiFileVersion.V20_0_0_5))
            {
                stringPalette = r.ReadPtr<NiStringPalette>();
            }
            if ((r.Version >= NiFileVersion.V20_2_0_7) && (r.UserVersion >= 11) && (r.UserVersion2 >= 24) && (r.UserVersion2 <= 28))
            {
                animNotes = r.ReadPtr<BSAnimNotes>();
            }
            if ((r.Version >= NiFileVersion.V20_2_0_7) && (r.UserVersion >= 11) && (r.UserVersion2 > 28))
            {
                unknownShort1 = r.ReadInt16();
            }
            if (r.Version >= NiFileVersion.V20_3_0_9)
            {
                unknownInt3 = r.ReadUInt32();
            }
        }
    }
    public class NiSequence : NiObject //Root node used in some Empire Earth II .kf files (version 4.2.2.0). 
    {
        public string name; //Name of this object. This is also the name of the action associated with this file. For instance, if the original NIF file is called "demon.nif" and this animation file contains an attack sequence, then the file would be called "demon_attack1.kf" and this field would contain the string "attack1".
        public string textKeysName; //Name of following referenced NiTextKeyExtraData class.
        public NiPtr<NiTextKeyExtraData> textKeys; //Link to NiTextKeyExtraData.
        public int unknownInt4; //Unknown
        public int unknownInt5; //Unknown
        public uint numControlledBlocks; //Number of controlled objects.
        public uint unknownInt1; //Unknown.
        public ControllerLink[] controlledBlocks; //Refers to controlled objects.

        public override void Read(NifReader r)
        {
            base.Read(r);
            name = r.ReadIndexString();
            if (r.Version <= NiFileVersion.V10_1_0_0)
            {
                textKeysName = r.ReadIndexString();
                textKeys = r.ReadPtr<NiTextKeyExtraData>();
            }
            if ((r.Version >= NiFileVersion.V20_3_0_9) && (r.Version <= NiFileVersion.V20_3_0_9) && (r.UserVersion == 131072))
            {
                unknownInt4 = r.ReadInt32();
                unknownInt5 = r.ReadInt32();
            }
            numControlledBlocks = r.ReadUInt32();
            if (r.Version >= NiFileVersion.V10_1_0_106)
            {
                unknownInt1 = r.ReadUInt32();
            }
            controlledBlocks = r.ReadNifArray<ControllerLink>(numControlledBlocks);
        }

        public override string ToString()
        {
            return GetType().Name + " : " + (name ?? "(no name)");
        }
    }
    public class ControllerLink : INifReadable
    {
        public string targetName; //Name of a controllable object in another NIF file.
        public NiPtr<NiObject> controller; //Link to a controller.
        public NiPtr<NiObject> interpolator; //Link to an interpolator.
        public NiPtr<NiObject> unknownLink2; //Unknown.
        public ushort unknownShort0; //Unknown.
        public byte priority; //Idle animations tend to have low values for this, and NIF objects that have high values tend to correspond with the important parts of the animation.
        public NiPtr<NiStringPalette> stringPalette; //Refers to the NiStringPalette which contains the name of the controlled NIF object.
        public string nodeName; //The name of the animated node.
        public uint nodeNameOffset; //Offset in the string palette where the name of the controlled node (NiNode, NiTriShape, ...) starts.
        public string propertyType; //Name of the property (NiMaterialProperty, ...), if this controller controls a property.
        public uint propertyTypeOffset; //Offset in the string palette where the property (NiMaterialProperty, ...) starts, if this controller controls a property. Otherwise, -1.
        public string controllerType; //Probably the object type name of the controller in the NIF file that is child of the controlled object.
        public uint controllerTypeOffset; //Apparently the offset in the string palette of some type of controller related to Interpolator (for example, a 'NiTransformInterpolator' will have here a 'NiTransformController', etc.). Sometimes the type of controller that links to the interpolator. Probably it refers to the controller in the NIF file that is child of the controlled object, via its type name.
        public string variable1; //Some variable string (such as 'SELF_ILLUM', '0-0-TT_TRANSLATE_U', 'tongue_out', etc.).
        public uint variable1Offset; //Offset in the string palette where some variable string starts (such as 'SELF_ILLUM', '0-0-TT_TRANSLATE_U', 'tongue_out', etc.). Usually, -1.
        public string variable2; //Another variable string, apparently used for particle system controllers.
        public uint variable2Offset; //Offset in the string palette where some variable string starts (so far only 'EmitterActive' and 'BirthRate' have been observed in official files, used for particle system controllers). Usually, -1.

        public void Read(NifReader r)
        {
            if (r.Version <= NiFileVersion.V10_1_0_0)
            {
                targetName = r.ReadIndexString();
            }
            if (r.Version >= NiFileVersion.V10_1_0_106)
            {
                controller = r.ReadPtr<NiObject>();
                interpolator = r.ReadPtr<NiObject>();
            }
            if ((r.Version >= NiFileVersion.V10_1_0_106) && (r.Version <= NiFileVersion.V10_1_0_106))
            {
                unknownLink2 = r.ReadPtr<NiObject>();
                unknownShort0 = r.ReadUInt16();
            }
            if ((r.Version >= NiFileVersion.V10_1_0_106) && (r.UserVersion >= 10))
            {
                priority = r.ReadByte();
            }
            if ((r.Version >= NiFileVersion.V10_2_0_0) && (r.Version <= NiFileVersion.V20_0_0_5))
            {
                stringPalette = r.ReadPtr<NiStringPalette>();
            }
            if ((r.Version >= NiFileVersion.V10_1_0_106) && (r.Version <= NiFileVersion.V10_1_0_106))
            {
                nodeName = r.ReadIndexString();
            }
            if (r.Version >= NiFileVersion.V20_1_0_3)
            {
                nodeName = r.ReadIndexString();
            }
            if ((r.Version >= NiFileVersion.V10_2_0_0) && (r.Version <= NiFileVersion.V20_0_0_5))
            {
                nodeNameOffset = r.ReadUInt32();
            }
            if ((r.Version >= NiFileVersion.V10_1_0_106) && (r.Version <= NiFileVersion.V10_1_0_106))
            {
                propertyType = r.ReadIndexString();
            }
            if (r.Version >= NiFileVersion.V20_1_0_3)
            {
                propertyType = r.ReadIndexString();
            }
            if ((r.Version >= NiFileVersion.V10_2_0_0) && (r.Version <= NiFileVersion.V20_0_0_5))
            {
                propertyTypeOffset = r.ReadUInt32();
            }
            if ((r.Version >= NiFileVersion.V10_1_0_106) && (r.Version <= NiFileVersion.V10_1_0_106))
            {
                controllerType = r.ReadIndexString();
            }
            if (r.Version >= NiFileVersion.V20_1_0_3)
            {
                controllerType = r.ReadIndexString();
            }
            if ((r.Version >= NiFileVersion.V10_2_0_0) && (r.Version <= NiFileVersion.V20_0_0_5))
            {
                controllerTypeOffset = r.ReadUInt32();
            }
            if ((r.Version >= NiFileVersion.V10_1_0_106) && (r.Version <= NiFileVersion.V10_1_0_106))
            {
                variable1 = r.ReadIndexString();
            }
            if (r.Version >= NiFileVersion.V20_1_0_3)
            {
                variable1 = r.ReadIndexString();
            }
            if ((r.Version >= NiFileVersion.V10_2_0_0) && (r.Version <= NiFileVersion.V20_0_0_5))
            {
                variable1Offset = r.ReadUInt32();
            }
            if ((r.Version >= NiFileVersion.V10_1_0_106) && (r.Version <= NiFileVersion.V10_1_0_106))
            {
                variable2 = r.ReadIndexString();
            }
            if (r.Version >= NiFileVersion.V20_1_0_3)
            {
                variable2 = r.ReadIndexString();
            }
            if ((r.Version >= NiFileVersion.V10_2_0_0) && (r.Version <= NiFileVersion.V20_0_0_5))
            {
                variable2Offset = r.ReadUInt32();
            }
        }
    }
    public class NiStringPalette : NiObject //List of 0x00-seperated strings, which are names of controlled objects and controller types.Used in .kf files in conjunction with NiControllerSequence.
    {
        public string palette;
        public uint length;

        public override void Read(NifReader r)
        {
            base.Read(r);
            palette = r.ReadString4bLen();
            length = r.ReadUInt32();
        }
    }
    public class NiAVObjectPalette : NiObject
    { }
    public class NiDefaultAVObjectPalette : NiAVObjectPalette //Unknown. Refers to a list of objects. Used by NiControllerManager.
    {
        public uint unknownInt;
        public uint numObjs;
        public AVObject[] objs;

        public override void Read(NifReader r)
        {
            base.Read(r);
            unknownInt = r.ReadUInt32();
            numObjs = r.ReadUInt32();
            objs = r.ReadNifArray<AVObject>(numObjs);
        }
    }
    public class AVObject : INifReadable
    {
        public string name;
        public NiPtr<NiAVObject> avObject; //IS PTR###

        public void Read(NifReader r)
        {
            name = r.ReadString4bLen();
            avObject = r.ReadPtr<NiAVObject>();
        }

        public override string ToString()
        {
            return GetType().Name + " : " + (name ?? "(no name)");
        }
    }
    public class NodeGroup : INifReadable
    {
        public uint numNodes; //Number of node references that follow.
        public NiPtr<NiNode>[] nodes; //IS PTRS### //The list of NiNode references.

        public void Read(NifReader r)
        {
            numNodes = r.ReadUInt32();
            nodes = r.ReadPtrArr<NiNode>(numNodes);
        }
    }
    public class SkinShapeGroup : INifReadable
    {
        public uint numLinkPairs; //Counts unknown.
        public SkinShape[] linkPairs; //First link is a NiTriShape object. Second link is a NiSkinInstance object.

        public void Read(NifReader r)
        {
            numLinkPairs = r.ReadUInt32();
            linkPairs = r.ReadNifArray<SkinShape>(numLinkPairs);
        }
    }
    public class SkinShape : INifReadable
    {
        public NiPtr<NiTriBasedGeom> shape; //IS PTR### //The shape.
        public NiPtr<NiSkinInstance> skinInstance; //Skinning instance for the shape?

        public void Read(NifReader r)
        {
            shape = r.ReadPtr<NiTriBasedGeom>();
            skinInstance = r.ReadPtr<NiSkinInstance>();
        }
    }
    public enum CycleType : uint //The animation cyle behavior.
    {
        CYCLE_LOOP = 0, /*!< Loop */
        CYCLE_REVERSE = 1, /*!< Reverse */
        CYCLE_CLAMP = 2, /*!< Clamp */
    }

    public class NiInterpolator : NiObject
    { }
    public class NiKeyBasedInterpolator : NiInterpolator
    { }
    public class NiBoolInterpolator : NiKeyBasedInterpolator
    {
        public bool boolValue; //Value when posed?  At time 0?
        public NiPtr<NiBoolData> data; //Refers to a NiBoolData object.

        public override void Read(NifReader r)
        {
            base.Read(r);
            boolValue = r.ReadBoolNi();
            data = r.ReadPtr<NiBoolData>();
        }
    }
    public class NiBoolTimelineInterpolator : NiBoolInterpolator
    { }
    public class NiFloatInterpolator : NiKeyBasedInterpolator
    {
        public float floatValue; //Value when posed?  At time 0?
        public NiPtr<NiFloatData> data; //Float data?

        public override void Read(NifReader r)
        {
            base.Read(r);
            floatValue = r.ReadSingle();
            data = r.ReadPtr<NiFloatData>();
        }
    }
    public class NiPoint3Interpolator : NiKeyBasedInterpolator
    {
        public Vector3 point3Value; //Value when posed?  Value at time 0?
        public NiPtr<NiPosData> data; //Reference to NiPosData.

        public override void Read(NifReader r)
        {
            base.Read(r);
            point3Value = r.ReadVector3();
            data = r.ReadPtr<NiPosData>();
        }
    }
    public class NiTransformInterpolator : NiKeyBasedInterpolator
    {
        public Vector3 translation; //Translate.
        public Quaternion rotation; //Rotation.
        public float scale; //Scale.
        public byte[] unknownBytes; //Unknown.
        public NiPtr<NiTransformData> data; //Refers to NiTransformData.

        public override void Read(NifReader r)
        {
            base.Read(r);
            translation = r.ReadVector3();
            rotation = r.ReadVector4().ToQuaternion();
            scale = r.ReadSingle();
            if ((r.Version >= NiFileVersion.V10_1_0_106) && (r.Version <= NiFileVersion.V10_1_0_106))
            {
                unknownBytes = r.ReadBytes(3);
            }
            data = r.ReadPtr<NiTransformData>();
        }
    }
    public class NiBlendInterpolator : NiInterpolator
    {
        public byte flags;
        public ushort arraySize;
        public ushort arrayGrowBy;
        public float weightThreshold;



        public override void Read(NifReader r)
        {
            base.Read(r);
            //unknownShort = r.ReadUInt16();
            //unknownInt = r.ReadUInt32();

            if (r.Version >= NiFileVersion.V10_1_0_112)
            {
                flags = r.ReadByte();
            }
            if (r.Version <= NiFileVersion.V10_1_0_109)
            {
                arraySize = r.ReadUInt16();
                arrayGrowBy = r.ReadUInt16();
            }
            else
            {
                arraySize = r.ReadByte();
            }
            if (r.Version >= NiFileVersion.V10_1_0_112)
            {
                weightThreshold = r.ReadSingle();
            }

            if (r.Version >= NiFileVersion.V10_1_0_112)
            {
                if ((flags & 1) == 0)
                {
                    var interpCount = r.ReadByte();
                    var singleIndex = r.ReadByte();
                    var highPriority = r.ReadByte();
                    var nextHighPriority = r.ReadByte();
                    var singleTime = r.ReadSingle();
                    var highWeightsSum = r.ReadSingle();
                    var highEaseSpinner = r.ReadSingle();
                    var interpArrayItems = r.ReadNifArray<InterpBlendItem>(arraySize);
                }
            }
            else
            {
                var interpArrayItems = r.ReadNifArray<InterpBlendItem>(arraySize);
                var managerControlled = r.ReadBoolNi();
                var weightThreshold = r.ReadSingle();
                var onlyUseHighestWeight = r.ReadBoolNi();
                if (r.Version <= NiFileVersion.V10_1_0_109)
                {
                    var interpCount = r.ReadUInt16();
                    var singleIndex = r.ReadUInt16();
                }
                else
                {
                    var interpCount = r.ReadByte();
                    var singleIndex = r.ReadByte();
                }
                if (r.Version >= NiFileVersion.V10_1_0_108)
                {
                    var singleInterpolator = r.ReadPtr<NiInterpolator>();
                    var singleTime = r.ReadSingle();
                }
                if (r.Version <= NiFileVersion.V10_1_0_109)
                {
                    var highPriority = r.ReadInt32();
                    var nextHighPriority = r.ReadInt32();
                }
                else
                {
                    var highPriority = r.ReadByte();
                    var nextHighPriority = r.ReadByte();
                }
            }

        }

        public class InterpBlendItem : INifReadable
        {
            public NiPtr<NiInterpolator> interpolator;
            public float weight;
            public float normalizedWeight;
            public int priority;
            public float easeSpinner;

            public void Read(NifReader r)
            {
                interpolator = r.ReadPtr<NiInterpolator>();
                weight = r.ReadSingle();
                normalizedWeight = r.ReadSingle();
                if (r.Version <= NiFileVersion.V10_1_0_109)
                {
                    priority = r.ReadInt32();
                }
                else
                {
                    priority = r.ReadByte();
                }
                easeSpinner = r.ReadSingle();
            }
        }
    }
    public class NiBlendBoolInterpolator : NiBlendInterpolator
    {
        public byte boolValue; //The interpolated bool?

        public override void Read(NifReader r)
        {
            base.Read(r);
            boolValue = r.ReadByte();
        }
    }
    public class NiBlendFloatInterpolator : NiBlendInterpolator
    {
        public float floatValue; //The interpolated float?

        public override void Read(NifReader r)
        {
            base.Read(r);
            floatValue = r.ReadSingle();
        }
    }
    public class NiBlendPoint3Interpolator : NiBlendInterpolator
    {
        public Vector3 pointValue; //The interpolated point?

        public override void Read(NifReader r)
        {
            base.Read(r);
            pointValue = r.ReadVector3();
        }
    }
    public class NiBlendTransformInterpolator : NiBlendInterpolator
    {
        public QuatTransform transformValue;

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version <= NiFileVersion.V10_1_0_109)
            {
                transformValue = new QuatTransform(r);
            }
        }


        public class QuatTransform
        {
            public Vector3 translation;
            public Vector4 rotation;
            public float scale;
            public bool trsValid1;
            public bool trsValid2;
            public bool trsValid3;

            public QuatTransform(NifReader r)
            {
                translation = r.ReadVector3();
                rotation = r.ReadVector4();
                scale = r.ReadSingle();
                if (r.Version <= NiFileVersion.V10_1_0_109)
                {
                    trsValid1 = r.ReadBoolNi();
                    trsValid2 = r.ReadBoolNi();
                    trsValid3 = r.ReadBoolNi();
                }
            }
        }

    }
    public class NiLookAtInterpolator : NiInterpolator
    {
        public ushort unknownShort; //Unknown.
        public NiPtr<NiNode> lookAt; //Refers to a Node to focus on.
        public string target; //Target node name.
        public Vector3 translation; //Translate.
        public Vector4 rotation; //Rotation.
        public float scale; //Scale.
        public NiPtr<NiPoint3Interpolator> unknownLink1; //Refers to NiPoint3Interpolator.
        public NiPtr<NiFloatInterpolator> unknownLink2; //Refers to a NiFloatInterpolator.
        public NiPtr<NiFloatInterpolator> unknownLink3; //Refers to a NiFloatInterpolator.

        public override void Read(NifReader r)
        {
            base.Read(r);
            unknownShort = r.ReadUInt16();
            lookAt = r.ReadPtr<NiNode>();
            target = r.ReadIndexString();
            if (r.Version <= NiFileVersion.V20_5_0_0)
            {
                translation = r.ReadVector3();
                rotation = r.ReadVector4();
                scale = r.ReadSingle();
            }
            unknownLink1 = r.ReadPtr<NiPoint3Interpolator>();
            unknownLink2 = r.ReadPtr<NiFloatInterpolator>();
            unknownLink3 = r.ReadPtr<NiFloatInterpolator>();
        }
    }
    public class NiPathInterpolator : NiKeyBasedInterpolator
    {
        public ushort unknownShort;
        public uint unknownInt;
        public float unknownFloat1;
        public float unknownFloat2;
        public ushort unknownShort2;
        public NiPtr<NiPosData> posData;
        public NiPtr<NiFloatData> floatData;

        public override void Read(NifReader r)
        {
            base.Read(r);
            unknownShort = r.ReadUInt16();
            unknownInt = r.ReadUInt32();
            unknownFloat1 = r.ReadSingle();
            unknownFloat2 = r.ReadSingle();
            unknownShort2 = r.ReadUInt16();
            posData = r.ReadPtr<NiPosData>();
            floatData = r.ReadPtr<NiFloatData>();
        }
    }
    public class NiBSplineInterpolator : NiInterpolator
    {
        public float startTime;
        public float stopTime;
        public NiPtr<NiBSplineData> splineData;
        public NiPtr<NiBSplineBasisData> basisData;

        public override void Read(NifReader r)
        {
            base.Read(r);
            startTime = r.ReadSingle();
            stopTime = r.ReadSingle();
            splineData = r.ReadPtr<NiBSplineData>();
            basisData = r.ReadPtr<NiBSplineBasisData>();
        }
    }
    public class NiBSplineFloatInterpolator : NiBSplineInterpolator
    {
        public float value;//Base value when curve not defined.
        public uint handle;//Handle into the data. (USHRT_MAX for invalid handle.)

        public override void Read(NifReader r)
        {
            base.Read(r);
            value = r.ReadSingle();
            handle = r.ReadUInt32();
        }
    }
    public class NiBSplineCompFloatInterpolator : NiBSplineFloatInterpolator
    {
        public float offset;
        public float halfRange;

        public override void Read(NifReader r)
        {
            base.Read(r);
            offset = r.ReadSingle();
            halfRange = r.ReadSingle();
        }
    }
    public class NiBSplinePoint3Interpolator : NiBSplineInterpolator
    {
        public Vector3 value;//Base value when curve not defined.
        public uint handle;//Handle into the data. (USHRT_MAX for invalid handle.)

        public override void Read(NifReader r)
        {
            base.Read(r);
            value = r.ReadVector3();
            handle = r.ReadUInt32();
        }
    }
    public class NiBSplineCompPoint3Interpolator : NiBSplinePoint3Interpolator
    {
        public float offset;
        public float halfRange;

        public override void Read(NifReader r)
        {
            base.Read(r);
            offset = r.ReadSingle();
            halfRange = r.ReadSingle();
        }
    }
    public class NiBSplineTransformInterpolator : NiBSplineInterpolator
    {
        public NiQuatTransform transform;
        public uint translationHandle;
        public uint rotationHandle;
        public uint scaleHandle;

        public override void Read(NifReader r)
        {
            base.Read(r);
            transform = r.ReadNif<NiQuatTransform>();
            translationHandle = r.ReadUInt32();
            rotationHandle = r.ReadUInt32();
            scaleHandle = r.ReadUInt32();
        }
    }
    public class NiBSplineCompTransformInterpolator : NiBSplineTransformInterpolator
    {
        public float translationOffset;
        public float translationHalfRange;
        public float rotationOffset;
        public float rotationHalfRange;
        public float scaleOffset;
        public float scaleHalfRange;

        public override void Read(NifReader r)
        {
            base.Read(r);
            translationOffset = r.ReadSingle();
            translationHalfRange = r.ReadSingle();
            rotationOffset = r.ReadSingle();
            rotationHalfRange = r.ReadSingle();
            scaleOffset = r.ReadSingle();
            scaleHalfRange = r.ReadSingle();
        }
    }


    public class NiKeyframeData : NiObject
    {
        public uint numRotationKeys; //The number of quaternion rotation keys. If the rotation type is XYZ (type 4) then this *must* be set to 1, and in this case the actual number of keys is stored in the XYZ Rotations field.
        public KeyType rotationType; //The type of interpolation to use for rotation.  Can also be 4 to indicate that separate X, Y, and Z values are used for the rotation instead of Quaternions.
        public KeyQuaternion[] quaternionKeys; //The rotation keys if Quaternion rotation is used.
        public float unknownFloat; //Possibly a vestigial time value?  Doesn't appear to be significant.
        public KeyGroup<float>[] xyzRotations; //Individual arrays of keys for rotating X, Y, and Z individually.
        public KeyGroup<Vector3> translations; //Translation keys.
        public KeyGroup<float> scales; //Scale keys.

        public override void Read(NifReader r)
        {
            base.Read(r);
            numRotationKeys = r.ReadUInt32();
            if (numRotationKeys != 0)
            {
                rotationType = (KeyType)r.ReadUInt32();
            }
            if (rotationType != KeyType.XYZ_ROTATION_KEY)
            {
                quaternionKeys = new KeyQuaternion[numRotationKeys];
                for (int i = 0; i < numRotationKeys; i++)
                {
                    quaternionKeys[i] = new KeyQuaternion(r, rotationType);
                }
            }
            if (r.Version <= NiFileVersion.V10_1_0_0)
            {
                if (rotationType == KeyType.XYZ_ROTATION_KEY)
                {
                    unknownFloat = r.ReadSingle();
                }
            }
            if (rotationType == KeyType.XYZ_ROTATION_KEY)
            {
                xyzRotations = new KeyGroup<float>[3];
                for (int i = 0; i < 3; i++)
                {
                    xyzRotations[i] = new KeyGroup<float>(r, rdr => rdr.ReadSingle());
                }
            }
            translations = new KeyGroup<Vector3>(r, rdr => rdr.ReadVector3());
            scales = new KeyGroup<float>(r, rdr => rdr.ReadSingle());
        }
    }
    public enum KeyType : uint
    {
        LINEAR_KEY = 1, /*!< Use linear interpolation. */
        QUADRATIC_KEY = 2, /*!< Use quadratic interpolation.  Forward and back tangents will be stored. */
        TBC_KEY = 3, /*!< Use Tension Bias Continuity interpolation.  Tension, bias, and continuity will be stored. */
        XYZ_ROTATION_KEY = 4, /*!< For use only with rotation data.  Separate X, Y, and Z keys will be stored instead of using quaternions. */
        CONST_KEY = 5, /*!< Step function. Used for visibility keys in NiBoolData. */
    }
    public class Key<T> where T : unmanaged
    {
        public float time; /*!< The time on the animation timeline that this keyframe takes affect. */
        public T data; /*!< The data being keyed to the timeline. */
        public T forward_tangent; /*!< A piece of data of the same type as is being keyed to the time line used as the forward tangent in quadratic interpolation.  Ignored if key type is set as something else. */
        public T backward_tangent; /*!< A piece of data of the same type as is being keyed to the time line used as the backward tangent in quadratic interpolation.  Ignored if key type is set as something else. */
        public float tension; /*!< The amount of tension to use in tension, bias, continuity interpolation.  Ignored if key type is something else.*/
        public float bias; /*!< The amount of bias to use in tension, bias, continuity interpolation.  Ignored if key type is something else.*/
        public float continuity; /*!< The amount of continuity to use in tension, bias, continuity interpolation.  Ignored if key type is something else.*/

        public Key()
        { }
        public Key(NifReader r, Func<NifReader, T> readFunc, KeyType type)
        {
            time = r.ReadSingle();
            data = readFunc(r);

            if ((type < KeyType.LINEAR_KEY) || (type > KeyType.TBC_KEY))
            {
                type = KeyType.LINEAR_KEY;
                //throw new Exception("Invalid key type.");
            }

            if (type == KeyType.QUADRATIC_KEY)
            {
                forward_tangent = readFunc(r);
                backward_tangent = readFunc(r);
            }
            else if (type == KeyType.TBC_KEY)
            {
                tension = r.ReadSingle();
                bias = r.ReadSingle();
                continuity = r.ReadSingle();
            }
        }
    }
    public class KeyGroup<T> where T : unmanaged
    {
        public uint numKeys;
        public KeyType interpolation;
        public Key<T>[] keys;

        public KeyGroup(NifReader r, Func<NifReader, T> readFunc)
        {
            numKeys = r.ReadUInt32();
            if (numKeys != 0)
            {
                interpolation = (KeyType)r.ReadUInt32();
            }
            keys = new Key<T>[numKeys];
            for (int i = 0; i < numKeys; i++)
            {
                keys[i] = new Key<T>(r, readFunc, interpolation);
            }
        }
    }
    public class KeyQuaternion : Key<Quaternion>
    {
        public KeyQuaternion(NifReader r, KeyType type)
        {
            //TODO: does this really need to be diferent to the base class..?

            time = r.ReadSingle();
            data = r.ReadVector4().ToQuaternion();

            if (type < KeyType.LINEAR_KEY || type > KeyType.TBC_KEY)
            {
                type = KeyType.LINEAR_KEY;
                //throw new Exception("Invalid key type.");
            }
            if (type == KeyType.TBC_KEY)
            {
                tension = r.ReadSingle();
                bias = r.ReadSingle();
                continuity = r.ReadSingle();
            }
        }
    }
    public class NiTransformData : NiKeyframeData
    { }
    public class NiPosData : NiObject
    {
        public KeyGroup<Vector3> data; //The position keys.

        public override void Read(NifReader r)
        {
            base.Read(r);
            data = new KeyGroup<Vector3>(r, rdr => rdr.ReadVector3());
        }
    }
    public class NiVisData : NiObject
    {
        public uint numKeys; //The number of visibility keys that follow.
        public Key<byte>[] keys; //The visibility keys.

        public override void Read(NifReader r)
        {
            base.Read(r);
            numKeys = r.ReadUInt32();
            keys = new Key<byte>[numKeys];
            for (int i = 0; i < numKeys; i++)
            {
                keys[i] = new Key<byte>(r, rdr => rdr.ReadByte(), KeyType.LINEAR_KEY);
            }
        }
    }
    public class NiBoolData : NiObject
    {
        public KeyGroup<byte> data; //The boolean keys.

        public override void Read(NifReader r)
        {
            base.Read(r);
            data = new KeyGroup<byte>(r, rdr => rdr.ReadByte());
        }
    }
    public class NiFloatData : NiObject
    {
        public KeyGroup<float> data;

        public override void Read(NifReader r)
        {
            base.Read(r);
            data = new KeyGroup<float>(r, rdr => rdr.ReadSingle());
        }
    }
    public class NiColorData : NiObject
    {
        public KeyGroup<Vector4> data;

        public override void Read(NifReader r)
        {
            base.Read(r);
            data = new KeyGroup<Vector4>(r, rdr => rdr.ReadVector4());
        }
    }
    public class NiMorphData : NiObject
    {
        public uint numMorphs; //Number of morphing object.
        public uint numVertices; //Number of vertices.
        public byte relativeTargets; //This byte is always 1 in all official files.
        public Morph[] morphs; //The geometry morphing objects.

        public override void Read(NifReader r)
        {
            base.Read(r);
            numMorphs = r.ReadUInt32();
            numVertices = r.ReadUInt32();
            relativeTargets = r.ReadByte();
            morphs = new Morph[numMorphs];
            for (int i = 0; i < numMorphs; i++)
            {
                morphs[i] = new Morph(r, numVertices);
            }
        }
    }
    public class Morph
    {
        public string frameName; //Name of the frame.
        public uint numKeys; //The number of morph keys that follow.
        public KeyType interpolation; //Unlike most objects, the presense of this value is not conditional on there being keys.
        public Key<float>[] keys; //The morph key frames.
        public float legacyWeight;
        public Vector3[] vectors; //Morph vectors.

        public Morph(NifReader r, uint numVertices)
        {
            if (r.Version >= NiFileVersion.V10_1_0_106)
            {
                frameName = r.ReadIndexString();
            }
            if (r.Version <= NiFileVersion.V10_1_0_0)
            {
                numKeys = r.ReadUInt32();
                interpolation = (KeyType)r.ReadUInt32();
                keys = new Key<float>[numKeys];
                for (int i = 0; i < numKeys; i++)
                {
                    keys[i] = new Key<float>(r, rdr => rdr.ReadSingle(), interpolation);
                }
            }
            if ((r.Version >= NiFileVersion.V10_1_0_104) && (r.Version <= NiFileVersion.V20_1_0_2) && (r.UserVersion2 < 10))
            {
                legacyWeight = r.ReadSingle();
            }
            else
            { }
            //if ((r.Version >= NiFileVersion.V10_1_0_106) && (r.Version <= NiFileVersion.V10_2_0_0))
            //{
            //    unknownInt = r.ReadUInt32();
            //}
            //if ((r.Version >= NiFileVersion.V20_0_0_4) && (r.Version <= NiFileVersion.V20_0_0_5) && (r.UserVersion == 0))
            //{
            //    unknownInt = r.ReadUInt32();
            //}
            vectors = r.ReadVector3s(numVertices);
        }
    }
    public class MorphWeight : INifReadable
    {
        public NiPtr<NiInterpolator> interpolator;
        public float weight_;

        public void Read(NifReader r)
        {
            interpolator = r.ReadPtr<NiInterpolator>();
            weight_ = r.ReadSingle();
        }
    }
    public enum TargetColor : ushort //Used by NiPoint3InterpControllers to select which type of color in the controlled object that will be animated.
    {
        TC_AMBIENT = 0, /*!< Control the ambient color. */
        TC_DIFFUSE = 1, /*!< Control the diffuse color. */
        TC_SPECULAR = 2, /*!< Control the specular color. */
        TC_SELF_ILLUM = 3, /*!< Control the self illumination color. */
    }
    public enum TexTransform : uint //Determines how a NiTextureTransformController animates the UV coordinates.
    {
        TT_TRANSLATE_U = 0, /*!< Means this controller moves the U texture cooridnates. */
        TT_TRANSLATE_V = 1, /*!< Means this controller moves the V texture cooridnates. */
        TT_ROTATE = 2, /*!< Means this controller roates the UV texture cooridnates. */
        TT_SCALE_U = 3, /*!< Means this controller scales the U texture cooridnates. */
        TT_SCALE_V = 4, /*!< Means this controller scales the V texture cooridnates. */
    }


    public class NiBSplineData : NiObject
    {
        //Contains one or more sets of control points for use in interpolation of open, uniform B-Splines, stored as either float or compact.
        public uint numFloatControlPoints;
        public float[] floatControlPoints;
        public uint numCompactControlPoints;
        public short[] compactControlPoints;//Signed shorts representing the data from 0 to 1 (scaled by SHRT_MAX).

        public override void Read(NifReader r)
        {
            base.Read(r);
            numFloatControlPoints = r.ReadUInt32();
            floatControlPoints = r.ReadFloats(numFloatControlPoints);
            numCompactControlPoints = r.ReadUInt32();
            compactControlPoints = r.ReadShorts(numCompactControlPoints);
        }
    }
    public class NiBSplineBasisData : NiObject
    {
        //Contains an NiBSplineBasis for use in interpolation of open, uniform B-Splines.
        public uint numControlPoints;//The number of control points of the B-spline (number of frames of animation plus degree of B-spline minus one).

        public override void Read(NifReader r)
        {
            base.Read(r);
            numControlPoints = r.ReadUInt32();
        }
    }

    #endregion


    #region NiGeometry and associated classes

    public class NiGeometry : NiAVObject
    {
        public NiPtr<NiGeometryData> data; //Data index (NiTriShapeData/NiTriStripData).
        public NiPtr<NiSkinInstance> skinInstance; //Skin instance index.
        public uint numMaterials; //Num Materials
        public string[] materialName; //Unknown string.  Shader?
        public int[] materialExtraData; //Unknown integer; often -1. (Is this a link, array index?)
        public int activeMaterial; //Active Material; often -1. (Is this a link, array index?)
        public bool hasShader; //Shader.
        public string shaderName; //The shader name.
        public int unknownInteger; //Unknown value, usually -1. (Not a link)
        public byte unknownByte2; //Cyanide extension (only in version 10.2.0.0?). 
        public int unknownInteger2; //Unknown.
        public bool dirtyFlag; //Dirty Flag?
        public NiPtr<NiProperty>[] bsProperties; //Two property links, used by Bethesda.
        public Vector4 _particlesBoundingSphere;
        public Vector3 _particlesBoundingBoxMin;
        public Vector3 _particlesBoundingBoxMax;
        public NiPtr<NiObject> _particlesSkin;

        public override void Read(NifReader r)
        {
            base.Read(r);
            if ((r.Version == NiFileVersion.V20_2_0_7) && (r.UserVersion2 >= 100) && (this is NiParticleSystem))
            {
                _particlesBoundingSphere = r.ReadVector4();
                if (r.UserVersion2 == 155)//FO76
                {
                    _particlesBoundingBoxMin = r.ReadVector3();
                    _particlesBoundingBoxMax = r.ReadVector3();
                }
                _particlesSkin = r.ReadPtr<NiObject>();
            }
            else
            {
                data = r.ReadPtr<NiGeometryData>();
                if (r.Version >= NiFileVersion.V3_3_0_13)
                {
                    skinInstance = r.ReadPtr<NiSkinInstance>();
                }
                if (r.Version >= NiFileVersion.V20_2_0_7)
                {
                    numMaterials = r.ReadUInt32();
                    materialName = r.ReadIndexStrings(numMaterials);
                    materialExtraData = r.ReadInts(numMaterials);
                    activeMaterial = r.ReadInt32();
                }
                if ((r.Version >= NiFileVersion.V10_0_1_0) && (r.Version <= NiFileVersion.V20_1_0_3))
                {
                    hasShader = r.ReadBoolNi();
                    if (hasShader)
                    {
                        shaderName = r.ReadIndexString();
                        unknownInteger = r.ReadInt32();
                    }
                }
                if (r.UserVersion == 1)
                {
                    unknownByte2 = r.ReadByte();
                }
                if ((r.Version >= NiFileVersion.V10_4_0_1) && (r.Version <= NiFileVersion.V10_4_0_1))
                {
                    unknownInteger2 = r.ReadInt32();
                }
                if (r.Version >= NiFileVersion.V20_2_0_7)
                {
                    dirtyFlag = r.ReadBoolNi();
                }
            }
            if ((r.Version >= NiFileVersion.V20_2_0_7) && (r.UserVersion2 > 34))
            {
                bsProperties = r.ReadPtrArr<NiProperty>(2);
            }
        }
    }
    public class NiGeometryData : NiObject
    {
        public enum ConsistencyType : ushort
        {
            CT_MUTABLE = 0x0000, /*!< Mutable Mesh */
            CT_STATIC = 0x4000, /*!< Static Mesh */
            CT_VOLATILE = 0x8000, /*!< Volatile Mesh */
        }

        public uint unknownInt; //Unknown identifier. Always 0.
        public ushort numVertices; //Number of vertices.
        public ushort bsMaxVertices; //Bethesda uses this for max number of particles in NiPSysData.
        public byte keepFlags; //Used with NiCollision objects when OBB or TRI is set.
        public byte compressFlags; //Unknown.
        public bool hasVertices; //Is the vertex array present? (Always non-zero.)
        public Vector3[] vertices; //The mesh vertices.
        public ushort numUvSets; //Flag for tangents and bitangents in upper byte. Texture flags in lower byte.
        public ushort bsNumUvSets; //Bethesda's version of this field for nif versions 20.2.0.7 and up. Only a single bit denotes whether uv's are present. For example, see meshes/architecture/megaton/megatonrampturn45sml.nif in Fallout 3.
        public SkyrimHavokMaterial skyrimMaterial; //Unknown, seen in Skyrim.
        public bool hasNormals; //Do we have lighting normals? These are essential for proper lighting: if not present, the model will only be influenced by ambient light.
        public Vector3[] normals; //The lighting normals.
        public Vector3[] tangents; //Tangent vectors.
        public Vector3[] bitangents; //Bitangent vectors.
        public Vector3 center; //Center of the bounding box (smallest box that contains all vertices) of the mesh.
        public float radius; //Radius of the mesh: maximal Euclidean distance between the center and all vertices.
        public ushort[] unknown13Shorts; //Unknown, always 0?
        public bool hasVertexColors; //Do we have vertex colors? These are usually used to fine-tune the lighting of the model. Note: how vertex colors influence the model can be controlled by having a NiVertexColorProperty object as a property child of the root node. If this property object is not present, the vertex colors fine-tune lighting. Note 2: set to either 0 or 0xFFFFFFFF for NifTexture compatibility.
        public Vector4[] vertexColors; //The vertex colors.
        public bool hasUv; //Do we have UV coordinates? Note: for compatibility with NifTexture, set this value to either 0x00000000 or 0xFFFFFFFF.
        public Vector2[][] uvSets; //The UV texture coordinates. They follow the OpenGL standard: some programs may require you to flip the second coordinate.
        public ConsistencyType consistencyFlags; //Consistency Flags
        public NiPtr<NiAbstractAdditionalGeometryData> additionalData; //Unknown.

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version >= NiFileVersion.V10_2_0_0)
            {
                unknownInt = r.ReadUInt32();
            }
            if (!(this is NiPSysData))
            {
                numVertices = r.ReadUInt16();
            }
            if ((r.Version < NiFileVersion.V20_2_0_7) || (r.UserVersion < 11))
            {
                if (this is NiPSysData)
                {
                    numVertices = r.ReadUInt16();
                }
            }
            if ((r.Version >= NiFileVersion.V20_2_0_7) && (r.UserVersion >= 11))
            {
                if (this is NiPSysData)
                {
                    /*
                    Bethesda 20.2.0.7 NIFs: NiParticlesData no longer inherits from NiGeometryData and inherits NiObject directly. 
                    "Num Vertices" is renamed to "BS Max Vertices" for Bethesda 20.2 because Vertices, Normals, Tangents, Colors, and UV arrays
                    do not have length for NiPSysData regardless of "Num" or booleans.
                    */
                    bsMaxVertices = r.ReadUInt16();
                }
            }
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                keepFlags = r.ReadByte();
                compressFlags = r.ReadByte();
            }
            hasVertices = r.ReadBoolNi();
            if (hasVertices)
            {
                vertices = r.ReadVector3s(numVertices);
            }
            if ((r.Version >= NiFileVersion.V10_0_1_0) && (!((r.Version >= NiFileVersion.V20_2_0_7) && (r.UserVersion >= 11))))
            {
                numUvSets = r.ReadUInt16();
            }
            if ((r.Version >= NiFileVersion.V20_2_0_7) && (r.UserVersion >= 11))
            {
                bsNumUvSets = r.ReadUInt16();
            }
            if ((r.Version >= NiFileVersion.V20_2_0_7) && (r.UserVersion == 12))
            {
                if (!(this is NiPSysData))
                {
                    skyrimMaterial = (SkyrimHavokMaterial)r.ReadUInt32();
                }
            }
            hasNormals = r.ReadBoolNi();
            if (hasNormals)
            {
                normals = r.ReadVector3s(numVertices);
            }
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                if (hasNormals && (((numUvSets & 61440) != 0) || ((bsNumUvSets & 61440) != 0)))
                {
                    tangents = r.ReadVector3s(numVertices);
                    bitangents = r.ReadVector3s(numVertices);
                }
            }
            center = r.ReadVector3();
            radius = r.ReadSingle();
            if ((r.Version >= NiFileVersion.V20_3_0_9) && (r.Version <= NiFileVersion.V20_3_0_9) && (r.UserVersion == 131072))
            {
                unknown13Shorts = r.ReadUshorts(13);
            }
            hasVertexColors = r.ReadBoolNi();
            if (hasVertexColors)
            {
                vertexColors = r.ReadVector4s(numVertices);
            }
            if (r.Version <= NiFileVersion.V4_2_2_0)
            {
                numUvSets = r.ReadUInt16();
            }
            if (r.Version <= NiFileVersion.V4_0_0_2)
            {
                hasUv = r.ReadBoolNi();
            }
            uvSets = new Vector2[(numUvSets & 63) | (bsNumUvSets & 1)][];
            for (uint i = 0; i < uvSets.Length; i++)
            {
                uvSets[i] = r.ReadVector2s(numVertices);
            }
            if ((r.Version >= NiFileVersion.V10_0_1_0) && (r.UserVersion < 12))
            {
                consistencyFlags = (ConsistencyType)r.ReadUInt16();
            }
            if ((r.Version >= NiFileVersion.V10_0_1_0) && (r.UserVersion >= 12))
            {
                if (!(this is NiPSysData))
                {
                    consistencyFlags = (ConsistencyType)r.ReadUInt16();
                }
            }
            if ((r.Version >= NiFileVersion.V20_0_0_4) && (r.UserVersion < 12))
            {
                additionalData = r.ReadPtr<NiAbstractAdditionalGeometryData>();
            }
            if ((r.Version >= NiFileVersion.V20_0_0_4) && (r.UserVersion >= 12))
            {
                if (!(this is NiPSysData))
                {
                    additionalData = r.ReadPtr<NiAbstractAdditionalGeometryData>();
                }
            }
        }
    }
    public class NiAbstractAdditionalGeometryData : NiObject
    { }
    public class NiTriBasedGeomData : NiGeometryData
    {
        public ushort numTriangles; // Number of triangles.

        public override void Read(NifReader r)
        {
            base.Read(r);
            numTriangles = r.ReadUInt16();
        }
    }
    public class NiTriBasedGeom : NiGeometry
    { }
    public class NiTriStripsData : NiTriBasedGeomData
    {
        public ushort numStrips; //Number of OpenGL triangle strips that are present.
        public ushort[] stripLengths; //The number of points in each triangle strip.
        public bool hasPoints; //Do we have strip point data?
        public ushort[][] points; //The points in the Triangle strips.  Size is the sum of all entries in Strip Lengths.

        public override void Read(NifReader r)
        {
            base.Read(r);
            numStrips = r.ReadUInt16();
            stripLengths = r.ReadUshorts(numStrips);
            if (r.Version <= NiFileVersion.V10_0_1_2)
            {
                points = new ushort[numStrips][];
                for (uint i = 0; i < points.Length; i++)
                {
                    points[i] = r.ReadUshorts(stripLengths[i]);
                }
            }
            if (r.Version >= NiFileVersion.V10_0_1_3)
            {
                hasPoints = r.ReadBoolNi();
                if (hasPoints)
                {
                    points = new ushort[numStrips][];
                    for (uint i = 0; i < points.Length; i++)
                    {
                        points[i] = r.ReadUshorts(stripLengths[i]);
                    }
                }
            }
        }
    }
    public class NiTriStrips : NiTriBasedGeom
    { }
    public class NiTriShape : NiTriBasedGeom
    { }
    public class NiTriShapeData : NiTriBasedGeomData
    {
        public uint numTrianglePoints; //Num Triangles times 3.
        public bool hasTriangles; //Do we have triangle data?
        public ushort[] triangles; //Triangle data. //actually just indices for triangle list
        public ushort numMatchGroups; //Number of shared normals groups.
        public MatchGroup[] matchGroups; //The shared normals.

        public override void Read(NifReader r)
        {
            base.Read(r);
            numTrianglePoints = r.ReadUInt32();
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                hasTriangles = r.ReadBoolNi();
            }
            if (r.Version <= NiFileVersion.V10_0_1_2)
            {
                triangles = r.ReadUshorts(numTriangles * 3u);
                hasTriangles = (triangles.Length > 0);
            }
            if (r.Version >= NiFileVersion.V10_0_1_3)
            {
                if (hasTriangles)
                {
                    triangles = r.ReadUshorts(numTriangles * 3u);
                }
            }
            if (r.Version >= NiFileVersion.V3_1)
            {
                numMatchGroups = r.ReadUInt16();
                matchGroups = r.ReadNifArray<MatchGroup>(numMatchGroups);
            }
        }
    }
    public class MatchGroup : INifReadable
    {
        public ushort numVertices; //Number of vertices in this group.
        public ushort[] vertexIndices; //The vertex indices.

        public void Read(NifReader r)
        {
            numVertices = r.ReadUInt16();
            vertexIndices = r.ReadUshorts(numVertices);
        }
    }

    public class SkinData
    {
        public SkinTransform skinTransform; //Offset of the skin from this bone in bind position.
        public Vector3 boundingSphereOffset; //Translation offset of a bounding sphere holding all vertices. (Note that its a Sphere Containing Axis Aligned Box not a minimum volume Sphere)
        public float boundingSphereRadius; //Radius for bounding sphere holding all vertices.
        public ushort[] unknown13Shorts; //Unknown, always 0?
        public ushort numVertices; //Number of weighted vertices.
        public SkinWeight[] vertexWeights; //The vertex weights.

        public void Read(NifReader r, byte hasVertexWeights)
        {
            skinTransform = r.ReadNif<SkinTransform>();
            boundingSphereOffset = r.ReadVector3();
            boundingSphereRadius = r.ReadSingle();
            if ((r.Version >= NiFileVersion.V20_3_0_9) && (r.Version <= NiFileVersion.V20_3_0_9) && (r.UserVersion == 131072))
            {
                unknown13Shorts = r.ReadUshorts(13);
            }
            numVertices = r.ReadUInt16();
            if (r.Version <= NiFileVersion.V4_2_1_0)
            {
                vertexWeights = r.ReadNifArray<SkinWeight>(numVertices);
            }
            if (r.Version >= NiFileVersion.V4_2_2_0)
            {
                if (hasVertexWeights != 0)
                {
                    vertexWeights = r.ReadNifArray<SkinWeight>(numVertices);
                }
            }
        }
    }
    public class SkinWeight : INifReadable
    {
        public ushort index; //The vertex index, in the mesh.
        public float weight; //The vertex weight - between 0.0 and 1.0

        public void Read(NifReader r)
        {
            index = r.ReadUInt16();
            weight = r.ReadSingle();
        }
    }
    public class SkinTransform : INifReadable
    {
        public Matrix3x3 rotation; //The rotation part of the transformation matrix.
        public Vector3 translation; //The translation vector.
        public float scale; //Scaling part (only uniform scaling is supported).

        public void Read(NifReader r)
        {
            rotation = r.ReadMatrix3x3();
            translation = r.ReadVector3();
            scale = r.ReadSingle();
        }
    }
    public class SkinPartition : INifReadable
    {
        public ushort numVertices; //Number of vertices in this submesh.
        public ushort numTriangles; //Number of triangles in this submesh.
        public ushort numBones; //Number of bones influencing this submesh.
        public ushort numStrips; //Number of strips in this submesh (zero if not stripped).
        public ushort numWeightsPerVertex; //Number of weight coefficients per vertex. The Gamebryo engine seems to work well only if this number is equal to 4, even if there are less than 4 influences per vertex.
        public ushort[] bones; //List of bones.
        public bool hasVertexMap; //Do we have a vertex map?
        public ushort[] vertexMap; //Maps the weight/influence lists in this submesh to the vertices in the shape being skinned.
        public bool hasVertexWeights; //Do we have vertex weights?
        public float[] vertexWeights; //The vertex weights.
        public ushort[] stripLengths; //The strip lengths.
        public bool hasFaces; //Do we have triangle or strip data?
        public ushort[][] strips; //The strips.
        public ushort[] triangles; //The triangles. (ACTUALLY JUST INDICES ARRAY)
        public bool hasBoneIndices; //Do we have bone indices?
        public byte[] boneIndices; //Bone indices, they index into 'Bones'.
        public ushort unknownShort; //Unknown
        public ushort unknown83C3; //Unknown.
        public ushort unknown00001; //Unknown.
        public ushort numVertices2; //Unknown.
        public ushort unknown00002; //Unknown.
        public ushort unknown00003; //Unknown.
        public ushort unknown00004; //Unknown.
        public SkinPartitionUnknownItem1[] unknownArr1; //Unknown.
        public byte lodLevel;
        public bool globalVB;
        public BSVertexDesc vertexDesc;
        public ushort[] trianglesCopy;

        public void Read(NifReader r)
        {
            numVertices = r.ReadUInt16();
            numTriangles = r.ReadUInt16();
            numBones = r.ReadUInt16();
            numStrips = r.ReadUInt16();
            numWeightsPerVertex = r.ReadUInt16();
            bones = r.ReadUshorts(numBones);
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                hasVertexMap = r.ReadBoolNi();
            }
            if (r.Version <= NiFileVersion.V10_0_1_2)
            {
                vertexMap = r.ReadUshorts(numVertices);
            }
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                if (hasVertexMap)
                {
                    vertexMap = r.ReadUshorts(numVertices);
                }
                hasVertexWeights = r.ReadBoolNi();
            }
            if (r.Version <= NiFileVersion.V10_0_1_2)
            {
                vertexWeights = r.ReadFloats((uint)numVertices * numWeightsPerVertex);
            }
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                if (hasVertexWeights)
                {
                    vertexWeights = r.ReadFloats((uint)numVertices * numWeightsPerVertex);
                }
            }
            stripLengths = r.ReadUshorts(numStrips);
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                hasFaces = r.ReadBoolNi();
            }
            if (r.Version <= NiFileVersion.V10_0_1_2)
            {
                if (numStrips != 0)
                {
                    strips = new ushort[numStrips][];
                    for (uint i = 0; i < numStrips; i++)
                    {
                        strips[i] = r.ReadUshorts(stripLengths[i]);
                    }
                }
            }
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                if (hasFaces && (numStrips != 0))
                {
                    strips = new ushort[numStrips][];
                    for (uint i = 0; i < numStrips; i++)
                    {
                        strips[i] = r.ReadUshorts(stripLengths[i]);
                    }
                }
            }
            if (r.Version <= NiFileVersion.V10_0_1_2)
            {
                if (numStrips == 0)
                {
                    triangles = r.ReadUshorts(numTriangles * 3u);
                }
            }
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                if (hasFaces && (numStrips == 0))
                {
                    triangles = r.ReadUshorts(numTriangles * 3u);
                }
            }
            hasBoneIndices = r.ReadBoolNi();
            if (hasBoneIndices)
            {
                boneIndices = r.ReadBytes(numVertices * numWeightsPerVertex);
            }
            if (r.UserVersion >= 12)
            {
                //unknownShort = r.ReadUInt16();
            }
            if ((r.Version >= NiFileVersion.V10_2_0_0) && (r.Version <= NiFileVersion.V10_2_0_0) && (r.UserVersion == 1))
            {
                unknown83C3 = r.ReadUInt16();
                unknown00001 = r.ReadUInt16();
                numVertices2 = r.ReadUInt16();
                unknown00002 = r.ReadUInt16();
                unknown00003 = r.ReadUInt16();
                unknown00004 = r.ReadUInt16();
                unknownArr1 = r.ReadNifArray<SkinPartitionUnknownItem1>(numVertices2);
            }
            if (r.Version == NiFileVersion.V20_2_0_7)
            {
                if (r.UserVersion2 > 34)//>FO3
                {
                    lodLevel = r.ReadByte();
                    globalVB = r.ReadBoolNi();
                }
                if (r.UserVersion2 == 100)//SSE
                {
                    vertexDesc = r.ReadUInt64();
                    switch (vertexDesc)
                    {
                        case 0x0005b0007065040a:
                        case 0x0007b0008765040b:
                        case 0x0047a00043210047:
                        case 0x0055a06030210047:
                        case 0x0045a00030210046:
                        case 0x0046200021000045:
                        case 0x0044200010000044:
                        case 0x0004300050000408:
                        case 0x0006300065000409:
                        case 0x0004900050040008:
                        case 0x0006900065040009:
                            break;
                        default:
                            break;
                    }
                    trianglesCopy = r.ReadUshorts(numTriangles * 3u);
                }
            }
        }
    }
    public class SkinPartitionUnknownItem1 : INifReadable
    {
        public uint unknownFlags; //Unknown.
        public float f1; //Unknown.
        public float f2; //Unknown.
        public float f3; //Unknown.
        public float f4; //Unknown.
        public float f5; //Unknown.

        public void Read(NifReader r)
        {
            unknownFlags = r.ReadUInt32();
            f1 = r.ReadSingle();
            f2 = r.ReadSingle();
            f3 = r.ReadSingle();
            f4 = r.ReadSingle();
            f5 = r.ReadSingle();
        }
    }
    public class NiSkinPartition : NiObject
    {
        public uint numSkinPartitionBlocks; //Unknown.
        public SkinPartition[] skinPartitionBlocks; //Skin partition objects.
        public uint vertexDataSize;//SSE only
        public uint vertexSize;//SSE only
        public BSVertexDesc vertexDesc;//SSE only
        public byte[] vertexData;//SSE only

        public override void Read(NifReader r)
        {
            base.Read(r);
            numSkinPartitionBlocks = r.ReadUInt32();
            if ((r.Version == NiFileVersion.V20_2_0_7) && (r.UserVersion2 == 100)) //SSE
            {
                vertexDataSize = r.ReadUInt32();
                vertexSize = r.ReadUInt32();
                vertexDesc = r.ReadUInt64();
                if (vertexDataSize > 0)
                {
                    vertexData = r.ReadBytes((int)vertexDataSize);
                }
            }
            skinPartitionBlocks = r.ReadNifArray<SkinPartition>(numSkinPartitionBlocks);
        }
    }
    public class NiSkinData : NiObject
    {
        public SkinTransform skinTransform; //Offset of the skin from this bone in bind position.
        public uint numBones; //Number of bones.
        public NiPtr<NiSkinPartition> skinPartition; //This optionally links a NiSkinPartition for hardware-acceleration information.
        public byte hasVertexWeights; //Enables Vertex Weights for this NiSkinData.
        public SkinData[] boneList; //Contains offset data for each node that this skin is influenced by.

        public override void Read(NifReader r)
        {
            base.Read(r);
            skinTransform = r.ReadNif<SkinTransform>();
            numBones = r.ReadUInt32();
            if ((r.Version >= NiFileVersion.V4_0_0_2) && (r.Version <= NiFileVersion.V10_1_0_0))
            {
                skinPartition = r.ReadPtr<NiSkinPartition>();
            }
            if (r.Version >= NiFileVersion.V4_2_1_0)
            {
                hasVertexWeights = r.ReadByte();
            }
            boneList = new SkinData[numBones];
            for (int i = 0; i < numBones; i++)
            {
                var bone = new SkinData();
                bone.Read(r, hasVertexWeights);
                boneList[i] = bone;
            }
        }
    }
    public class NiSkinInstance : NiObject
    {
        public NiPtr<NiSkinData> data; //Skinning data reference.
        public NiPtr<NiSkinPartition> skinPartition; //Refers to a NiSkinPartition objects, which partitions the mesh such that every vertex is only influenced by a limited number of bones.
        public NiPtr<NiNode> skeletonRoot; //Armature root node.
        public uint numBones; //The number of node bones referenced as influences.
        public NiPtr<NiNode>[] bones; //List of all armature bones.

        public override void Read(NifReader r)
        {
            base.Read(r);
            data = r.ReadPtr<NiSkinData>();
            if (r.Version >= NiFileVersion.V10_1_0_101)
            {
                skinPartition = r.ReadPtr<NiSkinPartition>();
            }
            skeletonRoot = r.ReadPtr<NiNode>();//RAW PTR?
            numBones = r.ReadUInt32();
            bones = r.ReadPtrArr<NiNode>(numBones);//RAW PTRS?
        }
    }

    public class NiProperty : NiObjectNET
    { }
    public class NiMaterialProperty : NiProperty
    {
        public ushort flags; //Property flags.
        public Vector3 ambientColor; //How much the material reflects ambient light.
        public Vector3 diffuseColor; //How much the material reflects diffuse light.
        public Vector3 specularColor; //How much light the material reflects in a specular manner.
        public Vector3 emissiveColor; //How much light the material emits.
        public float glossiness; //The material's glossiness.
        public float alpha; //The material transparency (1=non-transparant). Refer to a NiAlphaProperty object in this material's parent NiTriShape object, when alpha is not 1.
        public float emitMulti; //Unknown

        public override void Read(NifReader r)
        {
            base.Read(r);
            if ((r.Version >= NiFileVersion.V3_0) && (r.Version <= NiFileVersion.V10_0_1_2))
            {
                flags = r.ReadUInt16();
            }
            if (!((r.Version == NiFileVersion.V20_2_0_7) && (r.UserVersion >= 11) && (r.UserVersion2 > 21)))
            {
                ambientColor = r.ReadVector3();
                diffuseColor = r.ReadVector3();
            }
            specularColor = r.ReadVector3();
            emissiveColor = r.ReadVector3();
            glossiness = r.ReadSingle();
            alpha = r.ReadSingle();
            if ((r.Version == NiFileVersion.V20_2_0_7) && (r.UserVersion >= 11) && (r.UserVersion2 > 21))
            {
                emitMulti = r.ReadSingle();
            }
        }
    }
    public class NiTexturingProperty : NiProperty
    {
        public ushort flags; //Property flags.
        public ApplyMode applyMode; //Determines how the texture will be applied.  Seems to have special functions in Oblivion.
        public uint textureCount; //Number of textures. Always 7 in versions < 20.0.0.4. Can also be 8 in >= 20.0.0.4.
        public bool hasBaseTexture; //Do we have a base texture?
        public TexDesc baseTexture; //The base texture.
        public bool hasDarkTexture; //Do we have a dark texture?
        public TexDesc darkTexture; //The dark texture.
        public bool hasDetailTexture; //Do we have a detail texture?
        public TexDesc detailTexture; //The detail texture.
        public bool hasGlossTexture; //Do we have a gloss texture?
        public TexDesc glossTexture; //The gloss texture.
        public bool hasGlowTexture; //Do we have a glow texture?
        public TexDesc glowTexture; //The glowing texture.
        public bool hasBumpMapTexture; //Do we have a bump map texture?
        public TexDesc bumpMapTexture; //The bump map texture.
        public float bumpMapLumaScale; //Unknown.
        public float bumpMapLumaOffset; //Unknown.
        public Vector4 bumpMapMatrix; //Unknown.
        public bool hasNormalTexture; //Do we have a normal texture?  (Noraml guess based on file suffix in sample files)
        public TexDesc normalTexture; //Normal texture.
        public bool hasUnknown2Texture; //Do we have a unknown texture 2?
        public TexDesc unknown2Texture; //Unknown texture 2.
        public float unknown2Float; //Unknown.
        public bool hasDecal0Texture; //Do we have a decal 0 texture?
        public TexDesc decal0Texture; //The decal texture.
        public bool hasDecal1Texture; //Do we have a decal 1 texture?
        public TexDesc decal1Texture; //Another decal texture.
        public bool hasDecal2Texture; //Do we have a decal 2 texture?
        public TexDesc decal2Texture; //Another decal texture.
        public bool hasDecal3Texture; //Do we have a decal 3 texture?
        public TexDesc decal3Texture; //Another decal texture. Who knows the limit.
        public uint numShaderTextures; //Number of Shader textures that follow.
        public ShaderTexDesc[] shaderTextures; //Shader textures.

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version <= NiFileVersion.V10_0_1_2)
            {
                flags = r.ReadUInt16();
            }
            if (r.Version >= NiFileVersion.V20_1_0_3)
            {
                flags = r.ReadUInt16();
            }
            if (r.Version <= NiFileVersion.V20_0_0_5)
            {
                applyMode = (ApplyMode)r.ReadUInt32();
            }
            textureCount = r.ReadUInt32();
            hasBaseTexture = r.ReadBoolNi();
            if (hasBaseTexture)
            {
                baseTexture = r.ReadNif<TexDesc>();
            }
            hasDarkTexture = r.ReadBoolNi();
            if (hasDarkTexture)
            {
                darkTexture = r.ReadNif<TexDesc>();
            }
            hasDetailTexture = r.ReadBoolNi();
            if (hasDetailTexture)
            {
                detailTexture = r.ReadNif<TexDesc>();
            }
            hasGlossTexture = r.ReadBoolNi();
            if (hasGlossTexture)
            {
                glossTexture = r.ReadNif<TexDesc>();
            }
            hasGlowTexture = r.ReadBoolNi();
            if (hasGlowTexture)
            {
                glowTexture = r.ReadNif<TexDesc>();
            }
            hasBumpMapTexture = r.ReadBoolNi();
            if (hasBumpMapTexture)
            {
                bumpMapTexture = r.ReadNif<TexDesc>();
                bumpMapLumaScale = r.ReadSingle();
                bumpMapLumaOffset = r.ReadSingle();
                bumpMapMatrix = r.ReadVector4();
            }
            if (r.Version >= NiFileVersion.V20_2_0_7)
            {
                hasNormalTexture = r.ReadBoolNi();
                if (hasNormalTexture)
                {
                    normalTexture = r.ReadNif<TexDesc>();
                }
                hasUnknown2Texture = r.ReadBoolNi();
                if (hasUnknown2Texture)
                {
                    unknown2Texture = r.ReadNif<TexDesc>();
                }
            }
            if (hasUnknown2Texture)
            {
                unknown2Float = r.ReadSingle();
            }
            hasDecal0Texture = r.ReadBoolNi();
            if (hasDecal0Texture)
            {
                decal0Texture = r.ReadNif<TexDesc>();
            }
            if (r.Version <= NiFileVersion.V20_1_0_3)
            {
                if (textureCount >= 8)
                {
                    hasDecal1Texture = r.ReadBoolNi();
                }
            }
            if (r.Version >= NiFileVersion.V20_2_0_7)
            {
                if (textureCount >= 10)
                {
                    hasDecal1Texture = r.ReadBoolNi();
                }
            }
            if (hasDecal1Texture)
            {
                decal1Texture = r.ReadNif<TexDesc>();
            }
            if (r.Version <= NiFileVersion.V20_1_0_3)
            {
                if (textureCount >= 9)
                {
                    hasDecal2Texture = r.ReadBoolNi();
                }
            }
            if (r.Version >= NiFileVersion.V20_2_0_7)
            {
                if (textureCount >= 11)
                {
                    hasDecal2Texture = r.ReadBoolNi();
                }
            }
            if (hasDecal2Texture)
            {
                decal2Texture = r.ReadNif<TexDesc>();
            }
            if (r.Version <= NiFileVersion.V20_1_0_3)
            {
                if (textureCount >= 10)
                {
                    hasDecal3Texture = r.ReadBoolNi();
                }
            }
            if (r.Version >= NiFileVersion.V20_2_0_7)
            {
                if (textureCount >= 12)
                {
                    hasDecal3Texture = r.ReadBoolNi();
                }
            }
            if (hasDecal3Texture)
            {
                decal3Texture = r.ReadNif<TexDesc>();
            }
            if (r.Version >= NiFileVersion.V10_0_1_0)
            {
                numShaderTextures = r.ReadUInt32();
                shaderTextures = r.ReadNifArray<ShaderTexDesc>(numShaderTextures);
            }

        }
    }
    public class NiVertexColorProperty : NiProperty
    {
        /*!
         * Property of vertex colors. This object is referred to by the root object of the
         * NIF file whenever some NiTriShapeData object has vertex colors with non-default
         * settings; if not present, vertex colors have vertex_mode=2 and lighting_mode=1.
         */
        public ushort flags; //Property flags. Appears to be unused until 20.1.0.3. Bits 0-2: Unknown, Bit 3: Lighting Mode?, Bits 4-5: Vertex Mode?
        public VertMode vertexMode; //Determines how vertex and material colors are mixed. related gl function: glColorMaterial In Flags from version 20.1.0.3 onwards.
        public LightMode lightingMode; //The light mode. In Flags from 20.1.0.3 on.

        public override void Read(NifReader r)
        {
            base.Read(r);
            flags = r.ReadUInt16();
            if (r.Version <= NiFileVersion.V20_0_0_5)
            {
                vertexMode = (VertMode)r.ReadUInt32();
                lightingMode = (LightMode)r.ReadUInt32();
            }

            if (r.Version > NiFileVersion.V20_0_0_5)
            {
                lightingMode = (LightMode)((flags >> 3) & 1);
                vertexMode = (VertMode)((flags >> 4) & 3);
            }
        }
    }
    public class NiAlphaProperty : NiProperty
    {
        /*!
         * Bit 0 : alpha blending enable
         *             Bits 1-4 : source blend mode
         *             Bits 5-8 : destination blend mode
         *             Bit 9 : alpha test enable
         *             Bit 10-12 : alpha test mode
         *             Bit 13 : no sorter flag ( disables triangle sorting )
         * 
         *             blend modes (glBlendFunc):
         *             0000 GL_ONE
         *             0001 GL_ZERO
         *             0010 GL_SRC_COLOR
         *             0011 GL_ONE_MINUS_SRC_COLOR
         *             0100 GL_DST_COLOR
         *             0101 GL_ONE_MINUS_DST_COLOR
         *             0110 GL_SRC_ALPHA
         *             0111 GL_ONE_MINUS_SRC_ALPHA
         *             1000 GL_DST_ALPHA
         *             1001 GL_ONE_MINUS_DST_ALPHA
         *             1010 GL_SRC_ALPHA_SATURATE
         * 
         *             test modes (glAlphaFunc):
         *             000 GL_ALWAYS
         *             001 GL_LESS
         *             010 GL_EQUAL
         *             011 GL_LEQUAL
         *             100 GL_GREATER
         *             101 GL_NOTEQUAL
         *             110 GL_GEQUAL
         *             111 GL_NEVER
         */
        public ushort flags;
        public byte threshold; //Threshold for alpha testing (see: glAlphaFunc)
        public ushort unknownShort1;
        public uint unknownInt2;

        public override void Read(NifReader r)
        {
            base.Read(r);
            flags = r.ReadUInt16();
            threshold = r.ReadByte();
            if (r.Version <= NiFileVersion.V2_3)
            {
                unknownShort1 = r.ReadUInt16();
                unknownInt2 = r.ReadUInt32();
            }
        }
    }
    public class NiStencilProperty : NiProperty
    {
        public ushort flags; //Property flags.
        public byte stencilEnabled; //Enables or disables the stencil test.
        public StencilCompareMode stencilFunction; //Selects the compare mode function (see: glStencilFunc).
        public uint stencilRef; //Unknown.  Default is 0.
        public uint stencilMask; //A bit mask. The default is 0xffffffff.
        public StencilAction failAction;
        public StencilAction zFailAction;
        public StencilAction passAction;
        public FaceDrawMode drawMode; //Used to enabled double sided faces. Default is 3 (DRAW_BOTH).

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version <= NiFileVersion.V10_0_1_2)
            {
                flags = r.ReadUInt16();
            }
            if (r.Version <= NiFileVersion.V20_0_0_5)
            {
                stencilEnabled = r.ReadByte();
                stencilFunction = (StencilCompareMode)r.ReadUInt32();
                stencilRef = r.ReadUInt32();
                stencilMask = r.ReadUInt32();
                failAction = (StencilAction)r.ReadUInt32();
                zFailAction = (StencilAction)r.ReadUInt32();
                passAction = (StencilAction)r.ReadUInt32();
                drawMode = (FaceDrawMode)r.ReadUInt32();
            }
            if (r.Version >= NiFileVersion.V20_1_0_3)
            {
                flags = r.ReadUInt16();
                stencilRef = r.ReadUInt32();
                stencilMask = r.ReadUInt32();
            }
        }
    }
    public class NiSpecularProperty : NiProperty
    {
        public ushort flags; // 1's Bit = Enable specular lighting on this shape.

        public override void Read(NifReader r)
        {
            base.Read(r);
            flags = r.ReadUInt16();
        }
    }
    public class NiZBufferProperty : NiProperty
    {
        public ushort flags; //Bit 0 enables the z test Bit 1 controls wether the Z buffer is read only (0) or read/write (1)
        public ZCompareMode function; //Z-Test function (see: glDepthFunc). In Flags from 20.1.0.3 on.

        public override void Read(NifReader r)
        {
            base.Read(r);
            flags = r.ReadUInt16();
            if ((r.Version >= NiFileVersion.V4_1_0_12) && (r.Version <= NiFileVersion.V20_0_0_5))
            {
                function = (ZCompareMode)r.ReadUInt32();
            }
        }
    }
    public class NiDitherProperty : NiProperty
    {
        public ushort flags; //1's Bit: Enable dithering

        public override void Read(NifReader r)
        {
            base.Read(r);
            flags = r.ReadUInt16();
        }
    }
    public class NiFogProperty : NiProperty
    {
        /*!
         * 1's bit: Enables Fog
         * 2's bit: Sets Fog Function to FOG_RANGE_SQ
         * 4's bit: Sets Fog Function to FOG_VERTEX_ALPHA
         * If 2's and 4's bit are not set, but fog is enabled, Fog function is FOG_Z_LINEAR.
         */
        public ushort flags;
        public float fogDepth; //The thickness of the fog?  Default is 1.0
        public Vector3 fogColor; //The color of the fog.

        public override void Read(NifReader r)
        {
            base.Read(r);
            flags = r.ReadUInt16();
            fogDepth = r.ReadSingle();
            fogColor = r.ReadVector3();
        }
    }
    public class NiWireframeProperty : NiProperty
    {
        public ushort flags; //Property flags. 0 - Wireframe Mode Disabled,  1 - Wireframe Mode Enabled

        public override void Read(NifReader r)
        {
            base.Read(r);
            flags = r.ReadUInt16();
        }
    }

    public enum ZCompareMode : uint
    {
        ZCOMP_ALWAYS = 0, /*!< Test will allways succeed. The Z Buffer value is ignored. */
        ZCOMP_LESS = 1, /*!< The test will only succeed if the pixel is nearer than the previous pixel. */
        ZCOMP_EQUAL = 2, /*!< Test will only succeed if the z value of the pixel to be drawn is equal to the value of the previous drawn pixel. */
        ZCOMP_LESS_EQUAL = 3, /*!< Test will succeed if the z value of the pixel to be drawn is smaller than or equal to the value in the Z Buffer. */
        ZCOMP_GREATER = 4, /*!< Opposite of TEST_LESS. */
        ZCOMP_NOT_EQUAL = 5, /*!< Test will succeed if the z value of the pixel to be drawn is NOT equal to the value of the previously drawn pixel. */
        ZCOMP_GREATER_EQUAL = 6, /*!< Opposite of TEST_LESS_EQUAL. */
        ZCOMP_NEVER = 7, /*!< Test will allways return false. Nothing is drawn at all. */
    }
    public enum StencilCompareMode : uint
    {
        TEST_NEVER = 0, /*!< Test will allways return false. Nothing is drawn at all. */
        TEST_LESS = 1, /*!< The test will only succeed if the pixel is nearer than the previous pixel. */
        TEST_EQUAL = 2, /*!< Test will only succeed if the z value of the pixel to be drawn is equal to the value of the previous drawn pixel. */
        TEST_LESS_EQUAL = 3, /*!< Test will succeed if the z value of the pixel to be drawn is smaller than or equal to the value in the Stencil Buffer. */
        TEST_GREATER = 4, /*!< Opposite of TEST_LESS. */
        TEST_NOT_EQUAL = 5, /*!< Test will succeed if the z value of the pixel to be drawn is NOT equal to the value of the previously drawn pixel. */
        TEST_GREATER_EQUAL = 6, /*!< Opposite of TEST_LESS_EQUAL. */
        TEST_ALWAYS = 7, /*!< Test will allways succeed. The Stencil Buffer value is ignored. */
    }
    public enum StencilAction : uint
    {
        ACTION_KEEP = 0, /*!< ACTION_KEEP */
        ACTION_ZERO = 1, /*!< ACTION_ZERO */
        ACTION_REPLACE = 2, /*!< ACTION_REPLACE */
        ACTION_INCREMENT = 3, /*!< ACTION_INCREMENT */
        ACTION_DECREMENT = 4, /*!< ACTION_DECREMENT */
        ACTION_INVERT = 5, /*!< ACTION_INVERT */
    }
    public enum FaceDrawMode : uint
    {
        DRAW_CCW_OR_BOTH = 0, /*!< use application defaults? */
        DRAW_CCW = 1, /*!< Draw counter clock wise faces, cull clock wise faces. This is the default for most (all?) Nif Games so far. */
        DRAW_CW = 2, /*!< Draw clock wise faces, cull counter clock wise faces. This will flip all the faces. */
        DRAW_BOTH = 3, /*!< Draw double sided faces. */
    }
    public enum VertMode : uint /*! An unsigned 32-bit integer, which describes how to apply vertex colors. */
    {
        VERT_MODE_SRC_IGNORE = 0, /*!< Source Ignore. */
        VERT_MODE_SRC_EMISSIVE = 1, /*!< Source Emissive. */
        VERT_MODE_SRC_AMB_DIF = 2, /*!< Source Ambient/Diffuse. (Default) */
    }
    public enum LightMode : uint /*! An unsigned 32-bit integer, describing how vertex colors influence lighting. */
    {
        LIGHT_MODE_EMISSIVE = 0, /*!< Emissive. */
        LIGHT_MODE_EMI_AMB_DIF = 1, /*!< Emissive + Ambient + Diffuse. (Default) */
    }
    public enum ApplyMode : uint //An unsigned 32-bit integer, describing the apply mode of a texture.
    {
        APPLY_REPLACE = 0, /*!< Replaces existing color */
        APPLY_DECAL = 1, /*!< For placing images on the object like stickers. */
        APPLY_MODULATE = 2, /*!< Modulates existing color. (Default) */
        APPLY_HILIGHT = 3, /*!< PS2 Only.  Function Unknown. */
        APPLY_HILIGHT2 = 4, /*!< Parallax Flag in some Oblivion meshes. */
    }
    public enum TexClampMode : uint
    {
        CLAMP_S_CLAMP_T = 0, /*!< Clamp in both directions. */
        CLAMP_S_WRAP_T = 1, /*!< Clamp in the S(U) direction but wrap in the T(V) direction. */
        WRAP_S_CLAMP_T = 2, /*!< Wrap in the S(U) direction but clamp in the T(V) direction. */
        WRAP_S_WRAP_T = 3, /*!< Wrap in both directions. */
    }
    public enum TexFilterMode : uint
    {
        FILTER_NEAREST = 0, /*!< Simply uses the nearest pixel.  Very grainy. */
        FILTER_BILERP = 1, /*!< Uses bilinear filtering. */
        FILTER_TRILERP = 2, /*!< Uses trilinear filtering. */
        FILTER_NEAREST_MIPNEAREST = 3, /*!< Uses the nearest pixel from the mipmap that is closest to the display size. */
        FILTER_NEAREST_MIPLERP = 4, /*!< Blends the two mipmaps closest to the display size linearly, and then uses the nearest pixel from the result. */
        FILTER_BILERP_MIPNEAREST = 5, /*!< Uses the closest mipmap to the display size and then uses bilinear filtering on the pixels. */
    }
    public enum TexType : uint
    {
        BASE_MAP = 0, /*!< The basic texture used by most meshes. */
        DARK_MAP = 1, /*!< Used to darken the model with false lighting. */
        DETAIL_MAP = 2, /*!< Combined with base map for added detail.  Usually tiled over the mesh many times for close-up view. */
        GLOSS_MAP = 3, /*!< Allows the specularity (glossyness) of an object to differ across its surface. */
        GLOW_MAP = 4, /*!< Creates a glowing effect.  Basically an incandescence map. */
        BUMP_MAP = 5, /*!< Used to make the object appear to have more detail than it really does. */
        NORMAL_MAP = 6, /*!< Used to make the object appear to have more detail than it really does. */
        UNKNOWN2_MAP = 7, /*!< Unknown map. */
        DECAL_0_MAP = 8, /*!< For placing images on the object like stickers. */
        DECAL_1_MAP = 9, /*!< For placing images on the object like stickers. */
        DECAL_2_MAP = 10, /*!< For placing images on the object like stickers. */
        DECAL_3_MAP = 11, /*!< For placing images on the object like stickers. */
    }
    public enum ImageType : uint //Determines how the raw image data is stored in NiRawImageData.
    {
        RGB = 1, /*!< Colors store red, blue, and green components. */
        RGBA = 2, /*!< Colors store red, blue, green, and alpha components. */
    }
    public enum PixelLayout : uint
    {
        PIX_LAY_PALETTISED = 0, /*!< Texture is in 8-bit paletized format. */
        PIX_LAY_HIGH_COLOR_16 = 1, /*!< Texture is in 16-bit high color format. */
        PIX_LAY_TRUE_COLOR_32 = 2, /*!< Texture is in 32-bit true color format. */
        PIX_LAY_COMPRESSED = 3, /*!< Texture is compressed. */
        PIX_LAY_BUMPMAP = 4, /*!< Texture is a grayscale bump map. */
        PIX_LAY_PALETTISED_4 = 5, /*!< Texture is in 4-bit paletized format. */
        PIX_LAY_DEFAULT = 6, /*!< Use default setting. */
    }
    public enum PixelFormat : uint //Specifies the pixel format used by the NiPixelData object to store a texture.
    {
        PX_FMT_RGB8 = 0, /*!< 24-bit color: uses 8 bit to store each red, blue, and green component. */
        PX_FMT_RGBA8 = 1, /*!< 32-bit color with alpha: uses 8 bits to store each red, blue, green, and alpha component. */
        PX_FMT_PAL8 = 2, /*!< 8-bit palette index: uses 8 bits to store an index into the palette stored in a NiPalette object. */
        PX_FMT_DXT1 = 4, /*!< DXT1 compressed texture. */
        PX_FMT_DXT5 = 5, /*!< DXT5 compressed texture. */
        PX_FMT_DXT5_ALT = 6, /*!< DXT5 compressed texture. It is not clear what the difference is with PX_FMT_DXT5. */
    }
    public enum MipMapFormat : uint
    {
        MIP_FMT_NO = 0, /*!< Texture does not use mip maps. */
        MIP_FMT_YES = 1, /*!< Texture uses mip maps. */
        MIP_FMT_DEFAULT = 2, /*!< Use default setting. */
    }
    public enum AlphaFormat : uint
    {
        ALPHA_NONE = 0, /*!< No alpha blending; the texture is fully opaque. */
        ALPHA_BINARY = 1, /*!< Texture is either fully transparent or fully opaque.  There are no partially transparent areas. */
        ALPHA_SMOOTH = 2, /*!< Full range of alpha values can be used from fully transparent to fully opaque including all partially transparent values in between. */
        ALPHA_DEFAULT = 3, /*!< Use default setting. */
    }
    public enum ChannelType : uint
    {
        CHNL_RED = 0, /*!< Red */
        CHNL_GREEN = 1, /*!< Green */
        CHNL_BLUE = 2, /*!< Blue */
        CHNL_ALPHA = 3, /*!< Alpha */
        CHNL_COMPRESSED = 4, /*!< Compressed */
        CHNL_INDEX = 16, /*!< Index */
        CHNL_EMPTY = 19, /*!< Empty */
    }
    public enum ChannelConvention : uint
    {
        CC_FIXED = 0, /*!< Fixed */
        CC_INDEX = 3, /*!< Palettized */
        CC_COMPRESSED = 4, /*!< Compressed */
        CC_EMPTY = 5, /*!< Empty */
    }
    public class ChannelData : INifReadable
    {
        public ChannelType type; //Channel Type
        public ChannelConvention convention; //Data Storage Convention
        public byte bitsPerChannel; //Bits per channel
        public byte unknownByte1; //Unknown

        public void Read(NifReader r)
        {
            type = (ChannelType)r.ReadUInt32();
            convention = (ChannelConvention)r.ReadUInt32();
            bitsPerChannel = r.ReadByte();
            unknownByte1 = r.ReadByte();
        }
    }
    public class MipMap : INifReadable
    {
        public uint width; //Width of the mipmap image.
        public uint height; //Height of the mipmap image.
        public uint offset; //Offset into the pixel data array where this mipmap starts.

        public void Read(NifReader r)
        {
            width = r.ReadUInt32();
            height = r.ReadUInt32();
            offset = r.ReadUInt32();
        }
    }
    public class TexDesc : INifReadable
    {
        public NiPtr<NiSourceTexture> source; //NiSourceTexture object index.
        public TexClampMode clampMode; //0=clamp S clamp T, 1=clamp S wrap T, 2=wrap S clamp T, 3=wrap S wrap T
        public TexFilterMode filterMode; //0=nearest, 1=bilinear, 2=trilinear, 3=..., 4=..., 5=...
        public ushort flags; //Texture mode flags; clamp and filter mode stored in upper byte with 0xYZ00 = clamp mode Y, filter mode Z.
        public short unknownShort; //Unknown, seems to always be 1
        public uint uvSet; //The texture coordinate set in NiGeometryData that this texture slot will use.
        public short ps2L; //PS2 only; from the Freedom Force docs, "L values can range from 0 to 3 and are used to specify how fast a texture gets blurry".
        public short ps2K; //PS2 only; from the Freedom Force docs, "The K value is used as an offset into the mipmap levels and can range from -2047 to 2047. Positive values push the mipmap towards being blurry and negative values make the mipmap sharper." -75 for most v4.0.0.2 meshes.
        public ushort unknown1; //Unknown, 0 or 0x0101?
        public bool hasTextureTransform; //Determines whether or not the texture's coordinates are transformed.
        public Vector2 translation; //The amount to translate the texture coordinates in each direction?
        public Vector2 tiling; //The number of times the texture is tiled in each direction?
        public float wRotation; //2D Rotation of texture image around third W axis after U and V.
        public uint transformType_; //The texture transform type?  Doesn't seem to do anything.
        public Vector2 centerOffset; //The offset from the origin?

        public void Read(NifReader r)
        {
            source = r.ReadPtr<NiSourceTexture>();
            if (r.Version <= NiFileVersion.V20_0_0_5)
            {
                clampMode = (TexClampMode)r.ReadUInt32();
                filterMode = (TexFilterMode)r.ReadUInt32();
            }
            if (r.Version >= NiFileVersion.V20_1_0_3)
            {
                flags = r.ReadUInt16();
            }
            if (r.Version >= NiFileVersion.V20_6_0_0)
            {
                unknownShort = r.ReadInt16();
            }
            if (r.Version <= NiFileVersion.V20_0_0_5)
            {
                uvSet = r.ReadUInt32();
            }
            if (r.Version <= NiFileVersion.V10_4_0_1)
            {
                ps2L = r.ReadInt16();
                ps2K = r.ReadInt16();
            }
            if (r.Version <= NiFileVersion.V4_1_0_12)
            {
                unknown1 = r.ReadUInt16();
            }
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                hasTextureTransform = r.ReadBoolNi();
                if (hasTextureTransform)
                {
                    translation = r.ReadVector2();
                    tiling = r.ReadVector2();
                    wRotation = r.ReadSingle();
                    transformType_ = r.ReadUInt32();
                    centerOffset = r.ReadVector2();
                }
            }
        }
    }
    public class ShaderTexDesc : INifReadable
    {
        public bool isUsed; //Is it used?
        public TexDesc textureData; //The texture data.
        public uint mapIndex; //Map Index

        public void Read(NifReader r)
        {
            isUsed = r.ReadBoolNi();
            if (isUsed)
            {
                textureData = r.ReadNif<TexDesc>();
                mapIndex = r.ReadUInt32();
            }
        }
    }
    public class ATextureRenderData : NiObject
    {
        public PixelFormat pixelFormat; //The format of the pixels in this internally stored image.
        public uint redMask; //0x000000ff (for 24bpp and 32bpp) or 0x00000000 (for 8bpp)
        public uint greenMask; //0x0000ff00 (for 24bpp and 32bpp) or 0x00000000 (for 8bpp)
        public uint blueMask; //0x00ff0000 (for 24bpp and 32bpp) or 0x00000000 (for 8bpp)
        public uint alphaMask; //0xff000000 (for 32bpp) or 0x00000000 (for 24bpp and 8bpp)
        public byte bitsPerPixel; //Bits per pixel, 0 (?), 8, 24 or 32.
        public byte[] unknown3Bytes; //Zero?
        public byte[] unknown8Bytes; //[96,8,130,0,0,65,0,0] if 24 bits per pixel, [129,8,130,32,0,65,12,0] if 32 bits per pixel, [34,0,0,0,0,0,0,0] if 8 bits per pixel, [4,0,0,0,0,0,0,0] if 0 (?) bits per pixel
        public uint unknownInt; //Seems to always be zero.
        public int unknownInt2; //Unknown.  Could be reference pointer.
        public uint unknownInt3; //Seems to always be zero.
        public byte flags; //Flags
        public uint unknownInt4; //Unkown. Often zero.
        public byte unknownByte1; //Unknown.
        public ChannelData[] channels; //Channel Data
        public NiPtr<NiPalette> palette; //Link to NiPalette, for 8-bit textures.
        public uint numMipmaps; //Number of mipmaps in the texture.
        public uint bytesPerPixel; //Bytes per pixel (Bits Per Pixel / 8).
        public MipMap[] mipmaps; //Mipmap descriptions (width, height, offset).

        public override void Read(NifReader r)
        {
            base.Read(r);
            pixelFormat = (PixelFormat)r.ReadUInt32();
            if (r.Version <= NiFileVersion.V10_2_0_0)
            {
                redMask = r.ReadUInt32();
                greenMask = r.ReadUInt32();
                blueMask = r.ReadUInt32();
                alphaMask = r.ReadUInt32();
                bitsPerPixel = r.ReadByte();
                unknown3Bytes = r.ReadBytes(3);
                unknown8Bytes = r.ReadBytes(8);
            }
            if ((r.Version >= NiFileVersion.V10_1_0_0) && (r.Version <= NiFileVersion.V10_2_0_0))
            {
                unknownInt = r.ReadUInt32();
            }
            if (r.Version >= NiFileVersion.V20_0_0_4)
            {
                bitsPerPixel = r.ReadByte();
                unknownInt2 = r.ReadInt32();
                unknownInt3 = r.ReadUInt32();
                flags = r.ReadByte();
                unknownInt4 = r.ReadUInt32();
            }
            if (r.Version >= NiFileVersion.V20_3_0_6)
            {
                unknownByte1 = r.ReadByte();
            }
            if (r.Version >= NiFileVersion.V20_0_0_4)
            {
                channels = r.ReadNifArray<ChannelData>(4);
            }
            palette = r.ReadPtr<NiPalette>();
            numMipmaps = r.ReadUInt32();
            bytesPerPixel = r.ReadUInt32();
            mipmaps = r.ReadNifArray<MipMap>(numMipmaps);
        }
    }
    public class NiPalette : NiObject
    {
        public byte unknownByte; //Unknown, Usually = 0.
        public uint numEntries; //The number of palette entries.  Always = 256
        public Colour[] palette; //The color palette.

        public override void Read(NifReader r)
        {
            base.Read(r);
            unknownByte = r.ReadByte();
            numEntries = r.ReadUInt32();
            palette = r.ReadColours(numEntries);
        }
    }
    public class NiTexture : NiObjectNET
    { }
    public class NiSourceTexture : NiTexture
    {
        public byte useExternal; //Is the texture external?
        public string fileName; //The external texture file name.
        public NiPtr<NiObject> unknownLink; //Unknown.
        public byte unknownByte2; //Unknown. Seems to be set if Pixel Data is present?
        public NiPtr<ATextureRenderData> pixelData; //Pixel data object index. NiPixelData or NiPersistentSrcTextureRendererData
        public PixelLayout pixelLayout; //Specifies the way the image will be stored.
        public MipMapFormat useMipmaps; //Specifies whether mip maps are used.
        public AlphaFormat alphaFormat; //Note: the NiTriShape linked to this object must have a NiAlphaProperty in its list of properties to enable material and/or texture transparency.
        public byte isStatic; //Is Static?
        public bool directRender; //Load direct to renderer
        public bool persistRenderData; //Render data is persistant

        public override void Read(NifReader r)
        {
            base.Read(r);
            useExternal = r.ReadByte();
            if (useExternal == 1)
            {
                fileName = r.ReadIndexString();
            }
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                if (useExternal == 1)
                {
                    unknownLink = r.ReadPtr<NiObject>();
                }
            }
            if (r.Version <= NiFileVersion.V10_0_1_0)
            {
                if (useExternal == 0)
                {
                    unknownByte2 = r.ReadByte();
                }
            }
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                if (useExternal == 0)
                {
                    fileName = r.ReadIndexString();
                }
            }
            if (useExternal == 0)
            {
                pixelData = r.ReadPtr<ATextureRenderData>();
            }
            pixelLayout = (PixelLayout)r.ReadUInt32();
            useMipmaps = (MipMapFormat)r.ReadUInt32();
            alphaFormat = (AlphaFormat)r.ReadUInt32();
            isStatic = r.ReadByte();
            if (r.Version >= NiFileVersion.V10_1_0_106)
            {
                directRender = r.ReadBoolNi();
            }
            if (r.Version >= NiFileVersion.V20_2_0_7)
            {
                persistRenderData = r.ReadBoolNi();
            }
        }
    }
    public class NiImage : NiObject
    {
        public byte useExternal; //0 if the texture is internal to the NIF file.
        public string fileName; //The filepath to the texture.
        public NiPtr<NiRawImageData> imageData; //Link to the internally stored image data.
        public uint unknownInt; //Unknown.  Often seems to be 7. Perhaps m_uiMipLevels?
        public float unknownFloat; //Unknown.  Perhaps fImageScale?

        public override void Read(NifReader r)
        {
            base.Read(r);
            useExternal = r.ReadByte();
            if (useExternal != 0)
            {
                fileName = r.ReadIndexString();
            }
            if (useExternal == 0)
            {
                imageData = r.ReadPtr<NiRawImageData>();
            }
            unknownInt = r.ReadUInt32();
            if (r.Version >= NiFileVersion.V3_1)
            {
                unknownFloat = r.ReadSingle();
            }
        }
    }
    public class NiRawImageData : NiObject
    {
        public uint width; //Image width
        public uint height; //Image height
        public ImageType imageType; //The format of the raw image data.
        public byte[] imageData; //Image pixel data.

        public override void Read(NifReader r)
        {
            base.Read(r);
            width = r.ReadUInt32();
            height = r.ReadUInt32();
            imageType = (ImageType)r.ReadUInt32();
            switch (imageType)
            {
                case ImageType.RGB:
                    imageData = r.ReadBytes((int)(width * height * 3));
                    break;
                case ImageType.RGBA:
                    imageData = r.ReadBytes((int)(width * height * 4));
                    break;
                default:
                    throw new Exception("Unknown ImageType " + imageType.ToString() + " found in NiRawImageData");
            }
        }
    }
    public class NiLightDimmerController : NiFloatInterpController { }
    public class NiLightRadiusController : NiFloatInterpController { }
    public class NiLightColorController : NiPoint3InterpController { }
    public class NiPointLight : NiLight
    {
        public float constantAttenuation;
        public float linearAttenuation;
        public float quadraticAttenuation;

        public override void Read(NifReader r)
        {
            base.Read(r);
            constantAttenuation = r.ReadSingle();
            linearAttenuation = r.ReadSingle();
            quadraticAttenuation = r.ReadSingle();
        }
    }
    public class NiTextureEffect : NiDynamicEffect
    {
        public Matrix3x3 modelProjectionMatrix;
        public Vector3 modelProjectionTranslation;
        public uint textureFiltering;
        public uint textureClamping;
        public uint textureType;
        public uint coordinateGenerationType;
        public NiPtr<NiSourceTexture> sourceTexture;
        public byte clippingPlane;
        public Vector3 unkVector;
        public float unkFloat;

        public override void Read(NifReader r)
        {
            base.Read(r);
            modelProjectionMatrix = r.ReadMatrix3x3();
            modelProjectionTranslation = r.ReadVector3();
            textureFiltering = r.ReadUInt32();
            textureClamping = r.ReadUInt32();
            textureType = r.ReadUInt32();
            coordinateGenerationType = r.ReadUInt32();
            sourceTexture = r.ReadPtr<NiSourceTexture>();
            clippingPlane = r.ReadByte();
            unkVector = r.ReadVector3();
            unkFloat = r.ReadSingle();
        }
    }
    public class NiSourceCubeMap : NiSourceTexture { }
    #endregion


    #region NiParticleSystem classes


    public class NiParticles : NiGeometry
    { }
    public class NiParticleSystem : NiParticles
    {
        public BSVertexDesc bsVertexDesc;
        public ushort bsFarBegin;
        public ushort bsFarEnd;
        public ushort bsNearBegin;
        public ushort bsNearEnd;
        public NiPtr<NiPSysData> bsData;
        public bool worldSpace; //If true, Particles are birthed into world space.  If false, Particles are birthed into object space.
        public uint numModifiers; //The number of modifier references.
        public NiPtr<NiPSysModifier>[] modifiers; //The list of particle modifiers.
        public BoundingBox boundingBox2;

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.UserVersion2 >= 83)//skyrim
            {
                if (r.UserVersion2 >= 100)//SSE
                {
                    bsVertexDesc = r.ReadUInt64();

                    if (r.UserVersion2 == 155)
                    {
                        boundingBox2.Minimum = r.ReadVector3();
                        boundingBox2.Maximum = r.ReadVector3();
                    }
                }
                bsFarBegin = r.ReadUInt16();
                bsFarEnd = r.ReadUInt16();
                bsNearBegin = r.ReadUInt16();
                bsNearEnd = r.ReadUInt16();
                if (r.UserVersion2 >= 100)
                {
                    bsData = r.ReadPtr<NiPSysData>();
                }
            }
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                worldSpace = r.ReadBoolNi();
                numModifiers = r.ReadUInt32();
                modifiers = r.ReadPtrArr<NiPSysModifier>(numModifiers);
            }
        }
    }
    public class NiMeshParticleSystem : NiParticleSystem
    { }

    public class NiParticlesData : NiGeometryData
    {
        public ushort numParticles; //The maximum number of particles (matches the number of vertices).
        public float particleRadius; //The particles' size.
        public bool hasRadii; //Is the particle size array present?
        public float[] radii; //The individual particel sizes.
        public ushort numActive; //The number of active particles at the time the system was saved. This is also the number of valid entries in the following arrays.
        public bool hasSizes; //Is the particle size array present?
        public float[] sizes; //The individual particel sizes.
        public bool hasRotations; //Is the particle rotation array present?
        public Vector4[] rotations; //The individual particle rotations.
        public byte unknownByte1; //Unknown, probably a boolean.
        public NiPtr<NiObject> unknownLink; //Unknown
        public bool hasRotationAngles; //Are the angles of rotation present?
        public float[] rotationAngles; //Angles of rotation
        public bool hasRotationAxes; //Are axes of rotation present?
        public Vector3[] rotationAxes; //Unknown
        public bool hasUvQuadrants; //if value is no, a single image rendered
        public byte numUvQuadrants; //2,4,8,16,32,64 are potential values. If "Has" was no then this should be 256, which represents a 16x16 framed image, which is invalid
        public Vector4[] uvQuadrants; //Unknown.
        public byte unknownByte2; //Unknown

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version <= NiFileVersion.V4_0_0_2)
            {
                numParticles = r.ReadUInt16();
            }
            if (r.Version <= NiFileVersion.V10_0_1_0)
            {
                particleRadius = r.ReadSingle();
            }
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                hasRadii = r.ReadBoolNi();
            }
            if ((r.Version >= NiFileVersion.V10_1_0_0) && ((!((r.Version >= NiFileVersion.V20_2_0_7) && (r.UserVersion >= 11)))))
            {
                if (hasRadii)
                {
                    radii = r.ReadFloats(numVertices);
                }
            }
            numActive = r.ReadUInt16();
            hasSizes = r.ReadBoolNi();
            if (!((r.Version >= NiFileVersion.V20_2_0_7) && (r.UserVersion >= 11)))
            {
                if (hasSizes)
                {
                    sizes = r.ReadFloats(numVertices);
                }
            }
            if (r.Version >= NiFileVersion.V10_0_1_0)
            {
                hasRotations = r.ReadBoolNi();
            }
            if ((r.Version >= NiFileVersion.V10_0_1_0) && ((!((r.Version >= NiFileVersion.V20_2_0_7) && (r.UserVersion >= 11)))))
            {
                if (hasRotations)
                {
                    rotations = r.ReadVector4s(numVertices);
                }
            }
            if ((r.Version >= NiFileVersion.V20_2_0_7) && (r.UserVersion >= 12))
            {
                unknownByte1 = r.ReadByte();
                unknownLink = r.ReadPtr<NiObject>();
            }
            if (r.Version >= NiFileVersion.V20_0_0_4)
            {
                hasRotationAngles = r.ReadBoolNi();
            }
            if (!((r.Version >= NiFileVersion.V20_2_0_7) && (r.UserVersion >= 11)))
            {
                if (hasRotationAngles)
                {
                    rotationAngles = r.ReadFloats(numVertices);
                }
            }
            if (r.Version >= NiFileVersion.V20_0_0_4)
            {
                hasRotationAxes = r.ReadBoolNi();
            }
            if ((r.Version >= NiFileVersion.V20_0_0_4) && ((!((r.Version >= NiFileVersion.V20_2_0_7) && (r.UserVersion >= 11)))))
            {
                if (hasRotationAxes)
                {
                    rotationAxes = r.ReadVector3s(numVertices);
                }
            }
            if ((r.Version >= NiFileVersion.V20_2_0_7) && (r.UserVersion == 11))
            {
                hasUvQuadrants = r.ReadBoolNi();
                numUvQuadrants = r.ReadByte();
                if (hasUvQuadrants)
                {
                    uvQuadrants = r.ReadVector4s(numUvQuadrants);
                }
            }
            if ((r.Version == NiFileVersion.V20_2_0_7) && (r.UserVersion >= 11))
            {
                unknownByte2 = r.ReadByte();
            }
        }
    }
    public class NiRotatingParticlesData : NiParticlesData
    {
        public bool hasRotations2; //Is the particle rotation array present?
        public Vector4[] rotations2; //The individual particle rotations.

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version <= NiFileVersion.V4_2_2_0)
            {
                hasRotations2 = r.ReadBoolNi();
                if (hasRotations2)
                {
                    rotations2 = r.ReadVector4s(numVertices);
                }
            }
        }
    }
    public class NiPSysData : NiRotatingParticlesData
    {
        public ParticleDesc[] particleDescriptions;
        public bool hasUnknownFloats3;
        public float[] unknownFloats3;
        public ushort unknownShort1;
        public ushort unknownShort2;
        public bool hasSubtextureOffsetUvs; //Boolean for Num Subtexture Offset UVs
        public uint numSubtextureOffsetUvs; //How many quads to use in BSPSysSubTexModifier for texture atlasing
        public float aspectRatio; //Sets aspect ratio for Subtexture Offset UV quads
        public Vector4[] subtextureOffsetUvs; //Defines UV offsets
        public uint unknownInt4;
        public uint unknownInt5;
        public uint unknownInt6;
        public ushort unknownShort3;
        public byte unknownByte4;
        public Vector3 unknownVector;

        public override void Read(NifReader r)
        {
            if ((r.Version >= NiFileVersion.V20_2_0_7) && (r.UserVersion >= 11))
            { }
            base.Read(r);
            if (!((r.Version >= NiFileVersion.V20_2_0_7) && (r.UserVersion >= 11)))
            {
                particleDescriptions = r.ReadNifArray<ParticleDesc>(numVertices);
            }
            if ((r.Version >= NiFileVersion.V20_0_0_4) && (!((r.Version >= NiFileVersion.V20_2_0_7) && (r.UserVersion >= 11))))
            {
                hasUnknownFloats3 = r.ReadBoolNi();
                if (hasUnknownFloats3)
                {
                    unknownFloats3 = r.ReadFloats(numVertices);
                }
            }
            if (!((r.Version >= NiFileVersion.V20_2_0_7) && (r.UserVersion == 11)))
            {
                unknownShort1 = r.ReadUInt16();
                unknownShort2 = r.ReadUInt16();
            }
            if ((r.Version >= NiFileVersion.V20_2_0_7) && (r.UserVersion >= 12))
            {
                hasSubtextureOffsetUvs = r.ReadBoolNi();
                numSubtextureOffsetUvs = r.ReadUInt32();
                aspectRatio = r.ReadSingle();
                if (hasSubtextureOffsetUvs)
                {
                    subtextureOffsetUvs = r.ReadVector4s(numSubtextureOffsetUvs);
                }
                unknownInt4 = r.ReadUInt32();
                unknownInt5 = r.ReadUInt32();
                unknownInt6 = r.ReadUInt32();
                unknownShort3 = r.ReadUInt16();

                if (r.UserVersion2 == 155)
                {
                    unknownVector = r.ReadVector3();
                }

                unknownByte4 = r.ReadByte();
            }
        }
    }
    public class NiMeshPSysData : NiPSysData
    {
        public uint unknownInt2; //Unknown. Possible vertex count but probably not.
        public byte unknownByte3; //Unknown. 0?
        public uint numUnknownInts1;
        public uint[] unknownInts1;
        public NiPtr<NiNode> unknownNode;

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version >= NiFileVersion.V10_2_0_0)
            {
                unknownInt2 = r.ReadUInt32();
                unknownByte3 = r.ReadByte();
                numUnknownInts1 = r.ReadUInt32();
                unknownInts1 = r.ReadUints(numUnknownInts1);
            }
            unknownNode = r.ReadPtr<NiNode>();
        }
    }

    public class NiPSysModifier : NiObject
    {
        public string name; //The object name.
        public uint order; //Modifier ID in the particle modifier chain (always a multiple of 1000)?
        public NiPtr<NiParticleSystem> target; //IS PTR###  NiParticleSystem parent of this modifier.
        public bool active; //Whether the modifier is currently in effect?  Usually true.

        public override void Read(NifReader r)
        {
            base.Read(r);
            name = r.ReadIndexString();
            order = r.ReadUInt32();
            target = r.ReadPtr<NiParticleSystem>();
            active = r.ReadBoolNi();
        }

        public override string ToString()
        {
            return GetType().Name + " : " + (name ?? "(no name)");
        }
    }
    public class NiPSysEmitter : NiPSysModifier
    {
        public float speed; //Speed / Inertia of particle movement.
        public float speedVariation; //Adds an amount of randomness to Speed.
        public float declination; //Declination / First axis.
        public float declinationVariation; //Declination randomness / First axis.
        public float planarAngle; //Planar Angle / Second axis.
        public float planarAngleVariation; //Planar Angle randomness / Second axis .
        public Vector4 initialColor; //Defines color of a birthed particle.
        public float initialRadius; //Size of a birthed particle.
        public float radiusVariation; //Particle Radius randomness.
        public float lifeSpan; //Duration until a particle dies.
        public float lifeSpanVariation; //Adds randomness to Life Span.

        public override void Read(NifReader r)
        {
            base.Read(r);
            speed = r.ReadSingle();
            speedVariation = r.ReadSingle();
            declination = r.ReadSingle();
            declinationVariation = r.ReadSingle();
            planarAngle = r.ReadSingle();
            planarAngleVariation = r.ReadSingle();
            initialColor = r.ReadVector4();
            initialRadius = r.ReadSingle();
            if (r.Version >= NiFileVersion.V10_4_0_1)
            {
                radiusVariation = r.ReadSingle();
            }
            lifeSpan = r.ReadSingle();
            lifeSpanVariation = r.ReadSingle();
        }
    }
    public class NiPSysVolumeEmitter : NiPSysEmitter
    {
        public NiPtr<NiNode> emitterObject; //IS PTR###  Node parent of this modifier?

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                emitterObject = r.ReadPtr<NiNode>();
            }
        }
    }
    public class NiPSysBoxEmitter : NiPSysVolumeEmitter
    {
        public Vector3 size;

        public override void Read(NifReader r)
        {
            base.Read(r);
            size = r.ReadVector3();
        }
    }
    public class NiPSysMeshEmitter : NiPSysEmitter
    {
        public uint numEmitterMeshes; //The number of references to emitter meshes that follow.
        public NiPtr<NiAVObject>[] emitterMeshes; //Links to meshes used for emitting.
        public VelocityType initialVelocityType; //The way the particles get their initial direction and speed.
        public EmitFrom emissionType; //The parts of the mesh that the particles emit from.
        public Vector3 emissionAxis; //The emission axis.

        public override void Read(NifReader r)
        {
            base.Read(r);
            numEmitterMeshes = r.ReadUInt32();
            emitterMeshes = r.ReadPtrArr<NiAVObject>(numEmitterMeshes);
            initialVelocityType = (VelocityType)r.ReadUInt32();
            emissionType = (EmitFrom)r.ReadUInt32();
            emissionAxis = r.ReadVector3();
        }
    }
    public class NiPSysSphereEmitter : NiPSysVolumeEmitter
    {
        public float radius;

        public override void Read(NifReader r)
        {
            base.Read(r);
            radius = r.ReadSingle();
        }
    }
    public class NiPSysCylinderEmitter : NiPSysVolumeEmitter
    {
        public float radius;
        public float height;

        public override void Read(NifReader r)
        {
            base.Read(r);
            radius = r.ReadSingle();
            height = r.ReadSingle();
        }
    }

    public class NiPSysModifierCtlr : NiSingleInterpController
    {
        public string modifierName; //Refers to modifier object by its name?

        public override void Read(NifReader r)
        {
            base.Read(r);
            modifierName = r.ReadIndexString();
        }
    }
    public class NiPSysEmitterCtlr : NiPSysModifierCtlr
    {
        public NiPtr<NiPSysEmitterCtlrData> data; //This controller's data
        public NiPtr<NiInterpolator> visibilityInterpolator; //Links to a bool interpolator. Controls emitter's visibility status?

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version <= NiFileVersion.V10_1_0_103)  //.V10_1_0_0)
            {
                data = r.ReadPtr<NiPSysEmitterCtlrData>();
            }
            if (r.Version >= NiFileVersion.V10_1_0_104) //.V10_2_0_0)
            {
                visibilityInterpolator = r.ReadPtr<NiInterpolator>();
            }
        }
    }
    public class NiPSysEmitterCtlrData : NiObject
    {
        public KeyGroup<float> floatKeys_;
        public uint numVisibilityKeys_;
        public Key<byte>[] visibilityKeys_;

        public override void Read(NifReader r)
        {
            base.Read(r);
            floatKeys_ = new KeyGroup<float>(r, rdr => rdr.ReadByte());
            numVisibilityKeys_ = r.ReadUInt32();
            visibilityKeys_ = new Key<byte>[numVisibilityKeys_];
            for (int i = 0; i < numVisibilityKeys_; i++)
            {
                visibilityKeys_[i] = new Key<byte>(r, rdr => rdr.ReadByte(), KeyType.LINEAR_KEY);
            }
        }
    }
    public class NiPSysUpdateCtlr : NiTimeController
    { }
    public class NiPSysModifierBoolCtlr : NiPSysModifierCtlr
    { }
    public class NiPSysModifierActiveCtlr : NiPSysModifierBoolCtlr
    {
        public NiPtr<NiVisData> data;

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version <= NiFileVersion.V10_1_0_0)
            {
                data = r.ReadPtr<NiVisData>();
            }
        }
    }
    public class NiPSysModifierFloatCtlr : NiPSysModifierCtlr
    {
        public NiPtr<NiFloatData> data;

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version <= NiFileVersion.V10_1_0_0)
            {
                data = r.ReadPtr<NiFloatData>();
            }
        }
    }
    public class NiPSysInitialRotSpeedVarCtlr : NiPSysModifierFloatCtlr
    { }
    public class NiPSysEmitterLifeSpanCtlr : NiPSysModifierFloatCtlr
    { }
    public class NiPSysEmitterInitialRadiusCtlr : NiPSysModifierFloatCtlr
    { }
    public class NiPSysEmitterSpeedCtlr : NiPSysModifierFloatCtlr
    { }
    public class NiPSysEmitterDeclinationVarCtlr : NiPSysModifierFloatCtlr
    { }
    public class NiPSysEmitterDeclinationCtlr : NiPSysModifierFloatCtlr
    { }
    public class NiPSysEmitterPlanarAngleCtlr : NiPSysModifierFloatCtlr
    { }
    public class NiPSysGravityStrengthCtlr : NiPSysModifierFloatCtlr
    { }
    public class NiPSysInitialRotSpeedCtlr : NiPSysModifierFloatCtlr
    { }
    public class NiPSysResetOnLoopCtlr : NiTimeController
    { }

    public class NiPSysSpawnModifier : NiPSysModifier
    {
        public ushort numSpawnGenerations;
        public float percentageSpawned;
        public ushort minNumToSpawn;
        public ushort maxNumToSpawn;
        public float spawnSpeedChaos;
        public float spawnDirChaos;
        public float lifeSpan;
        public float lifeSpanVariation;
        public int unknownInt;

        public override void Read(NifReader r)
        {
            base.Read(r);
            numSpawnGenerations = r.ReadUInt16();
            percentageSpawned = r.ReadSingle();
            minNumToSpawn = r.ReadUInt16();
            maxNumToSpawn = r.ReadUInt16();
            spawnSpeedChaos = r.ReadSingle();
            spawnDirChaos = r.ReadSingle();
            lifeSpan = r.ReadSingle();
            lifeSpanVariation = r.ReadSingle();
            if ((r.Version >= NiFileVersion.V10_4_0_1) && (r.Version <= NiFileVersion.V10_4_0_1))
            {
                unknownInt = r.ReadInt32();
            }
        }
    }
    public class NiPSysAgeDeathModifier : NiPSysModifier
    {
        public bool spawnOnDeath; //Unknown.
        public NiPtr<NiPSysSpawnModifier> spawnModifier; //Link to NiPSysSpawnModifier object?

        public override void Read(NifReader r)
        {
            base.Read(r);
            spawnOnDeath = r.ReadBoolNi();
            spawnModifier = r.ReadPtr<NiPSysSpawnModifier>();
        }
    }
    public class NiPSysGrowFadeModifier : NiPSysModifier
    {
        public float growTime; //Time in seconds to fade in.
        public ushort growGeneration;
        public float fadeTime; //Time in seconds to fade out.
        public ushort fadeGeneration;
        public float baseScale;

        public override void Read(NifReader r)
        {
            base.Read(r);
            growTime = r.ReadSingle();
            growGeneration = r.ReadUInt16();
            fadeTime = r.ReadSingle();
            fadeGeneration = r.ReadUInt16();
            if ((r.Version >= NiFileVersion.V20_2_0_7) && (r.UserVersion == 11))
            {
                baseScale = r.ReadSingle();
            }
        }
    }
    public class NiPSysRotationModifier : NiPSysModifier
    {
        public float initialRotationSpeed; //The initial speed of rotation.
        public float initialRotationSpeedVariation; //Adds a ranged randomness to rotation speed.
        public float initialRotationAngle; //Sets the intial angle for particles to be birthed in.
        public float initialRotationAngleVariation; //Adds a random range to Initial angle.
        public bool randomRotSpeedSign;
        public bool randomInitialAxis;
        public Vector3 initialAxis;

        public Vector4 unknownVector;
        public byte unknownByte;

        public override void Read(NifReader r)
        {
            base.Read(r);
            initialRotationSpeed = r.ReadSingle();
            if (r.Version >= NiFileVersion.V20_0_0_4)
            {
                initialRotationSpeedVariation = r.ReadSingle();

                if (r.UserVersion2 == 155)
                {
                    unknownVector = r.ReadVector4();
                    unknownByte = r.ReadByte();
                }

                initialRotationAngle = r.ReadSingle();
                initialRotationAngleVariation = r.ReadSingle();
                randomRotSpeedSign = r.ReadBoolNi();
            }
            randomInitialAxis = r.ReadBoolNi();
            initialAxis = r.ReadVector3();
        }
    }
    public class NiPSysPositionModifier : NiPSysModifier
    { }
    public class NiPSysBoundUpdateModifier : NiPSysModifier
    {
        public ushort updateSkip;

        public override void Read(NifReader r)
        {
            base.Read(r);
            updateSkip = r.ReadUInt16();
        }
    }
    public class NiPSysDragModifier : NiPSysModifier
    {
        public NiPtr<NiObject> parent; //IS PTR### //Parent reference.
        public Vector3 dragAxis; //The drag axis.
        public float percentage; //Drag percentage.
        public float range; //The range.
        public float rangeFalloff; //The range falloff.

        public override void Read(NifReader r)
        {
            base.Read(r);
            parent = r.ReadPtr<NiObject>();
            dragAxis = r.ReadVector3();
            percentage = r.ReadSingle();
            range = r.ReadSingle();
            rangeFalloff = r.ReadSingle();
        }
    }
    public class NiPSysBombModifier : NiPSysModifier //Particle modifier that uses a NiNode to use as a "Bomb Object" to alter the path of particles.
    {
        public NiPtr<NiNode> bombObject; //IS PTR### //Link to a NiNode for bomb to function.
        public Vector3 bombAxis; //Orientation of bomb object.
        public float decay; //Falloff rate of the bomb object.
        public float deltaV; //DeltaV /  Strength?
        public DecayType decayType; //Decay type
        public SymmetryType symmetryType; //Shape/symmetry of the bomb object.

        public override void Read(NifReader r)
        {
            base.Read(r);
            bombObject = r.ReadPtr<NiNode>();
            bombAxis = r.ReadVector3();
            decay = r.ReadSingle();
            deltaV = r.ReadSingle();
            decayType = (DecayType)r.ReadUInt32();
            symmetryType = (SymmetryType)r.ReadUInt32();
        }
    }
    public class NiPSysColorModifier : NiPSysModifier
    {
        public NiPtr<NiColorData> data;

        public override void Read(NifReader r)
        {
            base.Read(r);
            data = r.ReadPtr<NiColorData>();
        }
    }
    public class NiPSysGravityModifier : NiPSysModifier
    {
        public NiPtr<NiNode> gravityObject; //IS PTR### //Refers to a NiNode for gravity location.
        public Vector3 gravityAxis; //Orientation of gravity.
        public float decay; //Falloff range.
        public float strength; //The strength of gravity.
        public ForceType forceType; //Planar or Spherical type
        public float turbulence; //Adds a degree of randomness.
        public float turbulenceScale; //Range for turbulence.
        public byte unknownByte; //Unknown

        public override void Read(NifReader r)
        {
            base.Read(r);
            gravityObject = r.ReadPtr<NiNode>();
            gravityAxis = r.ReadVector3();
            decay = r.ReadSingle();
            strength = r.ReadSingle();
            forceType = (ForceType)r.ReadUInt32();
            turbulence = r.ReadSingle();
            turbulenceScale = r.ReadSingle();
            if ((r.Version >= NiFileVersion.V20_2_0_7) && ((r.UserVersion >= 11)))
            {
                unknownByte = r.ReadByte();
            }
        }
    }
    public class NiPSysMeshUpdateModifier : NiPSysModifier
    {
        public uint numMeshes; //The number of object references that follow.
        public NiPtr<NiAVObject>[] meshes; //Group of target NiNodes or NiTriShapes?

        public override void Read(NifReader r)
        {
            base.Read(r);
            numMeshes = r.ReadUInt32();
            meshes = r.ReadPtrArr<NiAVObject>(numMeshes);
        }
    }
    public class NiPSysColliderManager : NiPSysModifier
    {
        public NiPtr<NiPSysCollider> collider; //Link to a NiPSysPlanarCollider or NiPSysSphericalCollider.

        public override void Read(NifReader r)
        {
            base.Read(r);
            collider = r.ReadPtr<NiPSysCollider>();
        }
    }

    public class NiPSysCollider : NiObject
    {
        public float bounce; //Defines amount of bounce the collider object has.
        public bool spawnOnCollide; //Unknown.
        public bool dieOnCollide; //Kill particles on impact if set to yes.
        public NiPtr<NiPSysSpawnModifier> spawnModifier; //Link to NiPSysSpawnModifier object?
        public NiPtr<NiObject> parent; //IS PTR### //Link to parent.
        public NiPtr<NiObject> nextCollider; //The next collider.
        public NiPtr<NiNode> colliderObject; //IS PTR### //Links to a NiNode that will define where in object space the collider is located/oriented.

        public override void Read(NifReader r)
        {
            base.Read(r);
            bounce = r.ReadSingle();
            spawnOnCollide = r.ReadBoolNi();
            dieOnCollide = r.ReadBoolNi();
            spawnModifier = r.ReadPtr<NiPSysSpawnModifier>();
            parent = r.ReadPtr<NiObject>();
            nextCollider = r.ReadPtr<NiObject>();
            colliderObject = r.ReadPtr<NiNode>();
        }
    }
    public class NiPSysPlanarCollider : NiPSysCollider
    {
        public float width; //Defines the width of the plane.
        public float height; //Defines the height of the plane.
        public Vector3 xAxis; //Defines Orientation.
        public Vector3 yAxis; //Defines Orientation.

        public override void Read(NifReader r)
        {
            base.Read(r);
            width = r.ReadSingle();
            height = r.ReadSingle();
            xAxis = r.ReadVector3();
            yAxis = r.ReadVector3();
        }
    }
    public class NiPSysSphericalCollider : NiPSysCollider
    {
        public float radius;

        public override void Read(NifReader r)
        {
            base.Read(r);
            radius = r.ReadSingle();
        }
    }

    public class ParticleDesc : INifReadable
    {
        public Vector3 translation;
        public Vector3 unknownFloats1;
        public float unknownFloat1;
        public float unknownFloat2;
        public float unknownFloat3;
        public int unknownInt1;

        public void Read(NifReader r)
        {
            translation = r.ReadVector3();
            if (r.Version <= NiFileVersion.V10_4_0_1)
            {
                unknownFloats1 = r.ReadVector3();
            }
            unknownFloat1 = r.ReadSingle();
            unknownFloat2 = r.ReadSingle();
            unknownFloat3 = r.ReadSingle();
            unknownInt1 = r.ReadInt32();
        }
    }
    public enum VelocityType : uint //Controls the way the a particle mesh emitter determines the starting speed and direction of the particles that are emitted.
    {
        VELOCITY_USE_NORMALS = 0, /*!< Uses the normals of the meshes to determine staring velocity. */
        VELOCITY_USE_RANDOM = 1, /*!< Starts particles with a random velocity. */
        VELOCITY_USE_DIRECTION = 2, /*!< Uses the emission axis to determine initial particle direction? */
    }
    public enum EmitFrom : uint //Controls which parts of the mesh that the particles are emitted from.
    {
        EMIT_FROM_VERTICES = 0, /*!< Emit particles from the vertices of the mesh. */
        EMIT_FROM_FACE_CENTER = 1, /*!< Emit particles from the center of the faces of the mesh. */
        EMIT_FROM_EDGE_CENTER = 2, /*!< Emit particles from the center of the edges of the mesh. */
        EMIT_FROM_FACE_SURFACE = 3, /*!< Perhaps randomly emit particles from anywhere on the faces of the mesh? */
        EMIT_FROM_EDGE_SURFACE = 4, /*!< Perhaps randomly emit particles from anywhere on the edges of the mesh? */
    }
    public enum DecayType : uint //Determines decay function.  Used by NiPSysBombModifier.
    {
        DECAY_NONE = 0, /*!< No decay. */
        DECAY_LINEAR = 1, /*!< Linear decay. */
        DECAY_EXPONENTIAL = 2, /*!< Exponential decay. */
    }
    public enum SymmetryType : uint //Determines symetry type used by NiPSysBombModifier.
    {
        SPHERICAL_SYMMETRY = 0, /*!< Spherical Symmetry. */
        CYLINDRICAL_SYMMETRY = 1, /*!< Cylindrical Symmetry. */
        PLANAR_SYMMETRY = 2, /*!< Planar Symmetry. */
    }
    public enum ForceType : uint //The type of force?  May be more valid values. Used by NiPSysGravityModifier
    {
        FORCE_PLANAR = 0, /*!< FORCE_PLANAR */
        FORCE_SPHERICAL = 1, /*!< FORCE_SPHERICAL */
        FORCE_UNKNOWN = 2, /*!< FORCE_UNKNOWN */
    }

    public class NiPixelData : ATextureRenderData
    {
        public uint pixelsCount;
        public uint facesCount;

        public byte[,] pixelData;

        public override void Read(NifReader r)
        {
            base.Read(r);

            pixelsCount = r.ReadUInt32();
            facesCount = r.ReadUInt32();
            pixelData = new byte[facesCount, pixelsCount];

            for (int f = 0; f < facesCount; f++)
            {
                for (int p = 0; p < pixelsCount; p++)
                {
                    pixelData[f, p] = r.ReadByte();
                }
            }
        }
    }
    #endregion


    #region bhk (havok) classes

    public enum HavokMaterial : uint
    {
        HAV_MAT_STONE = 0, /*!< Stone */
        HAV_MAT_CLOTH = 1, /*!< Cloth */
        HAV_MAT_DIRT = 2, /*!< Dirt */
        HAV_MAT_GLASS = 3, /*!< Glass */
        HAV_MAT_GRASS = 4, /*!< Grass */
        HAV_MAT_METAL = 5, /*!< Metal */
        HAV_MAT_ORGANIC = 6, /*!< Organic */
        HAV_MAT_SKIN = 7, /*!< Skin */
        HAV_MAT_WATER = 8, /*!< Water */
        HAV_MAT_WOOD = 9, /*!< Wood */
        HAV_MAT_HEAVY_STONE = 10, /*!< Heavy Stone */
        HAV_MAT_HEAVY_METAL = 11, /*!< Heavy Metal */
        HAV_MAT_HEAVY_WOOD = 12, /*!< Heavy Wood */
        HAV_MAT_CHAIN = 13, /*!< Chain */
        HAV_MAT_SNOW = 14, /*!< Snow */
        HAV_MAT_STONE_STAIRS = 15, /*!< Stone Stairs */
        HAV_MAT_CLOTH_STAIRS = 16, /*!< Cloth Stairs */
        HAV_MAT_DIRT_STAIRS = 17, /*!< Dirt Stairs */
        HAV_MAT_GLASS_STAIRS = 18, /*!< Glass Stairs */
        HAV_MAT_GRASS_STAIRS = 19, /*!< Grass Stairs */
        HAV_MAT_METAL_STAIRS = 20, /*!< Metal Stairs */
        HAV_MAT_ORGANIC_STAIRS = 21, /*!< Organic Stairs */
        HAV_MAT_SKIN_STAIRS = 22, /*!< Skin Stairs */
        HAV_MAT_WATER_STAIRS = 23, /*!< Water Stairs */
        HAV_MAT_WOOD_STAIRS = 24, /*!< Wood Stairs */
        HAV_MAT_HEAVY_STONE_STAIRS = 25, /*!< Heavy Stone Stairs */
        HAV_MAT_HEAVY_METAL_STAIRS = 26, /*!< Heavy Metal Stairs */
        HAV_MAT_HEAVY_WOOD_STAIRS = 27, /*!< Heavy Wood Stairs */
        HAV_MAT_CHAIN_STAIRS = 28, /*!< Chain Stairs */
        HAV_MAT_SNOW_STAIRS = 29, /*!< Snow Stairs */
        HAV_MAT_ELEVATOR = 30, /*!< Elevator */
        HAV_MAT_RUBBER = 31, /*!< Rubber */
    }
    public enum SkyrimHavokMaterial : uint
    {
        SKY_HAV_MAT_LIGHT_WOOD = 365420259, /*!< Light Wood */
        SKY_HAV_MAT_BROKEN_STONE = 131151687, /*!< Broken Stone */
        SKY_HAV_MAT_SNOW = 398949039, /*!< Snow */
        SKY_HAV_MAT_GRAVEL = 428587608, /*!< Gravel */
        SKY_HAV_MAT_MATERIAL_CHAIN_METAL = 438912228, /*!< Material Chain Metal */
        SKY_HAV_MAT_WOOD = 500811281, /*!< Wood */
        SKY_HAV_MAT_SKIN = 591247106, /*!< Skin */
        SKY_HAV_MAT_BARREL = 732141076, /*!< Barrel */
        SKY_HAV_MAT_MATERIAL_CERAMIC_MEDIUM = 781661019, /*!< Material Ceramic Medium */
        SKY_HAV_MAT_MATERIAL_BASKET = 790784366, /*!< Material Basket */
        SKY_HAV_MAT_ICE = 873356572, /*!< Ice */
        SKY_HAV_MAT_STAIRS_STONE = 899511101, /*!< Stairs Stone */
        SKY_HAV_MAT_MATERIAL_BLADE_1HAND = 1060167844, /*!< Material Blade 1 Hand */
        SKY_HAV_MAT_WATER = 1024582599, /*!< Water */
        SKY_HAV_MAT_UNKNOWN_1028101969 = 1028101969, /*!< Unknown in Creation Kit v1.6.89.0. Found in actors\draugr\character assets\skeletons.nif. */
        SKY_HAV_MAT_MATERIAL_BOOK = 1264672850, /*!< Material Book */
        SKY_HAV_MAT_SOLID_METAL = 1288358971, /*!< Solid Metal */
        SKY_HAV_MAT_MATERIAL_AXE_1HAND = 1305674443, /*!< Material Axe 1Hand */
        SKY_HAV_MAT_UNKNOWN_1440721808 = 1440721808, /*!< Unknown in Creation Kit v1.6.89.0. Found in armor\draugr\draugrbootsfemale_go.nif or armor\amuletsandrings\amuletgnd.nif. */
        SKY_HAV_MAT_STAIRS_WOOD = 1461712277, /*!< Stairs Wood */
        SKY_HAV_MAT_MUD = 1486385281, /*!< Mud */
        SKY_HAV_MAT_STAIRS_SNOW = 1560365355, /*!< Stairs Snow */
        SKY_HAV_MAT_UNKNOWN_1574477864 = 1574477864, /*!< Unknown in Creation Kit v1.6.89.0. Found in actors\dragon\character assets\skeleton.nif. */
        SKY_HAV_MAT_UNKNOWN_1591009235 = 1591009235, /*!< Unknown in Creation Kit v1.6.89.0. Found in trap objects or clutter\displaycases\displaycaselgangled01.nif or actors\deer\character assets\skeleton.nif. */
        SKY_HAV_MAT_MATERIAL_BOWS_STAVES = 1607128641, /*!< Material Bows Staves */
        SKY_HAV_MAT_MATERIAL_WOOD_AS_STAIRS = 1803571212, /*!< Material Wood As Stairs */
        SKY_HAV_MAT_GRASS = 1848600814, /*!< Grass */
        SKY_HAV_MAT_MATERIAL_BOULDER_LARGE = 1885326971, /*!< Material Boulder Large */
        SKY_HAV_MAT_MATERIAL_STONE_AS_STAIRS = 1886078335, /*!< Material Stone As Stairs */
        SKY_HAV_MAT_MATERIAL_BLADE_2HAND = 2022742644, /*!< Material Blade 2Hand */
        SKY_HAV_MAT_MATERIAL_BOTTLE_SMALL = 2025794648, /*!< Material Bottle Small */
        SKY_HAV_MAT_SAND = 2168343821, /*!< Sand */
        SKY_HAV_MAT_HEAVY_METAL = 2229413539, /*!< Heavy Metal */
        SKY_HAV_MAT_DRAGON = 2518321175, /*!< Dragon */
        SKY_HAV_MAT_MATERIAL_BLADE_1HAND_SMALL = 2617944780, /*!< Material Blade 1Hand Small */
        SKY_HAV_MAT_MATERIAL_SKIN_SMALL = 2632367422, /*!< Material Skin Small */
        SKY_HAV_MAT_STAIRS_BROKEN_STONE = 2892392795, /*!< Stairs Broken Stone */
        SKY_HAV_MAT_MATERIAL_SKIN_LARGE = 2965929619, /*!< Material Skin Large */
        SKY_HAV_MAT_ORGANIC = 2974920155, /*!< Organic */
        SKY_HAV_MAT_MATERIAL_BONE = 3049421844, /*!< Material Bone */
        SKY_HAV_MAT_HEAVY_WOOD = 3070783559, /*!< Heavy Wood */
        SKY_HAV_MAT_MATERIAL_CHAIN = 3074114406, /*!< Material Chain */
        SKY_HAV_MAT_DIRT = 3106094762, /*!< Dirt */
        SKY_HAV_MAT_MATERIAL_ARMOR_LIGHT = 3424720541, /*!< Material Armor Light */
        SKY_HAV_MAT_MATERIAL_SHIELD_LIGHT = 3448167928, /*!< Material Shield Light */
        SKY_HAV_MAT_MATERIAL_COIN = 3589100606, /*!< Material Coin */
        SKY_HAV_MAT_MATERIAL_SHIELD_HEAVY = 3702389584, /*!< Material Shield Heavy */
        SKY_HAV_MAT_MATERIAL_ARMOR_HEAVY = 3708432437, /*!< Material Armor Heavy */
        SKY_HAV_MAT_MATERIAL_ARROW = 3725505938, /*!< Material Arrow */
        SKY_HAV_MAT_GLASS = 3739830338, /*!< Glass */
        SKY_HAV_MAT_STONE = 3741512247, /*!< Stone */
        SKY_HAV_MAT_CLOTH = 3839073443, /*!< Cloth */
        SKY_HAV_MAT_MATERIAL_BLUNT_2HAND = 3969592277, /*!< Material Blunt 2Hand */
        SKY_HAV_MAT_MATERIAL_BOULDER_MEDIUM = 4283869410, /*!< Material Boulder Medium */
    }
    public enum OblivionLayer : byte
    {
        OL_UNIDENTIFIED = 0, /*!< Unidentified (white) */
        OL_STATIC = 1, /*!< Static (red) */
        OL_ANIM_STATIC = 2, /*!< AnimStatic (magenta) */
        OL_TRANSPARENT = 3, /*!< Transparent (light pink) */
        OL_CLUTTER = 4, /*!< Clutter (light blue) */
        OL_WEAPON = 5, /*!< Weapon (orange) */
        OL_PROJECTILE = 6, /*!< Projectile (light orange) */
        OL_SPELL = 7, /*!< Spell (cyan) */
        OL_BIPED = 8, /*!< Biped (green) Seems to apply to all creatures/NPCs */
        OL_TREES = 9, /*!< Trees (light brown) */
        OL_PROPS = 10, /*!< Props (magenta) */
        OL_WATER = 11, /*!< Water (cyan) */
        OL_TRIGGER = 12, /*!< Trigger (light grey) */
        OL_TERRAIN = 13, /*!< Terrain (light yellow) */
        OL_TRAP = 14, /*!< Trap (light grey) */
        OL_NONCOLLIDABLE = 15, /*!< NonCollidable (white) */
        OL_CLOUD_TRAP = 16, /*!< CloudTrap (greenish grey) */
        OL_GROUND = 17, /*!< Ground (none) */
        OL_PORTAL = 18, /*!< Portal (green) */
        OL_STAIRS = 19, /*!< Stairs (white) */
        OL_CHAR_CONTROLLER = 20, /*!< CharController (yellow) */
        OL_AVOID_BOX = 21, /*!< AvoidBox (dark yellow) */
        OL_UNKNOWN1 = 22, /*!< ? (white) */
        OL_UNKNOWN2 = 23, /*!< ? (white) */
        OL_CAMERA_PICK = 24, /*!< CameraPick (white) */
        OL_ITEM_PICK = 25, /*!< ItemPick (white) */
        OL_LINE_OF_SIGHT = 26, /*!< LineOfSight (white) */
        OL_PATH_PICK = 27, /*!< PathPick (white) */
        OL_CUSTOM_PICK_1 = 28, /*!< CustomPick1 (white) */
        OL_CUSTOM_PICK_2 = 29, /*!< CustomPick2 (white) */
        OL_SPELL_EXPLOSION = 30, /*!< SpellExplosion (white) */
        OL_DROPPING_PICK = 31, /*!< DroppingPick (white) */
        OL_OTHER = 32, /*!< Other (white) */
        OL_HEAD = 33, /*!< Head */
        OL_BODY = 34, /*!< Body */
        OL_SPINE1 = 35, /*!< Spine1 */
        OL_SPINE2 = 36, /*!< Spine2 */
        OL_L_UPPER_ARM = 37, /*!< LUpperArm */
        OL_L_FOREARM = 38, /*!< LForeArm */
        OL_L_HAND = 39, /*!< LHand */
        OL_L_THIGH = 40, /*!< LThigh */
        OL_L_CALF = 41, /*!< LCalf */
        OL_L_FOOT = 42, /*!< LFoot */
        OL_R_UPPER_ARM = 43, /*!< RUpperArm */
        OL_R_FOREARM = 44, /*!< RForeArm */
        OL_R_HAND = 45, /*!< RHand */
        OL_R_THIGH = 46, /*!< RThigh */
        OL_R_CALF = 47, /*!< RCalf */
        OL_R_FOOT = 48, /*!< RFoot */
        OL_TAIL = 49, /*!< Tail */
        OL_SIDE_WEAPON = 50, /*!< SideWeapon */
        OL_SHIELD = 51, /*!< Shield */
        OL_QUIVER = 52, /*!< Quiver */
        OL_BACK_WEAPON = 53, /*!< BackWeapon */
        OL_BACK_WEAPON2 = 54, /*!< BackWeapon (?) */
        OL_PONYTAIL = 55, /*!< PonyTail */
        OL_WING = 56, /*!< Wing */
        OL_NULL = 57, /*!< Null */
    }
    public enum SkyrimLayer : byte
    {
        SKYL_UNIDENTIFIED = 0, /*!< Unidentified */
        SKYL_STATIC = 1, /*!< Static */
        SKYL_ANIMSTATIC = 2, /*!< Anim Static */
        SKYL_TRANSPARENT = 3, /*!< Transparent */
        SKYL_CLUTTER = 4, /*!< Clutter. Object with this layer will float on water surface. */
        SKYL_WEAPON = 5, /*!< Weapon */
        SKYL_PROJECTILE = 6, /*!< Projectile */
        SKYL_SPELL = 7, /*!< Spell */
        SKYL_BIPED = 8, /*!< Biped. Seems to apply to all creatures/NPCs */
        SKYL_TREES = 9, /*!< Trees */
        SKYL_PROPS = 10, /*!< Props */
        SKYL_WATER = 11, /*!< Water */
        SKYL_TRIGGER = 12, /*!< Trigger */
        SKYL_TERRAIN = 13, /*!< Terrain */
        SKYL_TRAP = 14, /*!< Trap */
        SKYL_NONCOLLIDABLE = 15, /*!< NonCollidable */
        SKYL_CLOUD_TRAP = 16, /*!< CloudTrap */
        SKYL_GROUND = 17, /*!< Ground. It seems that produces no sound when collide. */
        SKYL_PORTAL = 18, /*!< Portal */
        SKYL_DEBRIS_SMALL = 19, /*!< Debris Small */
        SKYL_DEBRIS_LARGE = 20, /*!< Debris Large */
        SKYL_ACOUSTIC_SPACE = 21, /*!< Acoustic Space */
        SKYL_ACTORZONE = 22, /*!< Actor Zone */
        SKYL_PROJECTILEZONE = 23, /*!< Projectile Zone */
        SKYL_GASTRAP = 24, /*!< Gas Trap */
        SKYL_SHELLCASING = 25, /*!< Shell Casing */
        SKYL_TRANSPARENT_SMALL = 26, /*!< Transparent Small */
        SKYL_INVISIBLE_WALL = 27, /*!< Invisible Wall */
        SKYL_TRANSPARENT_SMALL_ANIM = 28, /*!< Transparent Small Anim */
        SKYL_WARD = 29, /*!< Ward */
        SKYL_CHARCONTROLLER = 30, /*!< Char Controller */
        SKYL_STAIRHELPER = 31, /*!< Stair Helper */
        SKYL_DEADBIP = 32, /*!< Dead Bip */
        SKYL_BIPED_NO_CC = 33, /*!< Biped No CC */
        SKYL_AVOIDBOX = 34, /*!< Avoid Box */
        SKYL_COLLISIONBOX = 35, /*!< Collision Box */
        SKYL_CAMERASHPERE = 36, /*!< Camera Sphere */
        SKYL_DOORDETECTION = 37, /*!< Door Detection */
        SKYL_CONEPROJECTILE = 38, /*!< Cone Projectile */
        SKYL_CAMERAPICK = 39, /*!< Camera Pick */
        SKYL_ITEMPICK = 40, /*!< Item Pick */
        SKYL_LINEOFSIGHT = 41, /*!< Line of Sight */
        SKYL_PATHPICK = 42, /*!< Path Pick */
        SKYL_CUSTOMPICK1 = 43, /*!< Custom Pick 1 */
        SKYL_CUSTOMPICK2 = 44, /*!< Custom Pick 2 */
        SKYL_SPELLEXPLOSION = 45, /*!< Spell Explosion */
        SKYL_DROPPINGPICK = 46, /*!< Dropping Pick */
        SKYL_NULL = 47 /*!< Null */
    }
    public enum hkResponseType : byte
    {
        RESPONSE_INVALID = 0, /*!< Invalid Response */
        RESPONSE_SIMPLE_CONTACT = 1, /*!< Do normal collision resolution */
        RESPONSE_REPORTING = 2, /*!< No collision resolution is performed but listeners are called */
        RESPONSE_NONE = 3, /*!< Do nothing, ignore all the results. */
    }
    public enum MotionSystem : byte
    {
        MO_SYS_INVALID = 0, /*!< Invalid */
        MO_SYS_DYNAMIC = 1, /*!< A fully-simulated, movable rigid body. At construction time the engine checks the input inertia and selects MO_SYS_SPHERE_INERTIA or MO_SYS_BOX_INERTIA as appropriate. */
        MO_SYS_SPHERE = 2, /*!< Simulation is performed using a sphere inertia tensor. */
        MO_SYS_SPHERE_INERTIA = 3, /*!< This is the same as MO_SYS_SPHERE_INERTIA, except that simulation of the rigid body is "softened". */
        MO_SYS_BOX = 4, /*!< Simulation is performed using a box inertia tensor. */
        MO_SYS_BOX_STABILIZED = 5, /*!< This is the same as MO_SYS_BOX_INERTIA, except that simulation of the rigid body is "softened". */
        MO_SYS_KEYFRAMED = 6, /*!< Simulation is not performed as a normal rigid body. The keyframed rigid body has an infinite mass when viewed by the rest of the system. (used for creatures) */
        MO_SYS_FIXED = 7, /*!< This motion type is used for the static elements of a game scene, e.g. the landscape. Faster than MO_SYS_KEYFRAMED at velocity 0. (used for weapons) */
        MO_SYS_THIN_BOX = 8, /*!< A box inertia motion which is optimized for thin boxes and has less stability problems */
        MO_SYS_CHARACTER = 9, /*!< A specialized motion used for character controllers */
    }
    public enum DeactivatorType : byte
    {
        DEACTIVATOR_INVALID = 0, /*!< Invalid */
        DEACTIVATOR_NEVER = 1, /*!< This will force the rigid body to never deactivate. */
        DEACTIVATOR_SPATIAL = 2, /*!< Tells Havok to use a spatial deactivation scheme. This makes use of high and low frequencies of positional motion to determine when deactivation should occur. */
    }
    public enum SolverDeactivation : byte
    {
        SOLVER_DEACTIVATION_INVALID = 0, /*!< Invalid */
        SOLVER_DEACTIVATION_OFF = 1, /*!< No solver deactivation */
        SOLVER_DEACTIVATION_LOW = 2, /*!< Very conservative deactivation, typically no visible artifacts. */
        SOLVER_DEACTIVATION_MEDIUM = 3, /*!< Normal deactivation, no serious visible artifacts in most cases */
        SOLVER_DEACTIVATION_HIGH = 4, /*!< Fast deactivation, visible artifacts */
        SOLVER_DEACTIVATION_MAX = 5, /*!< Very fast deactivation, visible artifacts */
    }
    public enum MotionQuality : byte
    {
        MO_QUAL_INVALID = 0, /*!< Automatically assigned to MO_QUAL_FIXED, MO_QUAL_KEYFRAMED or MO_QUAL_DEBRIS */
        MO_QUAL_FIXED = 1, /*!< Use this for fixed bodies. */
        MO_QUAL_KEYFRAMED = 2, /*!< Use this for moving objects with infinite mass. */
        MO_QUAL_DEBRIS = 3, /*!< Use this for all your debris objects */
        MO_QUAL_MOVING = 4, /*!< Use this for moving bodies, which should not leave the world. */
        MO_QUAL_CRITICAL = 5, /*!< Use this for all objects, which you cannot afford to tunnel through the world at all */
        MO_QUAL_BULLET = 6, /*!< Use this for very fast objects */
        MO_QUAL_USER = 7, /*!< For user. */
        MO_QUAL_CHARACTER = 8, /*!< Use this for rigid body character controllers */
        MO_QUAL_KEYFRAMED_REPORT = 9, /*!< Use this for moving objects with infinite mass which should report contact points and Toi-collisions against all other bodies, including other fixed and keyframed bodies. */
    }
    public enum MoppDataBuildType : byte
    {
        BUILT_WITH_CHUNK_SUBDIVISION = 0, /*!< Organized in chunks for PS3 */
        BUILT_WITHOUT_CHUNK_SUBDIVISION = 1, /*!< Not organized in chunks for PC */
        BUILD_NOT_SET = 2 /*!< Build type not set yet */
    }
    public class OblivionColFilter : INifReadable
    {
        public OblivionLayer layer; //Sets mesh color in Oblivion Construction Set.
        public byte colFilter; //The first bit sets the LINK property and controls whether this body is physically linked to others. The next bit turns collision off. Then, the next bit sets the SCALED property in Oblivion. The next five bits make up the number of this part in a linked body list.
        public ushort unknownShort; //Unknown.

        public void Read(NifReader r)
        {
            layer = (OblivionLayer)r.ReadByte();
            colFilter = r.ReadByte();
            unknownShort = r.ReadUInt16();
        }
    }
    public class OblivionSubShape : INifReadable
    {
        public OblivionLayer layer; //Sets mesh color in Oblivion Construction Set.
        public byte colFilter; //The first bit sets the LINK property and controls whether this body is physically linked to others. The next bit turns collision off. Then, the next bit sets the SCALED property in Oblivion. The next five bits make up the number of this part in a linked body list.
        public ushort unknownShort; //Unknown. Perhaps the vertex wielding type?
        public uint numVertices; //The number of vertices that form this sub shape.
        public HavokMaterial material; //The material of the subshape.

        public void Read(NifReader r)
        {
            layer = (OblivionLayer)r.ReadByte();
            colFilter = r.ReadByte();
            unknownShort = r.ReadUInt16();
            numVertices = r.ReadUInt32();
            material = (HavokMaterial)r.ReadUInt32();
        }
    }
    public class hkTriangle : INifReadable
    {
        public ushort triangleIndex1; //The triangle.
        public ushort triangleIndex2;
        public ushort triangleIndex3;
        public ushort weldingInfo; //Additional havok information on how triangles are welded.
        public Vector3 normal; //This is the triangle's normal.

        public void Read(NifReader r)
        {
            triangleIndex1 = r.ReadUInt16();
            triangleIndex2 = r.ReadUInt16();
            triangleIndex3 = r.ReadUInt16();
            weldingInfo = r.ReadUInt16();
            if (r.Version <= NiFileVersion.V20_0_0_5)
            {
                normal = r.ReadVector3();
            }
        }
    }
    public class HingeDescriptor : INifReadable
    {
        public Vector4 pivotA; //Pivot point around which the object will rotate.
        public Vector4 perp2AxleInA1; //Vector in the rotation plane which defines the zero angle.
        public Vector4 perp2AxleInA2; //Vector in the rotation plane, orthogonal on the previous one, which defines the positive direction of rotation.
        public Vector4 pivotB; //Pivot A in second entity coordinate system.
        public Vector4 axleB; //Axle A (vector orthogonal on Perp2 Axles) in second entity coordinate system.
        public Vector4 axleA; //Axis of rotation.
        public Vector4 perp2AxleInB1; //Perp2 Axle In A1 in second entity coordinate system.
        public Vector4 perp2AxleInB2; //Perp2 Axle In A2 in second entity coordinate system.

        public void Read(NifReader r)
        {
            if (r.Version <= NiFileVersion.V20_0_0_5)
            {
                pivotA = r.ReadVector4();
                perp2AxleInA1 = r.ReadVector4();
                perp2AxleInA2 = r.ReadVector4();
                pivotB = r.ReadVector4();
                axleB = r.ReadVector4();
            }
            if (r.Version >= NiFileVersion.V20_2_0_7)
            {
                axleA = r.ReadVector4();
                perp2AxleInA1 = r.ReadVector4();
                perp2AxleInA2 = r.ReadVector4();
                pivotA = r.ReadVector4();
                axleB = r.ReadVector4();
                perp2AxleInB1 = r.ReadVector4();
                perp2AxleInB2 = r.ReadVector4();
                pivotB = r.ReadVector4();
            }
        }
    }
    public class LimitedHingeDescriptor : INifReadable
    {
        public Vector4 pivotA; //Pivot point around which the object will rotate.
        public Vector4 axleA; //Axis of rotation.
        public Vector4 perp2AxleInA1; //Vector in the rotation plane which defines the zero angle.
        public Vector4 perp2AxleInA2; //Vector in the rotation plane, orthogonal on the previous one, which defines the positive direction of rotation. This is always the vector product of Axle A and Perp2 Axle In A1.
        public Vector4 pivotB; //Pivot A in second entity coordinate system.
        public Vector4 axleB; //Axle A in second entity coordinate system.
        public Vector4 perp2AxleInB2; //Perp2 Axle In A2 in second entity coordinate system.
        public Vector4 perp2AxleInB1; //Perp2 Axle In A1 in second entity coordinate system.
        public float minAngle; //Minimum rotation angle.
        public float maxAngle; //Maximum rotation angle.
        public float maxFriction; //Maximum friction, typically either 0 or 10. In Fallout 3, typically 100.
        public bool enableMotor;
        public MotorDescriptor motor;

        public void Read(NifReader r)
        {
            if (r.Version <= NiFileVersion.V20_0_0_5)
            {
                pivotA = r.ReadVector4();
                axleA = r.ReadVector4();
                perp2AxleInA1 = r.ReadVector4();
                perp2AxleInA2 = r.ReadVector4();
                pivotB = r.ReadVector4();
                axleB = r.ReadVector4();
                perp2AxleInB2 = r.ReadVector4();
            }
            if (r.Version >= NiFileVersion.V20_2_0_7)
            {
                axleA = r.ReadVector4();
                perp2AxleInA1 = r.ReadVector4();
                perp2AxleInA2 = r.ReadVector4();
                pivotA = r.ReadVector4();
                axleB = r.ReadVector4();
                perp2AxleInB1 = r.ReadVector4();
                perp2AxleInB2 = r.ReadVector4();
                pivotB = r.ReadVector4();
            }
            minAngle = r.ReadSingle();
            maxAngle = r.ReadSingle();
            maxFriction = r.ReadSingle();
            if (r.Version >= NiFileVersion.V20_2_0_7)
            {
                enableMotor = r.ReadBoolNi();
                if (enableMotor)
                {
                    motor = r.ReadNif<MotorDescriptor>();
                }
            }
        }
    }
    public class MotorDescriptor : INifReadable
    {
        public float unknownFloat1;
        public float unknownFloat2;
        public float unknownFloat3;
        public float unknownFloat4;
        public float unknownFloat5;
        public float unknownFloat6;
        public byte unknownByte1;

        public void Read(NifReader r)
        {
            unknownFloat1 = r.ReadSingle();
            unknownFloat2 = r.ReadSingle();
            unknownFloat3 = r.ReadSingle();
            unknownFloat4 = r.ReadSingle();
            unknownFloat5 = r.ReadSingle();
            unknownFloat6 = r.ReadSingle();
            unknownByte1 = r.ReadByte();
        }
    }
    public class RagdollDescriptor : INifReadable
    {
        public Vector4 pivotA; //The point where the constraint is attached to its parent rigidbody.
        public Vector4 planeA; //Defines the orthogonal plane in which the body can move, the orthogonal directions in which the shape can be controlled (the direction orthogonal on this one and Twist A).
        public Vector4 twistA; //Central directed axis of the cone in which the object can rotate. Orthogonal on Plane A.
        public Vector4 pivotB; //The point where the constraint is attached to the other rigidbody.
        public Vector4 planeB; //Defines the orthogonal plane in which the shape can be controlled (the direction orthogonal on this one and Twist B).
        public Vector4 twistB; //Central directed axis of the cone in which the object can rotate. Orthogonal on Plane B.
        public Vector4 motorA; //Defines the orthogonal directions in which the shape can be controlled (namely in this direction, and in the direction orthogonal on this one and Twist A).
        public Vector4 motorB; //Defines the orthogonal directions in which the shape can be controlled (namely in this direction, and in the direction orthogonal on this one and Twist A).
        public float coneMaxAngle; //Maximum angle the object can rotate around the vector orthogonal on Plane A and Twist A relative to the Twist A vector. Note that Cone Min Angle is not stored, but is simply minus this angle.
        public float planeMinAngle; //Minimum angle the object can rotate around Plane A, relative to Twist A.
        public float planeMaxAngle; //Maximum angle the object can rotate around Plane A, relative to Twist A.
        public float twistMinAngle; //Minimum angle the object can rotate around Twist A, relative to Plane A.
        public float twistMaxAngle; //Maximum angle the object can rotate around Twist A, relative to Plane A.
        public float maxFriction; //Maximum friction, typically 0 or 10. In Fallout 3, typically 100.
        public bool enableMotor; //
        public MotorDescriptor motor; //

        public void Read(NifReader r)
        {
            if (r.Version <= NiFileVersion.V20_0_0_5)
            {
                pivotA = r.ReadVector4();
                planeA = r.ReadVector4();
                twistA = r.ReadVector4();
                pivotB = r.ReadVector4();
                planeB = r.ReadVector4();
                twistB = r.ReadVector4();
            }
            if (r.Version >= NiFileVersion.V20_2_0_7)
            {
                twistA = r.ReadVector4();
                planeA = r.ReadVector4();
                motorA = r.ReadVector4();
                pivotA = r.ReadVector4();
                twistB = r.ReadVector4();
                planeB = r.ReadVector4();
                motorB = r.ReadVector4();
                pivotB = r.ReadVector4();
            }
            coneMaxAngle = r.ReadSingle();
            planeMinAngle = r.ReadSingle();
            planeMaxAngle = r.ReadSingle();
            twistMinAngle = r.ReadSingle();
            twistMaxAngle = r.ReadSingle();
            maxFriction = r.ReadSingle();
            if (r.Version >= NiFileVersion.V20_2_0_7)
            {
                enableMotor = r.ReadBoolNi();
                if (enableMotor)
                {
                    motor = r.ReadNif<MotorDescriptor>();
                }
            }
        }
    }

    public class bhkRefObject : NiObject
    { }
    public class bhkSerializable : bhkRefObject
    { }
    public class bhkShape : bhkSerializable
    { }
    public class bhkShapeCollection : bhkShape
    { }
    public class bhkSphereRepShape : bhkShape
    {
        public HavokMaterial material; //The shape's material.
        public SkyrimHavokMaterial skyrimMaterial; //The shape's material.
        public float radius; //The radius of the sphere that encloses the shape.

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.UserVersion < 12)
            {
                material = (HavokMaterial)r.ReadUInt32();
            }
            else
            {
                skyrimMaterial = (SkyrimHavokMaterial)r.ReadUInt32();
            }
            radius = r.ReadSingle();
        }
    }
    public class bhkConvexShape : bhkSphereRepShape
    { }
    public class bhkConvexListShape : bhkShape
    {
        public uint numShapesData;
        public NiPtr<bhkConvexShape>[] shapesData;

        public HavokMaterial material;
        public float radius;
        public uint unkInt1;
        public float unkFloat1;

        public uint unknown1;
        public uint unknown2;
        public uint unknown3;

        public byte useCachedAABB;
        public float closestPointMinDistance;

        public override void Read(NifReader r)
        {
            base.Read(r);

            numShapesData = r.ReadUInt32();
            shapesData = r.ReadPtrArr<bhkConvexShape>(numShapesData);

            material = (HavokMaterial)r.ReadUInt32();
            radius = r.ReadSingle();
            unkInt1 = r.ReadUInt32();
            unkFloat1 = r.ReadSingle();

            unknown1 = r.ReadUInt32();
            unknown2 = r.ReadUInt32();
            unknown3 = r.ReadUInt32();

            useCachedAABB = r.ReadByte();
            closestPointMinDistance = r.ReadSingle();
        }
    }
    public class bhkConvexVerticesShape : bhkConvexShape
    {
        public float[] unknown6Floats; //Unknown. Must be (0.0,0.0,-0.0,0.0,0.0,-0.0) for arrow detection to work (mind the minus signs, -0.0 is 0x80000000 in hex).
        public uint numVertices; //Number of vertices.
        public Vector4[] vertices; //Vertices. Fourth component is 0. Lexicographically sorted.
        public uint numNormals; //The number of half spaces.
        public Vector4[] normals; //Half spaces as determined by the set of vertices above. First three components define the normal pointing to the exterior, fourth component is the signed distance of the separating plane to the origin: it is minus the dot product of v and n, where v is any vertex on the separating plane, and n is the normal. Lexicographically sorted.

        public override void Read(NifReader r)
        {
            base.Read(r);
            unknown6Floats = r.ReadFloats(6);
            numVertices = r.ReadUInt32();
            vertices = r.ReadVector4s(numVertices);
            numNormals = r.ReadUInt32();
            normals = r.ReadVector4s(numNormals);
        }
    }
    public class bhkConvexSweepShape : bhkConvexShape
    {
        public NiPtr<NiObject> shape; //Link to the body for this collision object.
        public Vector3 Unknown;

        public override void Read(NifReader r)
        {
            shape = r.ReadPtr<NiObject>();
            base.Read(r);
            Unknown = r.ReadVector3();
        }
    }
    public class bhkConvexTransformShape : bhkTransformShape
    { }
    public class bhkBoxShape : bhkConvexShape
    {
        public uint unknownInt1;
        public uint unknownInt2;
        public Vector3 dimensions; //Looks like this could be the box size.
        public float minimumSize; //The smallest of the three sizes. Might be used for optimization.

        public override void Read(NifReader r)
        {
            base.Read(r);
            unknownInt1 = r.ReadUInt32();
            unknownInt2 = r.ReadUInt32();
            dimensions = r.ReadVector3();
            minimumSize = r.ReadSingle();
        }
    }
    public class bhkListShape : bhkShapeCollection
    {
        public uint numSubShapes; //The number of sub shapes referenced.
        public NiPtr<bhkShape>[] subShapes; //List of shapes.
        public HavokMaterial material; //The shape's material.
        public SkyrimHavokMaterial skyrimMaterial; //The shape's material.
        public float[] unknownFloats; //6x Unknown. Set to (0.0,0.0,-0.0,0.0,0.0,-0.0), where -0.0 is 0x80000000 in hex.
        public uint numUnknownInts; //Count.
        public uint[] unknownInts; //Unknown.

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version < NiFileVersion.V10_1_0_0)
            {
                var unkint = r.ReadUInt32();//==4 ?
                numUnknownInts = r.ReadUInt32();
                unknownInts = r.ReadUints(numUnknownInts);
                var unkint2 = r.ReadUInt32();
                if (unkint2 == 0)
                {
                    unknownFloats = r.ReadFloats(6);
                }
                numSubShapes = r.ReadUInt32();
                subShapes = r.ReadPtrArr<bhkShape>(numSubShapes);
            }
            else
            {
                numSubShapes = r.ReadUInt32();
                subShapes = r.ReadPtrArr<bhkShape>(numSubShapes);
                if (r.UserVersion < 12)
                {
                    material = (HavokMaterial)r.ReadUInt32();
                }
                else
                {
                    skyrimMaterial = (SkyrimHavokMaterial)r.ReadUInt32();
                }
                unknownFloats = r.ReadFloats(6);
                numUnknownInts = r.ReadUInt32();
                unknownInts = r.ReadUints(numUnknownInts);
            }
        }
    }
    public class bhkMeshShape : bhkShape
    {
        public uint unknown1;
        public uint unknown2;
        public float radius;
        public uint unknown3;
        public uint unknown4;
        public Vector4 scale;
        public uint numShapeProperties;
        public uint[] shapeProperties;//actually uints? - bhkWorldObjCInfoProperty
        public uint unknown5;
        public uint unknown6;
        public uint unknown7;
        public uint numStripsData; //The number of strips data objects referenced.
        public NiPtr<NiTriStripsData>[] stripsData; //Refers to a bunch of NiTriStripsData objects that make up this shape.

        public override void Read(NifReader r)
        {
            base.Read(r);
            unknown1 = r.ReadUInt32();
            //unknown2 = r.ReadUInt32();
            radius = r.ReadSingle();
            unknown3 = r.ReadUInt32();
            unknown4 = r.ReadUInt32();
            scale = r.ReadVector4();
            numShapeProperties = r.ReadUInt32();
            shapeProperties = r.ReadUints(numShapeProperties * 3);
            unknown5 = r.ReadUInt32();
            unknown6 = r.ReadUInt32();
            unknown7 = r.ReadUInt32();
            if (r.Version <= NiFileVersion.V10_0_1_0)
            {
                numStripsData = r.ReadUInt32();
                //stripsData = r.ReadPtrArr<NiTriStripsData>(numStripsData);
            }
            else
            { }
        }
    }
    public class bhkPlaneShape : bhkHeightFieldShape
    {
        public Vector3 unknown1;
        public Vector4 plane;
        public Vector4 aabbHalfExtents;
        public Vector4 aabbCenter;

        public override void Read(NifReader r)
        {
            base.Read(r);
            unknown1 = r.ReadVector3();
            plane = r.ReadVector4();
            aabbHalfExtents = r.ReadVector4();
            aabbCenter = r.ReadVector4();
        }
    }
    public class bhkBvTreeShape : bhkShape
    { }
    public class bhkSphereShape : bhkConvexShape
    { }
    public class bhkCapsuleShape : bhkConvexShape
    {
        public byte[] unknown8Bytes; //Unknown.
        public Vector3 firstPoint; //First point on the capsule's axis.
        public float radius1; //Matches first capsule radius.
        public Vector3 secondPoint; //Second point on the capsule's axis.
        public float radius2; //Matches second capsule radius.

        public override void Read(NifReader r)
        {
            base.Read(r);
            unknown8Bytes = r.ReadBytes(8);
            firstPoint = r.ReadVector3();
            radius1 = r.ReadSingle();
            secondPoint = r.ReadVector3();
            radius2 = r.ReadSingle();
        }
    }
    public class bhkCylinderShape : bhkConvexShape
    {
        public Vector2 unknown1; //Unknown.
        public Vector4 firstPoint; //First point on the cylinder's axis.
        public Vector4 secondPoint; //Second point on the cylinder's axis.
        public float radius1; //Cylinder radius
        public float length; //maybe?
        public uint unknown3;
        public uint unknown4;

        public override void Read(NifReader r)
        {
            base.Read(r);
            unknown1 = r.ReadVector2();
            firstPoint = r.ReadVector4();
            secondPoint = r.ReadVector4();
            radius1 = r.ReadSingle();
            length = r.ReadSingle();
            unknown3 = r.ReadUInt32();
            unknown4 = r.ReadUInt32();
        }
    }
    public class bhkTransformShape : bhkShape
    {
        public NiPtr<NiObject> shape; //The shape that this object transforms.
        public HavokMaterial material; //The shape's material.
        public SkyrimHavokMaterial skyrimMaterial; //The shape's material.
        public float unknownFloat1; //Unknown.
        public byte[] unknown8Bytes; //Unknown.
        public Matrix4x4 transform; //A transform matrix.

        public override void Read(NifReader r)
        {
            base.Read(r);
            shape = r.ReadPtr<NiObject>();
            if (r.UserVersion < 12)
            {
                material = (HavokMaterial)r.ReadUInt32();
            }
            if (r.UserVersion >= 12)
            {
                skyrimMaterial = (SkyrimHavokMaterial)r.ReadUInt32();
            }
            unknownFloat1 = r.ReadSingle();
            unknown8Bytes = r.ReadBytes(8);
            transform = r.ReadMatrix4x4();
        }
    }
    public class bhkMoppBvTreeShape : bhkBvTreeShape
    {
        public NiPtr<bhkShape> shape; //The shape.
        public HavokMaterial material; //The shape's material.
        public SkyrimHavokMaterial skyrimMaterial; //The shape's material.
        public byte[] unknown8Bytes; //Unknown bytes.
        public float unknownFloat; //Unknown float, might be scale.
        public uint moppDataSize; //Number of bytes for MOPP data.
        public Vector3 origin; //Origin of the object in mopp coordinates. This is the minimum of all vertices in the packed shape along each axis, minus 0.1.
        public float scale; //The scaling factor to quantize the MOPP: the quantization factor is equal to 256*256 divided by this number. In Oblivion files, scale is taken equal to 256*256*254 / (size + 0.2) where size is the largest dimension of the bounding box of the packed shape.
        public byte[] oldMoppData; //The tree of bounding volume data (old style, contains more than just the mopp script).
        public MoppDataBuildType buildType; //Defines wether moppData is organized into chunks (PS3) or not (PC)
        public byte[] moppData; //The tree of bounding volume data.

        public override void Read(NifReader r)
        {
            base.Read(r);
            shape = r.ReadPtr<bhkShape>();
            if (r.UserVersion < 12)
            {
                material = (HavokMaterial)r.ReadUInt32();
            }
            if (r.UserVersion >= 12)
            {
                skyrimMaterial = (SkyrimHavokMaterial)r.ReadUInt32();
            }
            unknown8Bytes = r.ReadBytes(8);
            unknownFloat = r.ReadSingle();
            moppDataSize = r.ReadUInt32();
            origin = r.ReadVector3();
            scale = r.ReadSingle();
            if (r.UserVersion2 > 34)
            {
                buildType = (MoppDataBuildType)r.ReadByte();
            }
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                moppData = r.ReadBytes((int)moppDataSize);
            }
            else
            {
                //oldMoppData = r.ReadBytes((int)moppDataSize - 1);
                //var uints = r.ReadUints(4);
                moppData = r.ReadBytes((int)moppDataSize - 16);
                //var uints = r.ReadUints(128);
            }
            //if (r.Version <= NiFileVersion.V10_0_1_0)
            //{
            //    oldMoppData = r.ReadBytes((int)moppDataSize - 1);
            //}
            //if ((r.Version >= NiFileVersion.V20_2_0_7) && (r.UserVersion >= 12))
            //if (r.Version >= NiFileVersion.V10_0_1_2)
        }
    }
    public class bhkMultiSphereShape : bhkSphereRepShape
    {
        public float unknownFloat1; //Unknown.
        public float unknownFloat2; //Unknown.
        public uint numSpheres; //The number of spheres in this multi sphere shape.
        public Vector4[] spheres; //This array holds the spheres which make up the multi sphere shape.

        public override void Read(NifReader r)
        {
            base.Read(r);
            unknownFloat1 = r.ReadSingle();
            unknownFloat2 = r.ReadSingle();
            numSpheres = r.ReadUInt32();
            spheres = r.ReadVector4s(numSpheres);
        }
    }
    public class bhkNiTriStripsShape : bhkShapeCollection
    {
        public HavokMaterial material; //The shape's material.
        public SkyrimHavokMaterial skyrimMaterial; //The shape's material.
        public float unknownFloat1; //Unknown.
        public uint unknownInt1; //Unknown.
        public uint[] unknownInts1; //Unknown.
        public uint unknownInt2; //Unknown
        public Vector3 scale; //Scale. Usually (1.0, 1.0, 1.0).
        public uint unknownInt3; //Unknown.
        public uint numStripsData; //The number of strips data objects referenced.
        public NiPtr<NiTriStripsData>[] stripsData; //Refers to a bunch of NiTriStripsData objects that make up this shape.
        public uint numDataLayers; //Number of Havok Layers, equal to Number of strips data objects.
        public OblivionColFilter[] dataLayers; //Havok Layers for each strip data.

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.UserVersion < 12)
            {
                material = (HavokMaterial)r.ReadUInt32();
            }
            if (r.UserVersion >= 12)
            {
                skyrimMaterial = (SkyrimHavokMaterial)r.ReadUInt32();
            }
            unknownFloat1 = r.ReadSingle();
            unknownInt1 = r.ReadUInt32();
            unknownInts1 = r.ReadUints(4);
            unknownInt2 = r.ReadUInt32();
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                scale = r.ReadVector3();
                unknownInt3 = r.ReadUInt32();
            }
            numStripsData = r.ReadUInt32();
            stripsData = r.ReadPtrArr<NiTriStripsData>(numStripsData);
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                numDataLayers = r.ReadUInt32();
            }
            else
            {
                numDataLayers = numStripsData;
            }
            dataLayers = r.ReadNifArray<OblivionColFilter>(numDataLayers);
        }
    }
    public class bhkHeightFieldShape : bhkShape
    {
        public HavokMaterial material; //The shape's material.
        public SkyrimHavokMaterial skyrimMaterial; //The shape's material.

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.UserVersion < 12)
            {
                material = (HavokMaterial)r.ReadUInt32();
            }
            else
            {
                skyrimMaterial = (SkyrimHavokMaterial)r.ReadUInt32();
            }
        }
    }
    public class bhkPackedNiTriStripsShape : bhkShapeCollection
    {
        public ushort numSubShapes; //Number of subparts.
        public OblivionSubShape[] subShapes; //The subparts.
        public uint unknownInt1; //Unknown.
        public uint unknownInt2; //Unknown. Looks like a memory pointer and may be garbage.
        public float unknownFloat1; //Unknown. Same as Unknown Float 3
        public uint unknownInt3; //Unknown. Sometimes 0.0f or -1. but sometimes really large number.  Suspect its garbage.
        public Vector3 scaleCopy_; //Unknown. Same as scale below?
        public float unknownFloat2; //Unknown. Usually 0.0 but sometimes 1.0.  Same as Unknown Float 4
        public float unknownFloat3; //Unknown. Same as Unknown Float 1
        public Vector3 scale; //Scale.
        public float unknownFloat4; //Unknown. Usually 0.0 but sometimes 1.0.  Same as Unknown Float 2
        public NiPtr<hkPackedNiTriStripsData> data; //A link to the shape's NiTriStripsData.

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version <= NiFileVersion.V20_0_0_5)
            {
                numSubShapes = r.ReadUInt16();
                subShapes = r.ReadNifArray<OblivionSubShape>(numSubShapes);
            }
            unknownInt1 = r.ReadUInt32();
            unknownInt2 = r.ReadUInt32();
            unknownFloat1 = r.ReadSingle();
            unknownInt3 = r.ReadUInt32();
            scaleCopy_ = r.ReadVector3();
            unknownFloat2 = r.ReadSingle();
            unknownFloat3 = r.ReadSingle();
            scale = r.ReadVector3();
            unknownFloat4 = r.ReadSingle();
            data = r.ReadPtr<hkPackedNiTriStripsData>();
        }
    }
    public class hkPackedNiTriStripsData : bhkShapeCollection
    {
        public uint numTriangles; //Number of triangles?
        public hkTriangle[] triangles; //The physics triangles?
        public uint numVertices; //Number of vertices.
        public byte unknownByte1; //Unknown.
        public Vector3[] vertices; //The vertices?
        public ushort numSubShapes; //Number of subparts.
        public OblivionSubShape[] subShapes; //The subparts.

        public override void Read(NifReader r)
        {
            base.Read(r);
            numTriangles = r.ReadUInt32();
            triangles = r.ReadNifArray<hkTriangle>(numTriangles);
            numVertices = r.ReadUInt32();
            if (r.Version >= NiFileVersion.V20_2_0_7)
            {
                unknownByte1 = r.ReadByte();
            }
            vertices = r.ReadVector3s(numVertices);
            if (r.Version >= NiFileVersion.V20_2_0_7)
            {
                numSubShapes = r.ReadUInt16();
                subShapes = r.ReadNifArray<OblivionSubShape>(numSubShapes);
            }
        }
    }
    public class bhkCompressedMeshShape : bhkShape
    {
        public NiPtr<NiAVObject> target; //Points to root node?
        public SkyrimHavokMaterial skyrimMaterial; //The shape's material.
        public float unknownFloat1;
        public byte[] unknown4Bytes;
        public Vector4 unknownFloats1;
        public float radius; //A shell with that radius is added around the shape.
        public float scale; //Scale
        public float unknownFloat3;
        public float unknownFloat4;
        public float unknownFloat5;
        public NiPtr<bhkCompressedMeshShapeData> data; //The collision mesh data.

        public override void Read(NifReader r)
        {
            base.Read(r);
            target = r.ReadPtr<NiAVObject>();
            skyrimMaterial = (SkyrimHavokMaterial)r.ReadUInt32();
            unknownFloat1 = r.ReadSingle();
            unknown4Bytes = r.ReadBytes(4);
            unknownFloats1 = r.ReadVector4();
            radius = r.ReadSingle();
            scale = r.ReadSingle();
            unknownFloat3 = r.ReadSingle();
            unknownFloat4 = r.ReadSingle();
            unknownFloat5 = r.ReadSingle();
            data = r.ReadPtr<bhkCompressedMeshShapeData>();
        }
    }
    public class bhkCompressedMeshShapeData : bhkRefObject
    {
        public struct bhkCMSDMaterial
        {
            public SkyrimHavokMaterial skyrimMaterial;
            public uint skyrimLayer; //Always 1?
        }
        public struct bhkCMSDTransform
        {
            public Vector4 translation; //A vector that moves the chunk by the specified amount. W is not used.
            public Vector4 rotation; //Rotation. Reference point for rotation is bhkRigidBody translation.
        }
        public struct bhkCMSDBigTris
        {
            public ushort triangle1;
            public ushort triangle2;
            public ushort triangle3;
            public ushort unknownShort1;//probably a normal?
            public ushort unknownShort2;//probably a normal?
            public ushort unknownShort3;//probably a normal?
        }
        public class bhkCMSDChunk : INifReadable
        {
            public Vector4 translation; //Local translation
            public uint materialIndex; //Index of material in bhkCompressedMeshShapeData::Chunk Materials
            public ushort unknownShort1; //Always 65535?
            public ushort transformIndex; //Index of transformation in bhkCompressedMeshShapeData::Chunk Transforms
            public uint numVertices; //Number of compressed vertices
            public ushort[] vertices; //Compressed vertices
            public uint numIndices; //
            public ushort[] indices; //
            public uint numStrips; //Number of compressed strips
            public ushort[] strips; //Compressed strips
            public uint numIndices2; //Number of
            public ushort[] indices2; //Compressed

            public void Read(NifReader r)
            {
                translation = r.ReadVector4();
                materialIndex = r.ReadUInt32();
                unknownShort1 = r.ReadUInt16();
                transformIndex = r.ReadUInt16();
                numVertices = r.ReadUInt32();
                vertices = r.ReadUshorts(numVertices);
                numIndices = r.ReadUInt32();
                indices = r.ReadUshorts(numIndices);
                numStrips = r.ReadUInt32();
                strips = r.ReadUshorts(numStrips);
                numIndices2 = r.ReadUInt32();
                indices2 = r.ReadUshorts(numIndices2);
            }
        }

        public uint bitsPerIndex; //Number of bits in the shape-key reserved for a triangle index
        public uint bitsPerWIndex; //Number of bits in the shape-key reserved for a triangle index and its winding
        public uint maskWIndex; //Mask used to get the triangle index and winding from a shape-key (common: 262143 = 0x3ffff)
        public uint maskIndex; //Mask used to get the triangle index from a shape-key (common: 131071 = 0x1ffff)
        public float error; //The radius of the storage mesh shape? Quantization error?
        public Vector4 boundsMin; //The minimum boundary of the AABB (the coordinates of the corner with the lowest numerical values)
        public Vector4 boundsMax; //The maximum boundary of the AABB (the coordinates of the corner with the highest numerical values)
        public byte unknownByte1;
        public uint unknownInt3;
        public uint unknownInt4;
        public uint unknownInt5;
        public byte unknownByte2;
        public uint numMaterials; //Number of chunk materials
        public bhkCMSDMaterial[] chunkMaterials; //Table (array) with sets of materials. Chunks refers to this table by index.
        public uint unknownInt6;
        public uint numTransforms; //Number of chunk transformations
        public bhkCMSDTransform[] chunkTransforms; //Table (array) with sets of transformations. Chunks refers to this table by index.
        public uint numBigVerts;
        public Vector4[] bigVerts; //Compressed Vertices?
        public uint numBigTris;
        public bhkCMSDBigTris[] bigTris;
        public uint numChunks;
        public bhkCMSDChunk[] chunks;
        public uint unknownInt12; //end of block.

        public override void Read(NifReader r)
        {
            base.Read(r);
            bitsPerIndex = r.ReadUInt32();
            bitsPerWIndex = r.ReadUInt32();
            maskWIndex = r.ReadUInt32();
            maskIndex = r.ReadUInt32();
            error = r.ReadSingle();
            boundsMin = r.ReadVector4();
            boundsMax = r.ReadVector4();
            unknownByte1 = r.ReadByte();
            unknownInt3 = r.ReadUInt32();
            unknownInt4 = r.ReadUInt32();
            unknownInt5 = r.ReadUInt32();
            unknownByte2 = r.ReadByte();
            numMaterials = r.ReadUInt32();
            chunkMaterials = new bhkCMSDMaterial[numMaterials];
            for (var i = 0; i < chunkMaterials.Length; i++)
            {
                chunkMaterials[i].skyrimMaterial = (SkyrimHavokMaterial)r.ReadUInt32();
                chunkMaterials[i].skyrimLayer = r.ReadUInt32();
            }
            unknownInt6 = r.ReadUInt32();
            numTransforms = r.ReadUInt32();
            chunkTransforms = new bhkCMSDTransform[numTransforms];
            for (var i = 0; i < chunkTransforms.Length; i++)
            {
                chunkTransforms[i].translation = r.ReadVector4();
                chunkTransforms[i].rotation = r.ReadVector4();
            }
            numBigVerts = r.ReadUInt32();
            bigVerts = r.ReadVector4s(numBigVerts);
            numBigTris = r.ReadUInt32();
            bigTris = new bhkCMSDBigTris[numBigTris];
            for (var i = 0; i < bigTris.Length; i++)
            {
                bigTris[i].triangle1 = r.ReadUInt16();
                bigTris[i].triangle2 = r.ReadUInt16();
                bigTris[i].triangle3 = r.ReadUInt16();
                bigTris[i].unknownShort1 = r.ReadUInt16();
                bigTris[i].unknownShort2 = r.ReadUInt16();
                bigTris[i].unknownShort3 = r.ReadUInt16();
            }
            numChunks = r.ReadUInt32();
            chunks = r.ReadNifArray<bhkCMSDChunk>(numChunks);
            unknownInt12 = r.ReadUInt32();
        }
    }
    public class bhkWorldObject : bhkSerializable
    {
        public NiPtr<NiObject> shape; //Link to the body for this collision object.
        public uint unknownInt;
        public OblivionLayer layer; //Sets mesh color in Oblivion Construction Set.
        public SkyrimLayer skyrimLayer; //Physical purpose of collision object? The setting affects objetct's havok behavior in game.
        public byte colFilter; //The first bit sets the LINK property and controls whether this body is physically linked to others. The next bit turns collision off. Then, the next bit sets the SCALED property in Oblivion. The next five bits make up the number of this part in a linked body list.
        public byte flagsAndPartNumber; //
        public ushort unknownShort; //Unknown.
        public uint unknownInt1; //Unknown. Could be 2 shorts corresponding to Unknown 7 Shorts[1] and [2].
        public uint unknownInt2; //Unknown.
        public uint[] unknown3Ints; //Unknown. Could be 3 floats.

        public override void Read(NifReader r)
        {
            base.Read(r);
            shape = r.ReadPtr<NiObject>();
            if (r.Version <= NiFileVersion.V10_0_1_2)
            {
                if (r.Version == NiFileVersion.V10_0_1_0)
                { }
                if (r.UserVersion2 >= 16)
                { }
                //unknownInt = r.ReadUInt32();
            }
            if (r.Version < NiFileVersion.V20_2_0_7)
            {
                layer = (OblivionLayer)r.ReadByte();
                colFilter = r.ReadByte();
            }
            else
            {
                skyrimLayer = (SkyrimLayer)r.ReadByte();
                flagsAndPartNumber = r.ReadByte();
            }
            unknownShort = r.ReadUInt16();
            unknownInt1 = r.ReadUInt32();
            unknownInt2 = r.ReadUInt32();
            unknown3Ints = r.ReadUints(3);
        }
    }
    public class bhkPhantom : bhkWorldObject
    { }
    public class bhkShapePhantom : bhkPhantom
    { }
    public class bhkSimpleShapePhantom : bhkShapePhantom
    {
        public float[] unknownFloats; //Unknown.
        public float[] unknownFloats2; //Unknown. (1,0,0,0,0) x 3.
        public float unknownFloat; //Unknown.

        public override void Read(NifReader r)
        {
            base.Read(r);
            unknownFloats = r.ReadFloats(2);
            unknownFloats2 = r.ReadFloats(15);
            unknownFloat = r.ReadSingle();
        }
    }
    public class bhkEntity : bhkWorldObject
    { }
    public class bhkRigidBody : bhkEntity
    {
        public hkResponseType collisionResponse_; //The collision response. See hkResponseType for hkpWorld default implementations.
        public byte unknownByte; //Unknown
        public ushort processContactCallbackDelay_; //Lowers the frequency for processContactCallbacks. A value of 5 means that a callback is raised every 5th frame.
        public ushort[] unknown2Shorts; //Unknown.
        public OblivionLayer layerCopy; //Copy of Layer value?
        public byte colFilterCopy; //Copy of Col Filter value?
        public SkyrimLayer skyrimLayerCopy; //Copy of Layer value?
        public byte flagsAndPartNumberCopy; //Copy of  value?
        public ushort[] unknown7Shorts; //Unknown. Oblivion defaults: 0 21280 2481 62977 65535 44 0   Skyrim defaults: 0 56896 1343 0 0 1 65535 (fourth and fifth element *must* be zero)
        public Vector4 translation; //A vector that moves the body by the specified amount. Only enabled in bhkRigidBodyT objects.
        public Quaternion rotation; //The rotation Yaw/Pitch/Roll to apply to the body. Only enabled in bhkRigidBodyT objects.
        public Vector4 linearVelocity; //Linear velocity.
        public Vector4 angularVelocity; //Angular velocity.
        public Matrix3x4 inertia; //Defines how the mass is distributed among the body.
        public Vector4 center; //This seems to be used to relocate the object's center of mass. Useful for balancing objects in contraints.
        public float mass; //The body's mass in kg. A mass of zero represents an immovable object.
        public float linearDamping; //Damping value for linear movement. A value that is too small fixes the object in place.
        public float angularDamping; //Damping value for angular movement.
        public float unknownTimefactorOrGravityfactor1; //Unknown.
        public float unknownTimefactorOrGravityfactor2; //Unknown.
        public float friction; //The body's friction.
        public float rollingfrictionmultiplier_; //Unknown.
        public float restitution; //The body's restitution (elasticity). If the restitution is not 0.0 the object will need extra CPU for all new collisions. Try to set restitution to 0 for maximum performance (e.g. collapsing buildings)
        public float maxLinearVelocity; //Maximal linear velocity. 
        public float maxAngularVelocity; //Maximal angular velocity. Pi x 10?
        public float penetrationDepth; //The maximum allowed penetration for this object. This is a hint to the engine to see how much CPU the engine should invest to keep this object from penetrating. A good choice is 5% - 20% of the smallest diameter of the object.
        public MotionSystem motionSystem; //Motion system? Overrides Quality when on Keyframed?
        public DeactivatorType deactivatorType; //The initial deactivator type of the body.
        public SolverDeactivation solverDeactivation; //Usually set to 1 for fixed objects, or set to 2 for moving ones.  Seems to always be same as Unknown Byte 1.
        public MotionQuality qualityType; //The motion type. Determines quality of motion?
        public uint unknownInt6; //Unknown.
        public uint unknownInt7; //Unknown.
        public uint unknownInt8; //Unknown.
        public uint unknownInt81; //Unknown. Skyrim only.
        public uint numConstraints; //The number of constraints this object is bound to.
        public NiPtr<bhkSerializable>[] constraints; //Unknown.
        public uint unknownInt9; //0 = do not respond to wind, 1 = respond to wind (?)
        public ushort unknownInt91; //Unknown.

        public override void Read(NifReader r)
        {
            base.Read(r);
            collisionResponse_ = (hkResponseType)r.ReadByte();
            unknownByte = r.ReadByte();
            processContactCallbackDelay_ = r.ReadUInt16();
            unknown2Shorts = r.ReadUshorts(2);
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                if (r.UserVersion >= 12)
                {
                    skyrimLayerCopy = (SkyrimLayer)r.ReadByte();
                    flagsAndPartNumberCopy = r.ReadByte();
                }
                else
                {
                    layerCopy = (OblivionLayer)r.ReadByte();
                    colFilterCopy = r.ReadByte();
                }
                unknown7Shorts = r.ReadUshorts(7);
            }
            else
            { }
            translation = r.ReadVector4();
            rotation = r.ReadVector4().ToQuaternion();
            linearVelocity = r.ReadVector4();
            angularVelocity = r.ReadVector4();
            inertia = r.ReadMatrix3x4();
            center = r.ReadVector4();
            mass = r.ReadSingle();
            linearDamping = r.ReadSingle();
            angularDamping = r.ReadSingle();
            if (r.UserVersion >= 12)
            {
                unknownTimefactorOrGravityfactor1 = r.ReadSingle();
                unknownTimefactorOrGravityfactor2 = r.ReadSingle();
            }
            friction = r.ReadSingle();
            if (r.UserVersion >= 12)
            {
                rollingfrictionmultiplier_ = r.ReadSingle();
            }
            restitution = r.ReadSingle();
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                maxLinearVelocity = r.ReadSingle();
                maxAngularVelocity = r.ReadSingle();
                penetrationDepth = r.ReadSingle();
            }
            motionSystem = (MotionSystem)r.ReadByte();
            deactivatorType = (DeactivatorType)r.ReadByte();
            if (r.Version >= NiFileVersion.V10_1_0_0)
            {
                solverDeactivation = (SolverDeactivation)r.ReadByte();
                qualityType = (MotionQuality)r.ReadByte();
                unknownInt6 = r.ReadUInt32();
                unknownInt7 = r.ReadUInt32();
                unknownInt8 = r.ReadUInt32();
                if (r.UserVersion >= 12)
                {
                    unknownInt81 = r.ReadUInt32();
                }
                numConstraints = r.ReadUInt32();
                constraints = r.ReadPtrArr<bhkSerializable>(numConstraints);
                if (r.UserVersion2 < 76)
                {
                    unknownInt9 = r.ReadUInt32();
                }
                else
                {
                    unknownInt91 = r.ReadUInt16();
                }
            }
            else
            {
                unknown7Shorts = r.ReadUshorts(7);
                unknownInt6 = r.ReadUInt32();
                if (r.Version < NiFileVersion.V10_0_1_2)
                { }
                if (r.UserVersion2 < 76)
                { }
                else
                { }
            }
        }
    }
    public class bhkRigidBodyT : bhkRigidBody
    { }
    public class bhkNiCollisionObject : NiCollisionObject
    {
        public ushort flags; //Set to 1 for most objects, and to 41 for animated objects (OL_ANIM_STATIC). Bits: 0=Active 2=Notify 3=Set Local 6=Reset.
        public NiPtr<NiObject> body; //Links to the collision object data

        public override void Read(NifReader r)
        {
            base.Read(r);
            flags = r.ReadUInt16();
            body = r.ReadPtr<NiObject>();
        }
    }
    public class bhkCollisionObject : bhkNiCollisionObject
    { }
    public class bhkNPCollisionObject : bhkCollisionObject
    {
        public uint bodyID;

        public override void Read(NifReader r)
        {
            base.Read(r);
            bodyID = r.ReadUInt32();
        }

    }
    public class bhkBlendCollisionObject : bhkCollisionObject
    {
        public float unknownFloat1; //Blending parameter?
        public float unknownFloat2; //Another blending parameter?
        public float unknownFloat3;
        public float unknownFloat4;

        public override void Read(NifReader r)
        {
            base.Read(r);
            unknownFloat1 = r.ReadSingle();
            unknownFloat2 = r.ReadSingle();
            if (r.UserVersion2 < 9)
            {
                unknownFloat3 = r.ReadSingle();
                unknownFloat4 = r.ReadSingle();
            }
        }
    }
    public class bhkPCollisionObject : bhkNiCollisionObject
    { }
    public class bhkSPCollisionObject : bhkPCollisionObject
    { }
    public class bhkConstraint : bhkSerializable
    {
        public uint numEntities; //Number of bodies affected by this constraint.
        public NiPtr<bhkEntity>[] entities; //The entities affected by this constraint.
        public uint priority; //Usually 1. Higher values indicate higher priority of this constraint?

        public override void Read(NifReader r)
        {
            base.Read(r);
            numEntities = r.ReadUInt32();
            entities = r.ReadPtrArr<bhkEntity>(numEntities);
            priority = r.ReadUInt32();
        }
    }
    public class bhkHingeConstraint : bhkConstraint
    {
        public HingeDescriptor hinge;

        public override void Read(NifReader r)
        {
            base.Read(r);
            hinge = r.ReadNif<HingeDescriptor>();
        }
    }
    public class bhkLimitedHingeConstraint : bhkConstraint
    {
        public LimitedHingeDescriptor limitedHinge;

        public override void Read(NifReader r)
        {
            base.Read(r);
            limitedHinge = r.ReadNif<LimitedHingeDescriptor>();
        }
    }
    public class bhkMalleableConstraint : bhkConstraint
    {
        public uint type; //Type of constraint.
        public uint unknownInt2;
        public NiPtr<NiObject> unknownLink1; //Usually -1?
        public NiPtr<NiObject> unknownLink2; //Usually -1?
        public uint unknownInt3; //Unknown. 1? 
        public HingeDescriptor hinge;
        public RagdollDescriptor ragdoll;
        public LimitedHingeDescriptor limitedHinge;
        public float tau;
        public float damping;

        public override void Read(NifReader r)
        {
            base.Read(r);
            type = r.ReadUInt32();
            unknownInt2 = r.ReadUInt32();
            unknownLink1 = r.ReadPtr<NiObject>();
            unknownLink2 = r.ReadPtr<NiObject>();
            unknownInt3 = r.ReadUInt32();
            if (type == 1)
            {
                hinge = r.ReadNif<HingeDescriptor>();
            }
            if (type == 7)
            {
                ragdoll = r.ReadNif<RagdollDescriptor>();
            }
            if (type == 2)
            {
                limitedHinge = r.ReadNif<LimitedHingeDescriptor>();
            }
            if (r.Version <= NiFileVersion.V20_0_0_5)
            {
                tau = r.ReadSingle();
            }
            damping = r.ReadSingle();
        }
    }
    public class bhkRagdollConstraint : bhkConstraint
    {
        public RagdollDescriptor ragdoll;

        public override void Read(NifReader r)
        {
            base.Read(r);
            ragdoll = r.ReadNif<RagdollDescriptor>();
        }
    }
    public class bhkPrismaticConstraint : bhkConstraint
    {
        public Vector4 pivotA; //Pivot A.
        public Matrix4x4 rotationMatrixA; //4x4 rotation matrix, rotates the child entity.
        public Vector4 pivotB; //Pivot B.
        public Vector4 slidingB; //Describes the axis the object is able to travel along. Unit vector.
        public Vector4 planeB; //Plane normal. Describes the plane the object is able to move on.
        public Vector4 slidingA; //Describes the axis the object is able to travel along. Unit vector.
        public Vector4 rotationA; //Rotation axis.
        public Vector4 planeA; //Plane normal. Describes the plane the object is able to move on.
        public Vector4 rotationB; //Rotation axis.
        public float minDistance; //Describe the min distance the object is able to travel.
        public float maxDistance; //Describe the max distance the object is able to travel.
        public float friction; //Friction.
        public byte unknownByte1; //Unknown. Do not set this to anything over 0 as it will crash the game.

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version <= NiFileVersion.V20_0_0_5)
            {
                pivotA = r.ReadVector4();
                rotationMatrixA = r.ReadMatrix4x4();
                pivotB = r.ReadVector4();
                slidingB = r.ReadVector4();
                planeB = r.ReadVector4();
            }
            if (r.Version >= NiFileVersion.V20_2_0_7)
            {
                slidingA = r.ReadVector4();
                rotationA = r.ReadVector4();
                planeA = r.ReadVector4();
                pivotA = r.ReadVector4();
                slidingB = r.ReadVector4();
                rotationB = r.ReadVector4();
                planeB = r.ReadVector4();
                pivotB = r.ReadVector4();
            }
            minDistance = r.ReadSingle();
            maxDistance = r.ReadSingle();
            friction = r.ReadSingle();
            if (r.Version >= NiFileVersion.V20_2_0_7)
            {
                unknownByte1 = r.ReadByte();
            }
        }
    }
    public class bhkStiffSpringConstraint : bhkConstraint
    {
        public Vector4 pivotA;
        public Vector4 pivotB;
        public float length;

        public override void Read(NifReader r)
        {
            base.Read(r);
            pivotA = r.ReadVector4();
            pivotB = r.ReadVector4();
            length = r.ReadSingle();
        }
    }
    public class bhkBreakableConstraint : bhkConstraint
    {
        public uint[] unknownInts1;//x41
        public short unknownShort1;
        public uint unknownInt1; //A count or flag?
        public uint numEntities2; //Number of bodies affected by this constraint.
        public NiPtr<bhkEntity>[] entities2; //The entities affected by this constraint.
        public uint priority2; //Usually 1. Higher values indicate higher priority of this constraint?
        public uint unknownInt2;
        public Vector3 position;
        public Vector3 rotation;
        public uint unknownInt3;
        public float threshold;
        public float unknownFloat1;
        public byte removeIfBroken;

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.UserVersion <= 11)
            {
                unknownInts1 = r.ReadUints(41);
                unknownShort1 = r.ReadInt16();
            }
            if (r.UserVersion == 12)
            {
                unknownInt1 = r.ReadUInt32();
                numEntities2 = r.ReadUInt32();
                entities2 = r.ReadPtrArr<bhkEntity>(numEntities2);
                priority2 = r.ReadUInt32();
                unknownInt2 = r.ReadUInt32();
                position = r.ReadVector3();
                rotation = r.ReadVector3();
                unknownInt3 = r.ReadUInt32();
                threshold = r.ReadSingle();
                if (unknownInt1 >= 1)
                {
                    unknownFloat1 = r.ReadSingle();
                }
                removeIfBroken = r.ReadByte();
            }
        }
    }
    public class bhkBallAndSocketConstraint : bhkConstraint
    {
        public byte[] unknown4Bytes;
        public Vector3 unknownFloats1;
        public Vector3 unknownFloats2;
        public uint unknownInt1;

        public override void Read(NifReader r)
        {
            base.Read(r);
            unknown4Bytes = r.ReadBytes(4);
            unknownFloats1 = r.ReadVector3();
            unknownFloats2 = r.ReadVector3();
            unknownInt1 = r.ReadUInt32();
        }
    }
    public class bhkBallSocketConstraintChain : bhkSerializable
    {
        public uint numFloats;
        public Vector4[] floats1;
        public float unknownFloat1;
        public float unknownFloat2;
        public float unknownFloat3;
        public float unknownFloat4;
        public uint numLinks; //Number of links in the chain
        public NiPtr<NiObject>[] links;
        public uint numLinks2; //Number of links in the chain
        public NiPtr<NiObject>[] links2;
        public uint unknownInt3;

        public override void Read(NifReader r)
        {
            base.Read(r);
            numFloats = r.ReadUInt32();
            floats1 = r.ReadVector4s(numFloats);
            unknownFloat1 = r.ReadSingle();
            unknownFloat2 = r.ReadSingle();
            unknownFloat3 = r.ReadSingle();
            unknownFloat4 = r.ReadSingle();
            numLinks = r.ReadUInt32();
            links = r.ReadPtrArr<NiObject>(numLinks);
            numLinks2 = r.ReadUInt32();
            links2 = r.ReadPtrArr<NiObject>(numLinks2);
            unknownInt3 = r.ReadUInt32();
        }
    }
    public class bhkBlendController : NiTimeController
    {
        public uint unknownInt; //Seems to be always zero.

        public override void Read(NifReader r)
        {
            base.Read(r);
            unknownInt = r.ReadUInt32();
        }
    }
    public class bhkPhysicsSystem : BSExtraData
    {
        public uint numBytes;
        public byte[] bytes;

        public override void Read(NifReader r)
        {
            base.Read(r);
            numBytes = r.ReadUInt32();
            bytes = r.ReadBytes((int)numBytes);
        }
    }
    public class bhkRagdollSystem : BSExtraData
    {
        public uint numBytes;
        public byte[] bytes;

        public override void Read(NifReader r)
        {
            base.Read(r);
            numBytes = r.ReadUInt32();
            bytes = r.ReadBytes((int)numBytes);
        }
    }

    #endregion


    #region BS (bethesda) classes

    public class BSExtraData : NiObject
    {
    }
    public class BSXFlags : NiIntegerExtraData
    { }
    public class BSBehaviorGraphExtraData : NiExtraData
    {
        public string behaviourGraphFile; //Name of the hkx file.
        public byte controlsBaseSkeleton; //Unknown, has to do with blending appended bones onto an actor.

        public override void Read(NifReader r)
        {
            base.Read(r);
            behaviourGraphFile = r.ReadIndexString();
            controlsBaseSkeleton = r.ReadByte();
        }
    }
    public class BSShaderProperty : NiProperty
    {
        public ushort flags;
        public BSShaderType shaderType; //(Set to 0x21 for NoLighting, 0x11 for Water)
        public BSShaderFlags shaderFlags; //Shader Property Flags
        public int unknownInt2;
        public float envmapScale;

        public uint numSF1;
        public uint numSF2;
        public uint[] SF1;
        public uint[] SF2;

        public override void Read(NifReader r)
        {
            base.Read(r);

            if (r.UserVersion == 12 && r.UserVersion2 == 155 && name != null)
            {
                return;
            }

            if (r.UserVersion2 == 155)
            {
                shaderType = (BSShaderType)r.ReadUInt32();
                numSF1 = r.ReadUInt32();
                numSF2 = r.ReadUInt32();
                SF1 = r.ReadUints(numSF1);
                SF2 = r.ReadUints(numSF2);
            }
            else
            {
                flags = r.ReadUInt16();
                shaderType = (BSShaderType)r.ReadUInt32();
                shaderFlags = (BSShaderFlags)r.ReadUInt32();
                unknownInt2 = r.ReadInt32();
                if (r.UserVersion == 11)
                {
                    envmapScale = r.ReadSingle();
                }
            }
        }
    }
    public class BSShaderTextureSet : NiObject
    {
        public uint numTextures;
        public string[] textures; //Textures. 0: Diffuse, 1: Normal/Gloss, 2: Glow/Skin/Hair, 3: Height/Parallax, 4: Environment, 5: Environment Mask

        public override void Read(NifReader r)
        {
            base.Read(r);
            numTextures = r.ReadUInt32();
            textures = r.ReadString4bArr(numTextures);
        }
    }

    public class TallGrassShaderProperty : BSShaderProperty
    {
        public string fileName;

        public override void Read(NifReader r)
        {
            base.Read(r);

            fileName = r.ReadString4bLen();
        }
    }
    public class BSShaderNoLightingProperty : BSShaderProperty
    {
        public uint textureClampMode;
        public string rootMaterialName;
        public float falloffStartAngle;
        public float falloffStopAngle;
        public float falloffStartOpacity;
        public float falloffStopOpacity;

        public override void Read(NifReader r)
        {
            base.Read(r);

            if (r.UserVersion <= 11)
            {
                textureClampMode = r.ReadUInt32();
            }

            rootMaterialName = r.ReadIndexString();

            if (r.UserVersion2 > 26)
            {
                falloffStartAngle = r.ReadSingle();
                falloffStopAngle = r.ReadSingle();
                falloffStartOpacity = r.ReadSingle();
                falloffStopOpacity = r.ReadSingle();
            }
        }
    }
    public class BSShaderPPLightingProperty : BSShaderProperty
    {
        public uint textureClampMode;
        public NiPtr<BSShaderTextureSet> textureSet;
        public float refractionStrength;
        public uint refractionFirePeriod;
        public float parallaxMaxPasses;
        public float parallaxScale;
        public Vector4 emissiveColor;

        public override void Read(NifReader r)
        {
            base.Read(r);

            if (r.UserVersion <= 11)
            {
                textureClampMode = r.ReadUInt32();
            }

            textureSet = r.ReadPtr<BSShaderTextureSet>();

            if (r.UserVersion == 11)
            {
                if (r.UserVersion2 > 14)
                {
                    refractionStrength = r.ReadSingle();
                    refractionFirePeriod = r.ReadUInt32();
                }

                if (r.UserVersion2 > 24)
                {
                    parallaxMaxPasses = r.ReadSingle();
                    parallaxScale = r.ReadSingle();
                }
            }

            if (r.UserVersion >= 12)
            {
                emissiveColor = r.ReadVector4();
            }
        }
    }
    public class BSLightingShaderProperty : NiProperty
    {
        /*
    <niobject name="BSLightingShaderProperty" inherit="BSShaderProperty" module="BSMain" versions="#SKY_AND_LATER#">
        Bethesda shader property for Skyrim and later.
        <field name="Shader Flags 1" suffix="SK" type="SkyrimShaderPropertyFlags1" vercond="#NI_BS_LT_FO4#" default="0x82400301">Skyrim Shader Flags for setting render/shader options.</field>
        <field name="Shader Flags 2" suffix="SK" type="SkyrimShaderPropertyFlags2" vercond="#NI_BS_LT_FO4#" default="0x8021">Skyrim Shader Flags for setting render/shader options.</field>
        <field name="Shader Flags 1" suffix="FO4" type="Fallout4ShaderPropertyFlags1" vercond="#BS_FO4#" default="0x80400201">Fallout 4 Shader Flags. Mostly overridden if "Name" is a path to a BGSM/BGEM file.</field>
        <field name="Shader Flags 2" suffix="FO4" type="Fallout4ShaderPropertyFlags2" vercond="#BS_FO4#" default="1">Fallout 4 Shader Flags. Mostly overridden if "Name" is a path to a BGSM/BGEM file.</field>
        <field name="Shader Type" type="BSLightingShaderType155" vercond="#BS_F76#" />
        <field name="Num SF1" type="uint" vercond="#BS_F76#" />
        <field name="Num SF2" type="uint" vercond="#BS_F76#" />
        <field name="SF1" type="BSShaderCRC32" arr1="Num SF1" vercond="#BS_F76#" />
        <field name="SF2" type="BSShaderCRC32" arr1="Num SF2" vercond="#BS_F76#" />
        <field name="UV Offset" type="TexCoord">Offset UVs</field>
        <field name="UV Scale" type="TexCoord" default="#VEC2_ONE#">Offset UV Scale to repeat tiling textures, see above.</field>
        <field name="Texture Set" type="Ref" template="BSShaderTextureSet">Texture Set, can have override in an esm/esp</field>
        <field name="Emissive Color" type="Color3" default="#VEC3_ZERO#">Glow color and alpha</field>
        <field name="Emissive Multiple" type="float" default="1.0" range="#F0_10#">Multiplied emissive colors</field>
        <field name="Root Material" type="NiFixedString" vercond="#BS_GTE_FO4#" />
        <field name="Texture Clamp Mode" type="TexClampMode" default="WRAP_S_WRAP_T">How to handle texture borders.</field>
        <field name="Alpha" type="float" default="1.0" range="0.0:128.0">The material opacity (1=opaque). Greater than 1.0 is used to affect alpha falloff i.e. staying opaque longer based on vertex alpha and alpha mask.</field>
        <field name="Refraction Strength" type="float" range="#F0_1#">The amount of distortion. **Not based on physically accurate refractive index** (0=none)</field>
        <field name="Glossiness" type="float" default="80.0" range="#F0_999#" vercond="#NI_BS_LT_FO4#">The material specular power, or glossiness.</field>
        <field name="Smoothness" type="float" default="1.0" range="#F0_1#" vercond="#BS_GTE_FO4#">The base roughness, multiplied by the smoothness map.</field>
        <field name="Specular Color" type="Color3" default="#VEC3_ONE#">Adds a colored highlight.</field>
        <field name="Specular Strength" type="float" default="1.0" range="#F0_10#">Brightness of specular highlight. (0=not visible)</field>
        <field name="Lighting Effect 1" type="float" default="0.3" range="#F0_10#" vercond="#NI_BS_LT_FO4#">Controls strength for envmap/backlight/rim/softlight lighting effect?</field>
        <field name="Lighting Effect 2" type="float" default="2.0" range="#F0_1000#" vercond="#NI_BS_LT_FO4#">Controls strength for envmap/backlight/rim/softlight lighting effect?</field>
        <field name="Subsurface Rolloff" type="float" default="0.0" range="#F0_10#" vercond="#BS_FO4#" />
        <field name="Rimlight Power" type="float" default="#FLT_MAX#" vercond="#BS_FO4#" />
        <field name="Backlight Power" type="float" range="#F0_1000#" cond="Rimlight Power == 0x7F7FFFFF" vercond="#BS_FO4#" />
        <field name="Grayscale to Palette Scale" type="float" default="1.0" range="#F0_1#" vercond="#BS_GTE_FO4#" />
        <field name="Fresnel Power" type="float" default="5.0" range="#F_PNZ#" vercond="#BS_GTE_FO4#" />
        <field name="Wetness" type="BSSPWetnessParams" vercond="#BS_GTE_FO4#" />
        <field name="Luminance" type="BSSPLuminanceParams" vercond="#BS_F76#" />
        <field name="Do Translucency" type="bool" vercond="#BS_F76#" />
        <field name="Translucency" type="BSSPTranslucencyParams" vercond="#BS_F76#" cond="Do Translucency" />
        <field name="Has Texture Arrays" type="byte" vercond="#BS_F76#" />
        <field name="Num Texture Arrays" type="uint" vercond="#BS_F76#" cond="Has Texture Arrays" />
        <field name="Texture Arrays" type="BSTextureArray" arr1="Num Texture Arrays" vercond="#BS_F76#" cond="Has Texture Arrays" />
        <field name="Environment Map Scale" type="float" default="1.0" range="#F0_10#" cond="Shader Type == 1" vercond="#NI_BS_LTE_FO4#">Scales the intensity of the environment/cube map.</field>
        <field name="Use Screen Space Reflections" type="bool" cond="Shader Type == 1" vercond="#BS_FO4#" />
        <field name="Wetness Control: Use SSR" type="bool" cond="Shader Type == 1" vercond="#BS_FO4#" />
        <field name="Skin Tint Color" type="Color4" vercond="#BS_F76#" cond="Shader Type == 4" />
        <field name="Hair Tint Color" type="Color3" vercond="#BS_F76#" cond="Shader Type == 5" />
        <field name="Skin Tint Color" type="Color3" default="#VEC3_ONE#" vercond="#NI_BS_LTE_FO4#" cond="Shader Type == 5">Tints the base texture. Overridden by game settings.</field>
        <field name="Skin Tint Alpha" type="float" default="1.0" vercond="#BS_FO4#" cond="Shader Type == 5" />
        <field name="Hair Tint Color" type="Color3" default="#VEC3_ONE#" vercond="#NI_BS_LTE_FO4#" cond="Shader Type == 6">Tints the base texture. Overridden by game settings.</field>
        <field name="Max Passes" type="float" default="4.0" range="1.0:320.0" cond="Shader Type == 7" />
        <field name="Scale" type="float" default="1.0" range="#F0_10#" cond="Shader Type == 7" />
        <field name="Parallax Inner Layer Thickness" type="float" default="5.0" range="5.0:500.0" cond="Shader Type == 11">How far from the surface the inner layer appears to be.</field>
        <field name="Parallax Refraction Scale" type="float" default="0.25" range="#F0_1#" cond="Shader Type == 11">Depth of inner parallax layer effect.</field>
        <field name="Parallax Inner Layer Texture Scale" type="TexCoord" cond="Shader Type == 11">Scales the inner parallax layer texture.</field>
        <field name="Parallax Envmap Strength" type="float" default="1.0" range="#F0_10#" cond="Shader Type == 11">How strong the environment/cube map is.</field>
        <field name="Sparkle Parameters" type="Vector4" cond="Shader Type == 14">CK lists "snow material" when used.</field>
        <field name="Eye Cubemap Scale" type="float" default="1.3" range="#F0_10#" cond="Shader Type == 16">Eye cubemap scale</field>
        <field name="Left Eye Reflection Center" type="Vector3" cond="Shader Type == 16">Offset to set center for left eye cubemap</field>
        <field name="Right Eye Reflection Center" type="Vector3" cond="Shader Type == 16">Offset to set center for right eye cubemap</field>
    </niobject>

         */


        public ShaderType skyrimShaderType; //Configures the main shader path
        public SkyrimShaderPropertyFlags1 shaderFlags1; //Skyrim Shader Flags for setting render/shader options.
        public SkyrimShaderPropertyFlags2 shaderFlags2; //Skyrim Shader Flags for setting render/shader options.
        public Vector2 uvOffset; //Offset UVs
        public Vector2 uvScale; //Offset UV Scale to repeat tiling textures, see above.
        public NiPtr<BSShaderTextureSet> textureSet; //Texture Set, can have override in an esm/esp
        public Vector3 emissiveColor; //Glow color and alpha
        public float emissiveMultiple; //Multiplied emissive colors
        public TexClampMode textureClampMode; //How to handle texture borders.
        public float alpha; //The materials opacity (1=non-transparent).
        public float unknownFloat2; //Unknown
        public float glossiness; //The material's specular power, or glossiness (0-999).
        public Vector3 specularColor; //Adds a colored highlight.
        public float specularStrength; //Brightness of specular highlight. (0=not visible) (0-999)
        public float lightingEffect1; //Controls strength for envmap/backlight/rim/softlight lighting effect?
        public float lightingEffect2; //Controls strength for envmap/backlight/rim/softlight lighting effect?
        public float environmentMapScale; //Scales the environment/cube map. (0-??)
        public Vector3 skinTintColor; //Tints the base texture. Overridden by game settings.
        public Vector3 hairTintColor; //Tints the base texture. Overridden by game settings.
        public float maxPasses; //Max Passes
        public float scale; //Scale
        public float parallaxInnerLayerThickness; //How far from the surface the inner layer appears to be.
        public float parallaxRefractionScale; //Depth of inner parallax layer effect.
        public Vector2 parallaxInnerLayerTextureScale; //Scales the inner parallax layer texture.
        public float parallaxEnvmapStrength; //How strong the environment/cube map is. (0-??)
        public Vector4 sparkleParameters; //Unknown/unused?  CK lists "snow material" when used.
        public float eyeCubemapScale; //Eye cubemap scale
        public Vector3 leftEyeReflectionCenter; //Offset to set center for left eye cubemap
        public Vector3 rightEyeReflectionCenter; //Offset to set center for right eye cubemap

        public string rootMaterialName;
        public float subsurfaceRolloff;
        public float unkFloat1;
        public float backlightPower;
        public float grayscaleToPaletteScale;
        public float fresnelPower;
        public float wetnessSpecScale;
        public float wetnessSpecPower;
        public float wetnessMinVar;
        public float wetnessEnvmapScale;
        public float wetnessFresnelPower;
        public float wetnessMetalness;
        public byte useSSR;
        public byte wetnessUseSSR;
        public float skinTintAlpha;
        public uint numSF1;
        public uint numSF2;
        public uint[] SF1;
        public uint[] SF2;
        public float wetnessUnknown1;
        public float wetnessUnknown2;
        public float lumEmittance;
        public float exposureOffset;
        public float finalExposureMin;
        public float finalExposureMax;
        public byte doTranslucency;
        public Vector3 subsurfaceColor;
        public float transmissiveScale;
        public float turbulence;
        public byte thickObject;
        public byte mixAlbedo;
        public bool hasTextureArrays;
        public uint numTextureArrays;
        public BSTextureArray[] textureArray;

        public override void Read(NifReader r)
        {
            if (r.UserVersion >= 12 && r.UserVersion2 <= 132)
            {
                skyrimShaderType = (ShaderType)r.ReadUInt32();
            }

            base.Read(r);

            if (r.UserVersion == 12 && r.UserVersion2 == 155 && name != null)
            {
                return;
            }

            if (r.UserVersion >= 12 && r.UserVersion2 == 155)
            {
                skyrimShaderType = (ShaderType)r.ReadUInt32();
            }

            if (r.UserVersion >= 12)
            {
                if (r.UserVersion2 >= 132)
                {
                    numSF1 = r.ReadUInt32();
                }
                if (r.UserVersion2 >= 152)
                {
                    numSF2 = r.ReadUInt32();
                }
                if (r.UserVersion2 >= 132)
                {
                    SF1 = r.ReadUints(numSF1);
                }
                if (r.UserVersion2 >= 152)
                {
                    SF2 = r.ReadUints(numSF2);
                }
                
                if (r.UserVersion2 >= 132)
                {
                    uvOffset = r.ReadVector2();
                    uvScale = r.ReadVector2();
                }
                else
                {
                    shaderFlags1 = (SkyrimShaderPropertyFlags1)r.ReadUInt32();
                    shaderFlags2 = (SkyrimShaderPropertyFlags2)r.ReadUInt32();

                    uvOffset = r.ReadVector2();
                    uvScale = r.ReadVector2();
                }
            }

            textureSet = r.ReadPtr<BSShaderTextureSet>();

            if (r.UserVersion == 12 && r.UserVersion2 >= 130)
            {
                rootMaterialName = r.ReadIndexString();
            }

            emissiveColor = r.ReadVector3();
            emissiveMultiple = r.ReadSingle();
            textureClampMode = (TexClampMode)r.ReadUInt32();
            alpha = r.ReadSingle();
            unknownFloat2 = r.ReadSingle();
            glossiness = r.ReadSingle();
            specularColor = r.ReadVector3();
            specularStrength = r.ReadSingle();

            if (r.UserVersion <= 12 && r.UserVersion2 < 130)
            {
                lightingEffect1 = r.ReadSingle();
                lightingEffect2 = r.ReadSingle();
            }

            if (r.UserVersion == 12 && r.UserVersion2 >= 130)
            {
                if (r.UserVersion2 <= 139)
                {
                    subsurfaceRolloff = r.ReadSingle();
                    unkFloat1 = r.ReadSingle();
                    backlightPower = r.ReadSingle();
                }

                grayscaleToPaletteScale = r.ReadSingle();
                fresnelPower = r.ReadSingle();
                wetnessSpecScale = r.ReadSingle();
                wetnessSpecPower = r.ReadSingle();
                wetnessMinVar = r.ReadSingle();

                if (r.UserVersion2 == 130)
                {
                    wetnessEnvmapScale = r.ReadSingle();
                }

                wetnessFresnelPower = r.ReadSingle();
                wetnessMetalness = r.ReadSingle();

                if (r.UserVersion2 > 130)
                {
                    wetnessUnknown1 = r.ReadSingle();
                }
                
                if (r.UserVersion2 == 155)
                {
                    wetnessUnknown2 = r.ReadSingle();
                }
            }

            if (r.UserVersion == 12 && r.UserVersion2 == 155)
            {
                lumEmittance = r.ReadSingle();
                exposureOffset = r.ReadSingle();
                finalExposureMin = r.ReadSingle();
                finalExposureMax = r.ReadSingle();
                doTranslucency = r.ReadByte();

                if (doTranslucency != 0)
                {
                    subsurfaceColor = r.ReadVector3();
                    transmissiveScale = r.ReadSingle();
                    turbulence = r.ReadSingle();
                    thickObject = r.ReadByte();
                    mixAlbedo = r.ReadByte();
                }

                hasTextureArrays = r.ReadBoolean();

                if (hasTextureArrays)
                {
                    numTextureArrays = r.ReadUInt32();
                    textureArray = new BSTextureArray[numTextureArrays];
                    for (int i = 0; i < numTextureArrays; i++)
                    {
                        textureArray[i].Read(r);
                    }
                }
            }

            if (skyrimShaderType == ShaderType.ENVIRONMENT_MAP)
            {
                if (r.UserVersion == 12 && r.UserVersion2 <= 139)
                {
                    environmentMapScale = r.ReadSingle();
                }

                if (r.UserVersion == 12 && r.UserVersion2 >= 130 && r.UserVersion2 <= 139)
                {
                    useSSR = r.ReadByte();
                    wetnessUseSSR = r.ReadByte();
                }
            }
            if (skyrimShaderType == ShaderType.FACE_TINT)
            {
                if (r.UserVersion == 12 && r.UserVersion2 == 155)
                {
                    skinTintColor = r.ReadVector3();
                    skinTintAlpha = r.ReadSingle();
                }
            }
            if (skyrimShaderType == ShaderType.SKIN_TINT)
            {
                if (r.UserVersion == 12 && r.UserVersion2 == 155)
                {
                    hairTintColor = r.ReadVector3();
                }

                if (r.UserVersion == 12 && r.UserVersion2 <= 139)
                {
                    skinTintColor = r.ReadVector3();
                }

                if (r.UserVersion == 12 && r.UserVersion2 >= 130 && r.UserVersion <= 139)
                {
                    skinTintAlpha = r.ReadSingle();
                }
            }
            if (skyrimShaderType == ShaderType.HAIR_TINT)
            {
                if (r.UserVersion == 12 && r.UserVersion2 <= 139)
                {
                    hairTintColor = r.ReadVector3();
                }
            }
            if (skyrimShaderType == ShaderType.PARALLAX_OCC_MATERIAL)
            {
                maxPasses = r.ReadSingle();
                scale = r.ReadSingle();
            }
            if (skyrimShaderType == ShaderType.MULTILAYER_PARALLAX)
            {
                parallaxInnerLayerThickness = r.ReadSingle();
                parallaxRefractionScale = r.ReadSingle();
                parallaxInnerLayerTextureScale = r.ReadVector2();
                parallaxEnvmapStrength = r.ReadSingle();
            }
            if (skyrimShaderType == ShaderType.SPARKLE_SNOW)
            {
                sparkleParameters = r.ReadVector4();
            }
            if (skyrimShaderType == ShaderType.EYE_ENVMAP)
            {
                eyeCubemapScale = r.ReadSingle();
                leftEyeReflectionCenter = r.ReadVector3();
                rightEyeReflectionCenter = r.ReadVector3();
            }


        }
    }
    public class BSTextureArray : NiObject
    {
        public uint numTextures;
        public string[] textures;

        public override void Read(NifReader r)
        {
            base.Read(r);
            numTextures = r.ReadUInt32();
            textures = r.ReadString4bArr(numTextures);
        }
    }
    public class BSLightingShaderPropertyFloatController : NiFloatInterpController
    {
        public LightingShaderControlledVariable targetVariable;

        public override void Read(NifReader r)
        {
            base.Read(r);
            targetVariable = (LightingShaderControlledVariable)r.ReadUInt32();
        }
    }
    public class BSLightingShaderPropertyColorController : NiFloatInterpController
    {
        public LightingShaderControlledColor targetColor;

        public override void Read(NifReader r)
        {
            base.Read(r);
            targetColor = (LightingShaderControlledColor)r.ReadUInt32();
        }
    }
    public class BSLightingShaderPropertyUShortController : NiFloatInterpController
    {
        public uint typeOfControlledVariable;

        public override void Read(NifReader r)
        {
            base.Read(r);
            typeOfControlledVariable = r.ReadUInt32();
        }
    }
    public class BSSkyShaderProperty : NiProperty
    {
        public enum SkyObjectType : uint //Skyrim, sets what sky function this object fulfills in BSSkyShaderProperty.
        {
            BSSM_SKY_TEXTURE = 0, /*!< BSSM_Sky_Texture */
            BSSM_SKY_SUNGLARE = 1, /*!< BSSM_Sky_Sunglare */
            BSSM_SKY = 2, /*!< BSSM_Sky */
            BSSM_SKY_CLOUDS = 3, /*!< BSSM_Sky_Clouds */
            BSSM_SKY_STARS = 5, /*!< BSSM_Sky_Stars */
            BSSM_SKY_MOON_STARS_MASK = 7, /*!< BSSM_Sky_Moon_Stars_Mask */
        }

        public SkyrimShaderPropertyFlags1 shaderFlags1;
        public SkyrimShaderPropertyFlags2 shaderFlags2;
        public Vector2 uvOffset; //Offset UVs. Seems to be unused, but it fits with the other Skyrim shader properties.
        public Vector2 uvScale; //Offset UV Scale to repeat tiling textures, see above.
        public string sourceTexture; //points to an external texture.
        public SkyObjectType skyObjectType; //Sky Object Type

        public override void Read(NifReader r)
        {
            base.Read(r);
            shaderFlags1 = (SkyrimShaderPropertyFlags1)r.ReadUInt32();
            shaderFlags2 = (SkyrimShaderPropertyFlags2)r.ReadUInt32();
            uvOffset = r.ReadVector2();
            uvScale = r.ReadVector2();
            sourceTexture = r.ReadString4bLen();
            skyObjectType = (SkyObjectType)r.ReadUInt32();
        }
    }
    public class BSWaterShaderProperty : NiProperty
    {
        [Flags] public enum SkyrimWaterShaderFlags : byte
        {
            SWSF1_UNKNOWN0 = 1, /*!< Unknown */
            SWSF1_BYPASS_REFRACTION_MAP = 2, /*!< Bypasses refraction map when set to 1 */
            SWSF1_WATER_TOGGLE = 4, /*!< Main water Layer on/off */
            SWSF1_UNKNOWN3 = 8, /*!< Unknown */
            SWSF1_UNKNOWN4 = 16, /*!< Unknown */
            SWSF1_UNKNOWN5 = 32, /*!< Unknown */
            SWSF1_HIGHLIGHT_LAYER_TOGGLE = 64, /*!< Reflection layer 2 on/off. (is this scene reflection?) */
            SWSF1_ENABLED = 128, /*!< Water layer on/off */
        }

        public SkyrimShaderPropertyFlags1 shaderFlags1; //Skyrim Shader Flags for setting render/shader options.
        public SkyrimShaderPropertyFlags2 shaderFlags2; //Skyrim Shader Flags for setting render/shader options.
        public Vector2 uvOffset; //Offset UVs
        public Vector2 uvScale; //Offset UV Scale to repeat tiling textures, see above.
        public SkyrimWaterShaderFlags waterShaderFlags; //Defines attributes for the water shader (will use SkyrimWaterShaderFlags)
        public byte waterDirection; //A bitflag, only the first/second bit controls water flow positive or negative along UVs.
        public ushort unknownShort3; //Unknown, flag?

        public override void Read(NifReader r)
        {
            base.Read(r);
            shaderFlags1 = (SkyrimShaderPropertyFlags1)r.ReadUInt32();
            shaderFlags2 = (SkyrimShaderPropertyFlags2)r.ReadUInt32();
            uvOffset = r.ReadVector2();
            uvScale = r.ReadVector2();
            waterShaderFlags = (SkyrimWaterShaderFlags)r.ReadByte();
            waterDirection = r.ReadByte();
            unknownShort3 = r.ReadUInt16();
        }
    }
    public class BSEffectShaderProperty : NiProperty
    {
        public SkyrimShaderPropertyFlags1 shaderFlags1; //Skyrim Shader Flags for setting render/shader options.
        public SkyrimShaderPropertyFlags2 shaderFlags2; //Skyrim Shader Flags for setting render/shader options.
        public Vector2 uvOffset; //Offset UVs
        public Vector2 uvScale; //Offset UV Scale to repeat tiling textures, see above.
        public string sourceTexture; //points to an external texture.
        public uint textureClampMode; //How to handle texture borders. //(and something else??)
        public float falloffStartAngle;
        public float falloffStopAngle;
        public float falloffStartOpacity; //Texture will fade in within this proximity.
        public float falloffStopOpacity;
        public Vector4 emissiveColor; //Emissive color 
        public float emissiveMultiple; //Multipled Emissive Colors
        public float softFalloffDepth;
        public string greyscaleTexture; //points to an external texture.

        public string envMapTexture;
        public string normalTexture;
        public string envMaskTexture;
        public float envMapScale;
        public BSShaderType shaderType;
        public uint numSF1;
        public uint numSF2;
        public uint[] SF1;
        public uint[] SF2;
        public float refractionPower;
        public string reflectanceTexture;
        public string lightingTexture;
        public Vector3 emittanceColor;
        public string emitGradientTexture;
        public float lumEmittance;
        public float exposureOffset;
        public float finalExposureMin;
        public float finalExposureMax;

        public override void Read(NifReader r)
        {
            base.Read(r);

            if (r.UserVersion == 12 && r.UserVersion2 == 155 && name != null)
            {
                return;
            }

            if (r.UserVersion2 > 130)
            {
                if (r.UserVersion2 == 155)
                {
                    shaderType = (BSShaderType)r.ReadUInt32();
                }

                if (r.UserVersion2 >= 132)
                {
                    numSF1 = r.ReadUInt32();
                }
                if (r.UserVersion2 >= 152)
                {
                    numSF2 = r.ReadUInt32();
                }

                if (r.UserVersion2 >= 132)
                {
                    SF1 = r.ReadUints(numSF1);
                }
                if (r.UserVersion2 >= 152)
                {
                    SF2 = r.ReadUints(numSF2);
                }

                if (r.UserVersion2 >= 132)
                {
                    uvOffset = r.ReadVector2();
                    uvScale = r.ReadVector2();
                }
            }
            else
            {
                shaderFlags1 = (SkyrimShaderPropertyFlags1)r.ReadUInt32();
                shaderFlags2 = (SkyrimShaderPropertyFlags2)r.ReadUInt32();
                uvOffset = r.ReadVector2();
                uvScale = r.ReadVector2();
            }

            sourceTexture = r.ReadString4bLen();
            textureClampMode = r.ReadUInt32();
            falloffStartAngle = r.ReadSingle();
            falloffStopAngle = r.ReadSingle();
            falloffStartOpacity = r.ReadSingle();
            falloffStopOpacity = r.ReadSingle();

            if (r.UserVersion == 12 && r.UserVersion2 == 155)
            {
                refractionPower = r.ReadSingle();
            }

            emissiveColor = r.ReadVector4();
            emissiveMultiple = r.ReadSingle();
            softFalloffDepth = r.ReadSingle();
            greyscaleTexture = r.ReadString4bLen();

            if (r.UserVersion == 12 && r.UserVersion2 >= 130)
            {
                envMapTexture = r.ReadString4bLen();
                normalTexture = r.ReadString4bLen();
                envMaskTexture = r.ReadString4bLen();
                envMapScale = r.ReadSingle();
            }

            if (r.UserVersion == 12 && r.UserVersion2 >= 155)
            {
                reflectanceTexture = r.ReadString4bLen();
                lightingTexture = r.ReadString4bLen();
                emittanceColor = r.ReadVector3();
                emitGradientTexture = r.ReadString4bLen();

                lumEmittance = r.ReadSingle();
                exposureOffset = r.ReadSingle();
                finalExposureMin = r.ReadSingle();
                finalExposureMax = r.ReadSingle();
            }
        }
    }
    public class BSEffectShaderPropertyFloatController : NiFloatInterpController
    {
        public EffectShaderControlledVariable targetVariable;

        public override void Read(NifReader r)
        {
            base.Read(r);
            targetVariable = (EffectShaderControlledVariable)r.ReadUInt32();
        }
    }
    public class BSEffectShaderPropertyColorController : NiFloatInterpController
    {
        public EffectShaderControlledColor targetColor;

        public override void Read(NifReader r)
        {
            base.Read(r);
            targetColor = (EffectShaderControlledColor)r.ReadUInt32();
        }
    }
    public class BSBound : NiExtraData
    {
        public Vector3 center; //Center of the bounding box.
        public Vector3 dimensions; //Dimensions of the bounding box from center.

        public override void Read(NifReader r)
        {
            base.Read(r);
            center = r.ReadVector3();
            dimensions = r.ReadVector3();
        }
    }
    public class BSFurnitureMarker : NiExtraData
    {
        public uint numPositions; //Number of positions.
        public FurniturePosition[] positions; //Unknown. Probably has something to do with the furniture positions?

        public override void Read(NifReader r)
        {
            base.Read(r);
            numPositions = r.ReadUInt32();
            positions = r.ReadNifArray<FurniturePosition>(numPositions);
        }
    }
    public class BSFurnitureMarkerNode : BSFurnitureMarker
    { }
    public class BSWindModifier : NiPSysModifier
    {
        public float strength; //The amount of force wind will have on particles.

        public override void Read(NifReader r)
        {
            base.Read(r);
            strength = r.ReadSingle();
        }
    }
    public class BSPSysArrayEmitter : NiPSysVolumeEmitter
    { }
    public class BSParentVelocityModifier : NiPSysModifier
    {
        public float damping; //Amount of blending?

        public override void Read(NifReader r)
        {
            base.Read(r);
            damping = r.ReadSingle();
        }
    }
    public class BSKeyframeController : NiKeyframeController
    {
        public NiPtr<NiKeyframeData> data2; //A link to more keyframe data. 

        public override void Read(NifReader r)
        {
            base.Read(r);
            data2 = r.ReadPtr<NiKeyframeData>();
        }
    }
    public class BSAnimNotes : NiObject
    {
        public short unknownShort1;

        public override void Read(NifReader r)
        {
            base.Read(r);
            unknownShort1 = r.ReadInt16();
        }
    }
    public class BSFadeNode : NiNode
    { }
    public class BSTreeNode : NiNode
    {
        public uint numBones1;
        public NiPtr<NiNode>[] bones1;
        public uint numBones2;
        public NiPtr<NiNode>[] bones;

        public override void Read(NifReader r)
        {
            base.Read(r);
            numBones1 = r.ReadUInt32();
            bones1 = r.ReadPtrArr<NiNode>(numBones1);
            numBones2 = r.ReadUInt32();
            bones = r.ReadPtrArr<NiNode>(numBones2);
        }
    }
    public class BSBlastNode : NiNode
    {
        public byte unknownByte1;
        public short unknownShort2;

        public override void Read(NifReader r)
        {
            base.Read(r);
            unknownByte1 = r.ReadByte();
            unknownShort2 = r.ReadInt16();
        }
    }
    public class BSDamageStage : NiNode
    {
        public byte unknownByte1;
        public short unknownShort2;

        public override void Read(NifReader r)
        {
            base.Read(r);
            unknownByte1 = r.ReadByte();
            unknownShort2 = r.ReadInt16();
        }
    }
    public class BSInvMarker : NiExtraData
    {
        /*!
         * Orientation marker for Skyrim's inventory view.
         *  How to show the nif in the player's inventory.
         *  Typically attached to the root node of the nif tree.
         *  If not present, then Skyrim will still show the nif in inventory,
         *  using the default values.
         *  Name should be 'INV' (without the quotes).
         *  For rotations, a short of "4712" appears as "4.712" but "959" appears as
         * "0.959"  meshes\weapons\daedric\daedricbowskinned.nif
         */

        public ushort rotationX;
        public ushort rotationY;
        public ushort rotationZ;
        public float zoom;

        public override void Read(NifReader r)
        {
            base.Read(r);
            rotationX = r.ReadUInt16();
            rotationY = r.ReadUInt16();
            rotationZ = r.ReadUInt16();
            zoom = r.ReadSingle();
        }
    }
    public class BSTriShape : NiAVObject
    {
        /*
	<compound name="BSVertexData" versions="#SSE# #FO4# #F76#">
		<field name="Vertex" type="Vector3" cond="(#ARG# #BITAND# 0x401) == 0x401" />
		<field name="Bitangent X" type="float" cond="(#ARG# #BITAND# 0x411) == 0x411" />
		<field name="Unused W" type="uint" cond="(#ARG# #BITAND# 0x411) == 0x401" />
		<field name="Vertex" type="HalfVector3" cond="(#ARG# #BITAND# 0x401) == 0x1" />
		<field name="Bitangent X" type="hfloat" cond="(#ARG# #BITAND# 0x411) == 0x11" />
		<field name="Unused W" type="ushort" cond="(#ARG# #BITAND# 0x411) == 0x1" />
		<field name="UV" type="HalfTexCoord" cond="#ARG# #BITAND# 0x2" />
		<field name="Normal" type="ByteVector3" cond="#ARG# #BITAND# 0x8" />
		<field name="Bitangent Y" type="byte" cond="#ARG# #BITAND# 0x8" />
		<field name="Tangent" type="ByteVector3" cond="(#ARG# #BITAND# 0x18) == 0x18" />
		<field name="Bitangent Z" type="byte" cond="(#ARG# #BITAND# 0x18) == 0x18" />
		<field name="Vertex Colors" type="ByteColor4" cond="#ARG# #BITAND# 0x20" />
		<field name="Bone Weights" type="hfloat" arr1="4" cond="#ARG# #BITAND# 0x40" />
		<field name="Bone Indices" type="byte" arr1="4" cond="#ARG# #BITAND# 0x40" />
		<field name="Eye Data" type="float" cond="#ARG# #BITAND# 0x100" />
	</compound>
	<compound name="BSVertexDataSSE" versions="#SSE# #FO4#">
		<field name="Vertex" type="Vector3" cond="#ARG# #BITAND# 0x1" />
		<field name="Bitangent X" type="float" cond="(#ARG# #BITAND# 0x11) == 0x11" />
		<field name="Unused W" type="uint" cond="(#ARG# #BITAND# 0x11) == 0x1" />
		<field name="UV" type="HalfTexCoord" cond="#ARG# #BITAND# 0x2" />
		<field name="Normal" type="ByteVector3" cond="#ARG# #BITAND# 0x8" />
		<field name="Bitangent Y" type="byte" cond="#ARG# #BITAND# 0x8" />
		<field name="Tangent" type="ByteVector3" cond="(#ARG# #BITAND# 0x18) == 0x18" />
		<field name="Bitangent Z" type="byte" cond="(#ARG# #BITAND# 0x18) == 0x18" />
		<field name="Vertex Colors" type="ByteColor4" cond="#ARG# #BITAND# 0x20" />
		<field name="Bone Weights" type="hfloat" arr1="4" cond="#ARG# #BITAND# 0x40" />
		<field name="Bone Indices" type="byte" arr1="4" cond="#ARG# #BITAND# 0x40" />
		<field name="Eye Data" type="float" cond="#ARG# #BITAND# 0x100" />
	</compound>
    <niobject name="BSTriShape" inherit="NiAVObject" module="BSMain" versions="#SSE# #FO4# #F76#">
        Fallout 4 Tri Shape
        <field name="Bounding Sphere" type="NiBound" />
        <field name="Bound Min Max" type="float" arr1="6" vercond="#BS_F76#" />
        <field name="Skin" type="Ref" template="NiObject" />
        <field name="Shader Property" type="Ref" template="BSShaderProperty" />
        <field name="Alpha Property" type="Ref" template="NiAlphaProperty" />
        <field name="Vertex Desc" type="BSVertexDesc" />
        <field name="Num Triangles" type="uint" vercond="#BS_GTE_FO4#" />
        <field name="Num Triangles" type="ushort" vercond="#NI_BS_LT_FO4#" />
        <field name="Num Vertices" type="ushort" />
        <field name="Data Size" type="uint" calc="((Vertex Desc #BITAND# 0xF) #MUL# Num Vertices #MUL# 4) #ADD# (Num Triangles #MUL# 6)" />
        <field name="Vertex Data" type="BSVertexData" arr1="Num Vertices" arg="Vertex Desc #RSH# 44" cond="Data Size #GT# 0" vercond="#BS_GTE_FO4#" />
        <field name="Vertex Data" type="BSVertexDataSSE" arr1="Num Vertices" arg="Vertex Desc #RSH# 44" cond="Data Size #GT# 0" vercond="#BS_SSE#" />
        <field name="Triangles" type="Triangle" arr1="Num Triangles" cond="Data Size #GT# 0" />
        <field name="Particle Data Size" type="uint" calc="(Num Vertices #MUL# 6) #ADD# (Num Triangles #MUL# 3)" vercond="#BS_SSE#" />
        <field name="Particle Vertices" type="HalfVector3" arr1="Num Vertices" cond="Particle Data Size #GT# 0" vercond="#BS_SSE#" />
        <field name="Particle Normals" type="HalfVector3" arr1="Num Vertices" cond="Particle Data Size #GT# 0" vercond="#BS_SSE#" />
        <field name="Particle Triangles" type="Triangle" arr1="Num Triangles" cond="Particle Data Size #GT# 0" vercond="#BS_SSE#" />
    </niobject>
         */

        public Vector4 boundingSphere;
        public BoundingBox boundingBox2;
        public NiPtr<NiObject> skin;
        public NiPtr<NiProperty> shaderProperty;
        public NiPtr<NiAlphaProperty> alphaProperty;
        public BSVertexDesc vertexDesc;
        public uint numTriangles;
        public ushort numVertices;
        public uint dataSize;
        public byte[] vertexData;
        public ushort[] indexData;
        public uint particleDataSize;
        public byte[] particleVertexData;
        public ushort[] particleIndexData;

        public override void Read(NifReader r)
        {
            base.Read(r);
            boundingSphere = r.ReadVector4();
            if ((r.Version == NiFileVersion.V20_3_0_9) && ((r.UserVersion == 0x20000) || (r.UserVersion == 0x30000)))
            { }//TODO: extra data for div2 files
            if (r.UserVersion2 == 155)//FO76
            {
                boundingBox2.Minimum = r.ReadVector3();
                boundingBox2.Maximum = r.ReadVector3();
            }
            skin = r.ReadPtr<NiObject>();
            shaderProperty = r.ReadPtr<NiProperty>();
            alphaProperty = r.ReadPtr<NiAlphaProperty>();
            vertexDesc = r.ReadUInt64();

            if (r.UserVersion >= 12 && r.UserVersion2 < 130)
            {
                numTriangles = r.ReadUInt16();
            }
            else
            {
                numTriangles = r.ReadUInt32();
            }

            numVertices = r.ReadUInt16();
            dataSize = r.ReadUInt32();
            if (dataSize > 0)
            {
                if (dataSize != ((vertexDesc.Stride * numVertices) + (numTriangles * 6)))
                { }
                vertexData = r.ReadBytes(vertexDesc.Stride * numVertices);
                indexData = r.ReadUshorts(numTriangles * 3);
            }
            if (r.UserVersion == 12 && r.UserVersion2 == 100)//SSE
            {
                particleDataSize = r.ReadUInt32();
                if (particleDataSize > 0)
                {
                    if (particleDataSize != ((numVertices * 6) + (numTriangles * 3)))
                    { }
                    particleVertexData = r.ReadBytes(numVertices * 12); //2x arrays of Half3, positions and normals
                    particleIndexData = r.ReadUshorts(numTriangles * 3);
                }
            }
        }
    }
    public class BSLODTriShape : NiTriBasedGeom
    {
        public uint level0Size;
        public uint level1Size;
        public uint level2Size;

        public override void Read(NifReader r)
        {
            base.Read(r);
            level0Size = r.ReadUInt32();
            level1Size = r.ReadUInt32();
            level2Size = r.ReadUInt32();
        }
    }
    public class BSMeshLODTriShape : BSTriShape
    {
        public uint level0Size;
        public uint level1Size;
        public uint level2Size;

        public override void Read(NifReader r)
        {
            base.Read(r);
            level0Size = r.ReadUInt32();
            level1Size = r.ReadUInt32();
            level2Size = r.ReadUInt32();
        }
    }
    public class BSDynamicTriShape : BSTriShape
    {
        public uint dynamicDataSize;
        public Vector4[] dynamicVertexData;

        public override void Read(NifReader r)
        {
            base.Read(r);
            dynamicDataSize = r.ReadUInt32();
            dynamicVertexData = r.ReadVector4s(dynamicDataSize / 16);
        }
    }
    public class BSSubIndexTriShape : BSTriShape
    {
        /*
        <niobject name="BSSubIndexTriShape" inherit="BSTriShape" module="BSMain" versions="#SSE# #FO4# #F76#">
            Fallout 4 Sub-Index Tri Shape
		    <field name="Num Primitives" type="uint" calc="#LEN[Triangles]#" vercond="#BS_GTE_FO4#" cond="Data Size #GT# 0" />
		    <field name="Num Segments" type="uint" vercond="#BS_GTE_FO4#" cond="Data Size #GT# 0" />
		    <field name="Total Segments" type="uint" vercond="#BS_GTE_FO4#" cond="Data Size #GT# 0" />
		    <field name="Segment" type="BSGeometrySegmentData" vercond="#BS_GTE_FO4#" arr1="Num Segments" cond="Data Size #GT# 0" />
		    <field name="Segment Data" type="BSGeometrySegmentSharedData" vercond="#BS_GTE_FO4#" cond="(Num Segments #LT# Total Segments) #AND# (Data Size #GT# 0)" />
		    <field name="Num Segments" type="uint" vercond="#BS_SSE#" />
		    <field name="Segment" type="BSGeometrySegmentData" vercond="#BS_SSE#" arr1="Num Segments" />
        </niobject>
         */
        public uint numPrimitives;
        public uint numSegments;
        public uint totalSegments;
        public BSGeometrySegmentData[] segments;
        public BSGeometrySegmentSharedData segmentData;


        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.UserVersion2 >= 130)
            {
                if (dataSize > 0)
                {
                    numPrimitives = r.ReadUInt32();
                    numSegments = r.ReadUInt32();
                    totalSegments = r.ReadUInt32();
                    segments = r.ReadNifArray<BSGeometrySegmentData>(numSegments);
                    if (numSegments < totalSegments)
                    {
                        segmentData = r.ReadNif<BSGeometrySegmentSharedData>();
                    }
                }
            }
            else if (r.UserVersion2 == 100)
            {
                numSegments = r.ReadUInt32();
                segments = r.ReadNifArray<BSGeometrySegmentData>(numSegments);
            }
            else
            { }//shouldn't be here
        }
    }
    public class BSValueNode : NiNode
    {
        public int value;
        public byte unknownByte2;

        public override void Read(NifReader r)
        {
            base.Read(r);
            value = r.ReadInt32();
            unknownByte2 = r.ReadByte();
        }
    }
    public class BSOrderedNode : NiNode
    {
        public Vector4 alphaSortBound;
        public byte isStaticBound;

        public override void Read(NifReader r)
        {
            base.Read(r);
            alphaSortBound = r.ReadVector4();
            isStaticBound = r.ReadByte();
        }
    }
    public class BSDismemberSkinInstance : NiSkinInstance
    {
        public uint numPartitions;
        public BodyPartList[] partitions;

        public override void Read(NifReader r)
        {
            base.Read(r);
            numPartitions = r.ReadUInt32();
            partitions = r.ReadNifArray<BodyPartList>(numPartitions);
        }
    }
    public class BSPSysLODModifier : NiPSysModifier
    {
        public float unknownFloat1;
        public float unknownFloat2;
        public float unknownFloat3;
        public float unknownFloat4;

        public override void Read(NifReader r)
        {
            base.Read(r);
            unknownFloat1 = r.ReadSingle();
            unknownFloat2 = r.ReadSingle();
            unknownFloat3 = r.ReadSingle();
            unknownFloat4 = r.ReadSingle();
        }
    }
    public class BSPSysScaleModifier : NiPSysModifier
    {
        public uint numFloats;
        public float[] floats;

        public override void Read(NifReader r)
        {
            base.Read(r);
            numFloats = r.ReadUInt32();
            floats = r.ReadFloats(numFloats);
        }
    }
    public class BSPSysSubTexModifier : NiPSysModifier
    {
        public uint startFrame; //Starting frame/position on atlas
        public float startFrameFudge; //Random chance to start on a different frame?
        public float endFrame; //Ending frame/position on atlas
        public float loopStartFrame; //Frame to start looping
        public float loopStartFrameFudge;
        public float frameCount;
        public float frameCountFudge;

        public override void Read(NifReader r)
        {
            base.Read(r);
            startFrame = r.ReadUInt32();
            startFrameFudge = r.ReadSingle();
            endFrame = r.ReadSingle();
            loopStartFrame = r.ReadSingle();
            loopStartFrameFudge = r.ReadSingle();
            frameCount = r.ReadSingle();
            frameCountFudge = r.ReadSingle();
        }
    }
    public class BSPSysSimpleColorModifier : NiPSysModifier
    {
        public float fadeInPercent;
        public float fadeOutPercent;
        public float color1EndPercent;
        public float color1StartPercent;
        public float color2EndPercent;
        public float color2StartPercent;
        public Vector4 color1;
        public Vector4 color2;
        public Vector4 color3;
        public short[] unknownShorts;

        public override void Read(NifReader r)
        {
            base.Read(r);
            fadeInPercent = r.ReadSingle();
            fadeOutPercent = r.ReadSingle();
            color1EndPercent = r.ReadSingle();
            color1StartPercent = r.ReadSingle();
            color2EndPercent = r.ReadSingle();
            color2StartPercent = r.ReadSingle();
            color1 = r.ReadVector4();
            color2 = r.ReadVector4();
            color3 = r.ReadVector4();

            if (r.UserVersion2 == 155)
            {
                unknownShorts = r.ReadShorts(26);
            }
        }
    }
    public class BSPSysInheritVelocityModifier : NiPSysModifier
    {
        public uint unknownInt1;
        public float unknownFloat1;
        public float unknownFloat2;
        public float unknownFloat3;

        public override void Read(NifReader r)
        {
            base.Read(r);
            unknownInt1 = r.ReadUInt32();
            unknownFloat1 = r.ReadSingle();
            unknownFloat2 = r.ReadSingle();
            unknownFloat3 = r.ReadSingle();
        }
    }
    public class BSPSysStripUpdateModifier : NiPSysModifier
    {
        public float updateDeltaTime;

        public override void Read(NifReader r)
        {
            base.Read(r);
            updateDeltaTime = r.ReadSingle();
        }
    }
    public class BSPSysRecycleBoundModifier : NiPSysModifier
    {
        public Vector3 unkMin;
        public Vector3 unkMax;
        public uint unknownInt1;

        public override void Read(NifReader r)
        {
            base.Read(r);
            unkMin = r.ReadVector3();
            unkMax = r.ReadVector3();
            unknownInt1 = r.ReadUInt32();
        }
    }
    public class BSPSysHavokUpdateModifier : NiPSysModifier
    {
        public uint numNodes;
        public NiPtr<NiNode>[] nodes; //Group of target NiNodes?
        public NiPtr<NiPSysModifier> modifier;

        public override void Read(NifReader r)
        {
            base.Read(r);
            numNodes = r.ReadUInt32();
            nodes = r.ReadPtrArr<NiNode>(numNodes);
            modifier = r.ReadPtr<NiPSysModifier>();
        }
    }
    public class BSPSysMultiTargetEmitterCtlr : NiPSysModifierCtlr
    {
        public NiPtr<NiPSysEmitterCtlrData> data; //This controller's data
        public NiPtr<NiInterpolator> visibilityInterpolator; //Links to a bool interpolator. Controls emitter's visibility status?
        public short unknownShort1;
        public int unknownInt1;

        public override void Read(NifReader r)
        {
            base.Read(r);
            if (r.Version <= NiFileVersion.V10_1_0_0)
            {
                data = r.ReadPtr<NiPSysEmitterCtlrData>();
            }
            if (r.Version >= NiFileVersion.V10_2_0_0)
            {
                visibilityInterpolator = r.ReadPtr<NiInterpolator>();
            }
            unknownShort1 = r.ReadInt16();
            unknownInt1 = r.ReadInt32();
        }
    }
    public class BSStripPSysData : NiPSysData
    {
        public short unknownShort5;
        public byte unknownByte6;
        public int unknownInt7;
        public float unknownFloat8;

        public override void Read(NifReader r)
        {
            base.Read(r);
            unknownShort5 = r.ReadInt16();
            unknownByte6 = r.ReadByte();
            unknownInt7 = r.ReadInt32();
            unknownFloat8 = r.ReadSingle();
        }
    }
    public class BSStripParticleSystem : NiParticleSystem
    { }
    public class BSMasterParticleSystem : NiNode
    {
        public ushort maxEmitterObjects;
        public uint numParticleSystems;
        public NiPtr<NiAVObject>[] particleSystems;

        public override void Read(NifReader r)
        {
            base.Read(r);
            maxEmitterObjects = r.ReadUInt16();
            numParticleSystems = r.ReadUInt32();
            particleSystems = r.ReadPtrArr<NiAVObject>(numParticleSystems);
        }
    }
    public class BSLeafAnimNode : NiNode
    { }
    public class BSMultiBoundNode : NiNode
    {
        public NiPtr<BSMultiBound> multiBound;
        public uint unknownInt;

        public override void Read(NifReader r)
        {
            base.Read(r);
            multiBound = r.ReadPtr<BSMultiBound>();
            if ((r.Version >= NiFileVersion.V20_2_0_7) && (r.UserVersion >= 12))
            {
                unknownInt = r.ReadUInt32();
            }
        }
    }
    public class BSMultiBound : NiObject
    {
        public NiPtr<BSMultiBoundData> data;

        public override void Read(NifReader r)
        {
            base.Read(r);
            data = r.ReadPtr<BSMultiBoundData>();
        }
    }
    public class BSMultiBoundData : NiObject
    { }
    public class BSMultiBoundOBB : BSMultiBoundData
    {
        public Vector3 center; //Center of the box.
        public Vector3 size; //Size of the box along each axis.
        public Matrix3x3 rotation; //Rotation of the bounding box.

        public override void Read(NifReader r)
        {
            base.Read(r);
            center = r.ReadVector3();
            size = r.ReadVector3();
            rotation = r.ReadMatrix3x3();
        }
    }
    public class BSMultiBoundAABB : BSMultiBoundData
    {
        public Vector3 position; //Position of the AABB's center
        public Vector3 extent; //Extent of the AABB in all directions

        public override void Read(NifReader r)
        {
            base.Read(r);
            position = r.ReadVector3();
            extent = r.ReadVector3();
        }
    }
    public class BSBoneLODExtraData : NiExtraData
    {
        public class BoneLOD : INifReadable
        {
            public uint distance; //Distance to cull?
            public string boneName; //The bones name

            public void Read(NifReader r)
            {
                distance = r.ReadUInt32();
                boneName = r.ReadIndexString();
            }
        }

        public uint bonelodCount; //Number of bone entries
        public BoneLOD[] bonelodInfo; //Bone Entry

        public override void Read(NifReader r)
        {
            base.Read(r);
            bonelodCount = r.ReadUInt32();
            bonelodInfo = r.ReadNifArray<BoneLOD>(bonelodCount);
        }
    }
    public class BSLagBoneController : NiTimeController
    {
        public float linearVelocity; //How long it takes to rotate about an actor back to rest position.
        public float linearRotation; //How the bone lags rotation
        public float maximumDistance; //How far bone will tail an actor.

        public override void Read(NifReader r)
        {
            base.Read(r);
            linearVelocity = r.ReadSingle();
            linearRotation = r.ReadSingle();
            maximumDistance = r.ReadSingle();
        }
    }
    public class BSDecalPlacementVectorExtraData : NiExtraData
    {
        public class DecalVectorArray : INifReadable
        {
            public ushort numVectors; //Number of sets
            public Vector3[] points; //Vector XYZ coords
            public Vector3[] normals; //Vector Normals

            public void Read(NifReader r)
            {
                numVectors = r.ReadUInt16();
                points = r.ReadVector3s(numVectors);
                normals = r.ReadVector3s(numVectors);
            }
        }

        public float unknownFloat1; //Unknown
        public ushort numVectorBlocks; //Number of groups
        public DecalVectorArray[] vectorBlocks; //Number of Blocks

        public override void Read(NifReader r)
        {
            base.Read(r);
            unknownFloat1 = r.ReadSingle();
            numVectorBlocks = r.ReadUInt16();
            vectorBlocks = r.ReadNifArray<DecalVectorArray>(numVectorBlocks);
        }
    }
    public class BSNiAlphaPropertyTestRefController : NiAlphaController
    { }
    public class BSProceduralLightningController : NiFloatInterpController //Skyrim, Paired with dummy TriShapes, this controller generates lightning shapes for special effects. First interpolator controls Generation.
    {
        public NiPtr<NiInterpolator> interpolator2_Mutation; //References interpolator for Mutation of strips
        public NiPtr<NiInterpolator> interpolator3;
        public NiPtr<NiInterpolator> interpolator4;
        public NiPtr<NiInterpolator> interpolator5;
        public NiPtr<NiInterpolator> interpolator6;
        public NiPtr<NiInterpolator> interpolator7;
        public NiPtr<NiInterpolator> interpolator8;
        public NiPtr<NiInterpolator> interpolator9_ArcOffset; //References interpolator for Amplitutde control. 0=straight, 50=wide
        public ushort unknownShort1;
        public ushort unknownShort2;
        public ushort unknownShort3;
        public float distanceWeight; //How far lightning will stretch to.
        public float float2;
        public float stripWidth; //How wide the bolt will be
        public float fork; //Influences forking behavior
        public float float5;
        public byte byte1;
        public byte byte2;
        public byte byte3;
        public NiPtr<NiInterpolator> interpolator10_; //Unknown, unsure if this is actually another interpolator link.

        public override void Read(NifReader r)
        {
            base.Read(r);
            interpolator2_Mutation = r.ReadPtr<NiInterpolator>();
            interpolator3 = r.ReadPtr<NiInterpolator>();
            interpolator4 = r.ReadPtr<NiInterpolator>();
            interpolator5 = r.ReadPtr<NiInterpolator>();
            interpolator6 = r.ReadPtr<NiInterpolator>();
            interpolator7 = r.ReadPtr<NiInterpolator>();
            interpolator8 = r.ReadPtr<NiInterpolator>();
            interpolator9_ArcOffset = r.ReadPtr<NiInterpolator>();
            unknownShort1 = r.ReadUInt16();
            unknownShort2 = r.ReadUInt16();
            unknownShort3 = r.ReadUInt16();
            distanceWeight = r.ReadSingle();
            float2 = r.ReadSingle();
            stripWidth = r.ReadSingle();
            fork = r.ReadSingle();
            float5 = r.ReadSingle();
            byte1 = r.ReadByte();
            byte2 = r.ReadByte();
            byte3 = r.ReadByte();
            interpolator10_ = r.ReadPtr<NiInterpolator>();
        }
    }
    public class BSFrustumFOVController : NiTimeController
    {
        public NiPtr<NiFloatInterpolator> interpolator; //Frustum field of view animation interpolater and data.

        public override void Read(NifReader r)
        {
            base.Read(r);
            interpolator = r.ReadPtr<NiFloatInterpolator>();
        }
    }
    public class BSDistantObjectLargeRefExtraData : NiExtraData
    {
        public bool largeRef;

        public override void Read(NifReader r)
        {
            base.Read(r);
            largeRef = r.ReadBoolNi();
        }
    }
    public class BSConnectPoint : BSExtraData
    {
        public string root; //???????????
        public string variableName;
        public Vector4 rotation;
        public Vector3 translation;
        public float scale;

        public override void Read(NifReader r)
        {
            base.Read(r);

            root = r.ReadString4bLen();
            variableName = r.ReadString4bLen();
            rotation = r.ReadVector4();
            translation = r.ReadVector3();
            scale = r.ReadSingle();
        }
    }
    public class BSConnectPointParents : NiExtraData
    {
        public int numConnectPoints;
        public BSConnectPoint[] connectPoints;

        public override void Read(NifReader r)
        {
            base.Read(r);

            numConnectPoints = r.ReadInt32();
            connectPoints = new BSConnectPoint[numConnectPoints];

            for (int i = 0; i < numConnectPoints; i++)
            {
                var point = new BSConnectPoint();
                point.Read(r);
                connectPoints[i] = point;
            }
        }
    }
    public class BSConnectPointChildren : NiExtraData
    {
        public byte unkByte;
        public int numTargets;
        public string[] targets;

        public override void Read(NifReader r)
        {
            base.Read(r);

            unkByte = r.ReadByte();
            numTargets = r.ReadInt32();
            targets = r.ReadString4bArr((uint)numTargets);
        }
    }
    public class BoneData : INifReadable
    {
        public Vector3 center;
        public float radius;
        public Vector3 translation;
        public Matrix3x3 rotation; // must be invertible
        public float scale; // must be nonzero

        public void Read(NifReader r)
        {
            center = r.ReadVector3();
            radius = r.ReadSingle();
            translation = r.ReadVector3();
            rotation = r.ReadMatrix3x3();
            scale = r.ReadSingle();
        }
    }
    public class BSSkinBoneData : NiObject
    {
        public uint numBones;
        public BoneData[] boneXforms;

        public override void Read(NifReader r)
        {
            base.Read(r);

            numBones = r.ReadUInt32();
            boneXforms = r.ReadNifArray<BoneData>(numBones);
        }
    }
    public class BSSkinInstance : NiObject
    {
        public NiPtr<NiAVObject> target;
        public NiPtr<BSSkinBoneData> data;
        public uint numBones; //The number of node bones referenced as influences.
        public NiPtr<NiNode>[] bones; //List of all armature bones.

        public uint numScales;
        public Vector3[] scales;

        public override void Read(NifReader r)
        {
            base.Read(r);
            target = r.ReadPtr<NiAVObject>();
            data = r.ReadPtr<BSSkinBoneData>();
            numBones = r.ReadUInt32();
            bones = r.ReadPtrArr<NiNode>(numBones);//RAW PTRS?

            numScales = r.ReadUInt32();
            scales = r.ReadVector3s(numScales);
        }
    }
    public class BSPositionData : NiExtraData
    {
        public uint numData;
        public Half[] data;

        public override void Read(NifReader r)
        {
            base.Read(r);
            numData = r.ReadUInt32();
            data = new Half[numData];

            var shorts = r.ReadUshorts(numData);
            for (int i = 0; i < numData; i++)
            {
                data[i] = BufferUtil.GetUshortHalf(shorts[i]);
            }
        }
    }
    public class BSPackedCombinedSharedGeomDataExtra : NiExtraData
    {
        public BSVertexDesc vertexDesc;
        public uint numVertices;
        public uint numTriangles;
        public uint unkFlags1;
        public uint unkFlags2;
        public uint numData;
        public BSPackedGeomObject[] objects;
        public BSPackedGeomData[] data;

        public override void Read(NifReader r)
        {
            base.Read(r);

            vertexDesc = r.ReadUInt64();
            numVertices = r.ReadUInt32();
            numTriangles = r.ReadUInt32();
            unkFlags1 = r.ReadUInt32();
            unkFlags2 = r.ReadUInt32();
            numData = r.ReadUInt32();
            objects = r.ReadNifArray<BSPackedGeomObject>(numData);
            data = r.ReadNifArray<BSPackedGeomData>(numData);
        }
    }
    public class BSPackedGeomObject : INifReadable
    {
        public uint unkInt1;
        public uint objectHash;

        public void Read(NifReader r)
        {
            unkInt1 = r.ReadUInt32();
            objectHash = r.ReadUInt32();
        }
    }
    public class BSPackedGeomDataLOD : INifReadable
    {
        public uint triangleCount;
        public uint triangleOffset;

        public void Read(NifReader r)
        {
            triangleCount = r.ReadUInt32();
            triangleOffset = r.ReadUInt32();
        }
    }
    public class BSPackedGeomDataCombined : INifReadable
    {
        public float grayscaleToPaletteScale;
        public Matrix3x3 rotation;
        public Vector3 translation;
        public float scale;
        public Vector3 center;
        public float radius;

        public void Read(NifReader r)
        {
            grayscaleToPaletteScale = r.ReadSingle();
            rotation = r.ReadMatrix3x3();
            translation = r.ReadVector3();
            scale = r.ReadSingle();
            center = r.ReadVector3();
            radius = r.ReadSingle();
        }
    }
    public class BSPackedGeomData : INifReadable
    {
        public uint numVerts;
        public uint lodLevels;
        public BSPackedGeomDataLOD[] lod;
        public uint numCombined;
        public BSPackedGeomDataCombined[] combined;
        public uint unkInt1;
        public uint unkInt2;

        public void Read(NifReader r)
        {
            numVerts = r.ReadUInt32();
            lodLevels = r.ReadUInt32();
            lod = r.ReadNifArray<BSPackedGeomDataLOD>(lodLevels);
            numCombined = r.ReadUInt32();
            combined = r.ReadNifArray<BSPackedGeomDataCombined>(numCombined);
            unkInt1 = r.ReadUInt32();
            unkInt2 = r.ReadUInt32();
        }
    }
    public class BSEyeCenterExtraData : NiExtraData
    {
        public uint numData;
        public float[] data;

        public override void Read(NifReader r)
        {
            base.Read(r);
            numData = r.ReadUInt32();
            data = r.ReadFloats(numData);
        }
    }
    public class BSClothExtraData : BSExtraData
    {
        public uint numData;
        public byte[] data;

        public override void Read(NifReader r)
        {
            base.Read(r);
            numData = r.ReadUInt32();
            data = r.ReadBytes((int)numData);
        }
    }
    public struct DistantObjectInstancedPolygon
    {
        public Vector3 point1;
        public uint unknown1;
        public Vector3 point2;
        public uint unknown2;
        public Vector3 point3;
        public uint unknown3;
        public Vector3 position;
        public float unknown4;
    }
    public class DistantObjectInstancedGeometry : INifReadable
    {
        public uint unknown1;
        public ushort unknown2;
        public ushort unknown3;

        public int numPolygons;
        public DistantObjectInstancedPolygon[] polygons;

        public void Read(NifReader r)
        {
            unknown1 = r.ReadUInt32();
            unknown2 = r.ReadUInt16();
            unknown3 = r.ReadUInt16();

            numPolygons = r.ReadInt32();
            polygons = r.ReadStructs<DistantObjectInstancedPolygon>(numPolygons);
        }
    }
    public class DistantObjectInstancedModel : INifReadable
    {
        public uint unknown1;
        public string extension;
        public uint unknown2;
        public int numGeometries;
        public uint unknown3;
        public DistantObjectInstancedGeometry[] geometries;

        public void Read(NifReader r)
        {
            unknown1 = r.ReadUInt32();
            extension = r.ReadStringSizeOf(4);
            unknown2 = r.ReadUInt32();
            numGeometries = r.ReadInt32();
            unknown3 = r.ReadUInt32();

            geometries = new DistantObjectInstancedGeometry[numGeometries];
            for (int i = 0; i < numGeometries; i++)
            {
                geometries[i] = r.ReadNif<DistantObjectInstancedGeometry>();
            }
        }
    }
    public class DistantObjectInstancedTextures : INifReadable
    {
        public char hasTextureArrays;
        public int numTextureArrays;
        public BSTextureArray[] textureArrays;

        public void Read(NifReader r)
        {
            hasTextureArrays = r.ReadChar();
            if (hasTextureArrays != 0)
            {
                numTextureArrays = r.ReadInt32();
                textureArrays = new BSTextureArray[numTextureArrays];
                for (int i = 0; i < numTextureArrays; i++)
                {
                    textureArrays[i] = new BSTextureArray();
                    textureArrays[i].Read(r);
                }
            }
        }
    }
    public class BSDistantObjectInstancedNode : BSExtraData
    {
        public uint unknown1;
        public uint unknown2;
        public uint unknown3;
        public int unknown4;

        public ushort unknown5;
        public ushort unknown6;

        public Vector3 sector;
        public Vector2 unknown7;
        public Vector4 unknown8;
        public Vector4 unknown9;
        public Vector2 unknown10;

        public int unknown11;
        public uint unknown12;
        public uint unknown13;
        public uint unknown14;

        public int numModels;
        public DistantObjectInstancedModel[] models;

        public DistantObjectInstancedTextures texturesNotAlphaTested;
        public DistantObjectInstancedTextures texturesAlphaTested;
        public DistantObjectInstancedTextures texturesTranslucent;

        public override void Read(NifReader r)
        {
            base.Read(r);

            unknown1 = r.ReadUInt32();
            unknown2 = r.ReadUInt32();
            unknown3 = r.ReadUInt32();
            unknown4 = r.ReadInt32();

            unknown5 = r.ReadUInt16();
            unknown6 = r.ReadUInt16();

            sector = r.ReadVector3();
            unknown8 = r.ReadVector4();
            unknown9 = r.ReadVector4();
            unknown10 = r.ReadVector2();

            unknown11 = r.ReadInt32();
            unknown12 = r.ReadUInt32();
            unknown13 = r.ReadUInt32();
            unknown14 = r.ReadUInt32();

            numModels = r.ReadInt32();
            models = new DistantObjectInstancedModel[numModels];

            for (int i = 0; i < numModels; i++)
            {
                models[i] = r.ReadNif<DistantObjectInstancedModel>();
            }

            texturesNotAlphaTested = r.ReadNif<DistantObjectInstancedTextures>();
            texturesAlphaTested = r.ReadNif<DistantObjectInstancedTextures>();
            texturesTranslucent = r.ReadNif<DistantObjectInstancedTextures>();
        }
    }
    public enum ShaderType : uint //Values for configuring the shader type in a BSLightingShaderProperty
    {
        DEFAULT = 0, /*!< Default */
        ENVIRONMENT_MAP = 1, /*!< Enables EnvMap Mask(TS6), EnvMap Scale */
        GLOW_SHADER = 2, /*!< Enables Glow(TS3) */
        HEIGHTMAP = 3, /*!< Enables Height(TS4) */
        FACE_TINT = 4, /*!< Enables SubSurface(TS3), Detail(TS4), Tint(TS7) */
        SKIN_TINT = 5, /*!< Enables Skin Tint Color */
        HAIR_TINT = 6, /*!< Enables Hair Tint Color */
        PARALLAX_OCC_MATERIAL = 7, /*!< Enables Height(TS4), Max Passes, Scale.  Unused? */
        WORLD_MULTITEXTURE = 8, /*!< World Multitexture */
        WORLDMAP1 = 9, /*!< WorldMap1 */
        UNKNOWN_10 = 10, /*!< Unknown 10 */
        MULTILAYER_PARALLAX = 11, /*!< Enables EnvMap Mask(TS6), Layer(TS7), Parallax Layer Thickness, Parallax Refraction Scale, Parallax Inner Layer U Scale, Parallax Inner Layer V Scale, EnvMap Scale */
        UNKNOWN_12 = 12, /*!< Unknown 12 */
        WORLDMAP2 = 13, /*!< WorldMap2 */
        SPARKLE_SNOW = 14, /*!< Enables SparkleParams */
        WORLDMAP3 = 15, /*!< WorldMap3 */
        EYE_ENVMAP = 16, /*!< Enables EnvMap Mask(TS6), Eye EnvMap Scale */
        UNKNOWN_17 = 17, /*!< Unknown 17 */
        WORLDMAP4 = 18, /*!< WorldMap4 */
        WORLD_LOD_MULTITEXTURE = 19, /*!< World LOD Multitexture */
    }
    [Flags] public enum SkyrimShaderPropertyFlags1 : uint //Skyrim Shader Property Flags 1
    {
        SLSF1_SPECULAR = 1, /*!< Enables Specularity */
        SLSF1_SKINNED = 2, /*!< Required For Skinned Meshes. */
        SLSF1_TEMP_REFRACTION = 4, /*!< Unknown */
        SLSF1_VERTEX_ALPHA = 8, /*!< Enables using alpha component of vertex colors. */
        SLSF1_GREYSCALE_TO_PALETTECOLOR = 16, /*!< in EffectShaderProperty */
        SLSF1_GREYSCALE_TO_PALETTEALPHA = 32, /*!< in EffectShaderProperty */
        SLSF1_USE_FALLOFF = 64, /*!< Use Falloff value in EffectShaderProperty */
        SLSF1_ENVIRONMENT_MAPPING = 128, /*!< Environment mapping (uses Envmap Scale). */
        SLSF1_RECIEVE_SHADOWS = 256, /*!< Object can recieve shadows. */
        SLSF1_CAST_SHADOWS = 512, /*!< Can cast shadows */
        SLSF1_FACEGEN_DETAIL_MAP = 1024, /*!< Use a face detail map in the 4th texture slot. */
        SLSF1_PARALLAX = 2048, /*!< Unused? */
        SLSF1_MODEL_SPACE_NORMALS = 4096, /*!< Use Model space normals and an external Specular Map. */
        SLSF1_NON_PROJECTIVE_SHADOWS = 8192, /*!< Unknown. */
        SLSF1_LANDSCAPE = 16384, /*!< Unknown. */
        SLSF1_REFRACTION = 32768, /*!< Use normal map for refraction effect. */
        SLSF1_FIRE_REFRACTION = 65536, /*!< SLSF1_Fire_Refraction */
        SLSF1_EYE_ENVIRONMENT_MAPPING = 131072, /*!< Eye Environment Mapping (Must use the Eye shader and the model must be skinned) */
        SLSF1_HAIR_SOFT_LIGHTING = 262144, /*!< Keeps from going too bright under lights (hair shader only) */
        SLSF1_SCREENDOOR_ALPHA_FADE = 524288, /*!< SLSF1_Screendoor_Alpha_Fade */
        SLSF1_LOCALMAP_HIDE_SECRET = 1048576, /*!< Object and anything it is positioned above will not render on local map view. */
        SLSF1_FACEGEN_RGB_TINT = 2097152, /*!< Use tintmask for Face. */
        SLSF1_OWN_EMIT = 4194304, /*!< Provides its own emittance color. (will not absorb light/ambient color?) */
        SLSF1_PROJECTED_UV = 8388608, /*!< Used for decalling? */
        SLSF1_MULTIPLE_TEXTURES = 16777216, /*!< SLSF1_Multiple_Textures */
        SLSF1_REMAPPABLE_TEXTURES = 33554432, /*!< SLSF1_Remappable_Textures */
        SLSF1_DECAL = 67108864, /*!< SLSF1_Decal */
        SLSF1_DYNAMIC_DECAL = 134217728, /*!< SLSF1_Dynamic_Decal */
        SLSF1_PARALLAX_OCCLUSION = 268435456, /*!< SLSF1_Parallax_Occlusion */
        SLSF1_EXTERNAL_EMITTANCE = 536870912, /*!< SLSF1_External_Emittance */
        SLSF1_SOFT_EFFECT = 1073741824, /*!< SLSF1_Soft_Effect */
        SLSF1_ZBUFFER_TEST = 2147483648, /*!< ZBuffer Test (1=on) */
    }
    [Flags] public enum SkyrimShaderPropertyFlags2 : uint //Skyrim Shader Property Flags 2
    {
        SLSF2_ZBUFFER_WRITE = 1, /*!< Enables writing to the Z-Buffer */
        SLSF2_LOD_LANDSCAPE = 2, /*!< SLSF2_LOD_Landscape */
        SLSF2_LOD_OBJECTS = 4, /*!< SLSF2_LOD_Objects */
        SLSF2_NO_FADE = 8, /*!< SLSF2_No_Fade */
        SLSF2_DOUBLE_SIDED = 16, /*!< Double-sided rendering. */
        SLSF2_VERTEX_COLORS = 32, /*!< Has Vertex Colors. */
        SLSF2_GLOW_MAP = 64, /*!< Use Glow Map in the third texture slot. */
        SLSF2_ASSUME_SHADOWMASK = 128, /*!< SLSF2_Assume_Shadowmask */
        SLSF2_PACKED_TANGENT = 256, /*!< SLSF2_Packed_Tangent */
        SLSF2_MULTI_INDEX_SNOW = 512, /*!< SLSF2_Multi_Index_Snow */
        SLSF2_VERTEX_LIGHTING = 1024, /*!< SLSF2_Vertex_Lighting */
        SLSF2_UNIFORM_SCALE = 2048, /*!< SLSF2_Uniform_Scale */
        SLSF2_FIT_SLOPE = 4096, /*!< SLSF2_Fit_Slope */
        SLSF2_BILLBOARD = 8192, /*!< SLSF2_Billboard */
        SLSF2_NO_LOD_LAND_BLEND = 16384, /*!< SLSF2_No_LOD_Land_Blend */
        SLSF2_ENVMAP_LIGHT_FADE = 32768, /*!< SLSF2_EnvMap_Light_Fade */
        SLSF2_WIREFRAME = 65536, /*!< Wireframe (Seems to only work on particles) */
        SLSF2_WEAPON_BLOOD = 131072, /*!< Used for blood decals on weapons. */
        SLSF2_HIDE_ON_LOCAL_MAP = 262144, /*!< Similar to hide secret, but only for self? */
        SLSF2_PREMULT_ALPHA = 524288, /*!< Has Premultiplied Alpha */
        SLSF2_CLOUD_LOD = 1048576, /*!< SLSF2_Cloud_LOD */
        SLSF2_ANISOTROPIC_LIGHTING = 2097152, /*!< Hair only? */
        SLSF2_NO_TRANSPARENCY_MULTISAMPLING = 4194304, /*!< SLSF2_No_Transparency_Multisampling */
        SLSF2_UNUSED01 = 8388608, /*!< Unused? */
        SLSF2_MULTI_LAYER_PARALLAX = 16777216, /*!< Use Multilayer (inner-layer) Map */
        SLSF2_SOFT_LIGHTING = 33554432, /*!< Use Soft Lighting Map */
        SLSF2_RIM_LIGHTING = 67108864, /*!< Use Rim Lighting Map */
        SLSF2_BACK_LIGHTING = 134217728, /*!< Use Back Lighting Map */
        SLSF2_UNUSED02 = 268435456, /*!< Unused? */
        SLSF2_TREE_ANIM = 536870912, /*!< Enables Vertex Animation, Flutter Animation */
        SLSF2_EFFECT_LIGHTING = 1073741824, /*!< SLSF2_Effect_Lighting */
        SLSF2_HD_LOD_OBJECTS = 2147483648, /*!< SLSF2_HD_LOD_Objects */
    }
    public enum LightingShaderControlledVariable : uint
    {
        LSCV_UNKNOWN_FLOAT_2 = 0, /*!< Unknown Float 2 */
        LSCV_ENVIRONMENT_MAP_SCALE = 8, /*!< Environment Map Scale */
        LSCV_GLOSSINESS = 9, /*!< Glossiness */
        LSCV_SPECULAR_STRENGTH = 10, /*!< Specular Strength */
        LSCV_EMISSIVE_MULTIPLE = 11, /*!< Emissive Multiple */
        LSCV_ALPHA = 12, /*!< Alpha */
        LSCV_U_OFFSET = 20, /*!< U Offset */
        LSCV_U_SCALE = 21, /*!< U Scale */
        LSCV_V_OFFSET = 22, /*!< V Offset */
        LSCV_V_SCALE = 23 /*!< V Scale */
    }
    public enum LightingShaderControlledColor : uint
    {
        LSCC_SPECULAR_COLOR = 0, /*!< Specular Color */
        LSCC_EMISSIVE_COLOR = 1 /*!< Emissive Color */
    }
    public enum EffectShaderControlledVariable : uint
    {
        ESCV_EMISSIVEMULTIPLE = 0, /*!< EmissiveMultiple */
        ESCV_FALLOFF_START_ANGLE = 1, /*!< Falloff Start Angle (degrees) */
        ESCV_FALLOFF_STOP_ANGLE = 2, /*!< Falloff Stop Angle (degrees) */
        ESCV_FALLOFF_START_OPACITY = 3, /*!< Falloff Start Opacity */
        ESCV_FALLOFF_STOP_OPACITY = 4, /*!< Falloff Stop Opacity */
        ESCV_ALPHA_TRANSPARENCY = 5, /*!< Alpha Transparency (Emissive alpha?) */
        ESCV_U_OFFSET = 6, /*!< U Offset */
        ESCV_U_SCALE = 7, /*!< U Scale */
        ESCV_V_OFFSET = 8, /*!< V Offset */
        ESCV_V_SCALE = 9 /*!< V Scale */
    }
    public enum EffectShaderControlledColor : uint
    {
        ESCC_EMISSIVE_COLOR = 0, /*!< Emissive Color */
    }
    public enum BSShaderType : uint //The type of animation interpolation (blending) that will be used on the associated key frames.
    {
        SHADER_TALL_GRASS = 0, /*!< Tall Grass Shader */
        SHADER_DEFAULT = 1, /*!< Standard Lighting Shader */
        SHADER_SKY = 10, /*!< Sky Shader */
        SHADER_SKIN = 14, /*!< Skin Shader */
        SHADER_WATER = 17, /*!< Water Shader */
        SHADER_LIGHTING30 = 29, /*!< Lighting 3.0 Shader */
        SHADER_TILE = 32, /*!< Tiled Shader */
        SHADER_NOLIGHTING = 33, /*!< No Lighting Shader */
    }
    [Flags] public enum BSShaderFlags : uint
    {
        SF_SPECULAR = 1, /*!< Enables Specularity */
        SF_SKINNED = 2, /*!< Required For Skinned Meshes */
        SF_LOWDETAIL = 4, /*!< Lowddetail (seems to use standard diff/norm/spec shader) */
        SF_VERTEX_ALPHA = 8, /*!< Vertex Alpha */
        SF_UNKNOWN_1 = 16, /*!< Unknown */
        SF_SINGLE_PASS = 32, /*!< Single Pass */
        SF_EMPTY = 64, /*!< Unknown */
        SF_ENVIRONMENT_MAPPING = 128, /*!< Environment mapping (uses Envmap Scale) */
        SF_ALPHA_TEXTURE = 256, /*!< Alpha Texture Requires NiAlphaProperty to Enable */
        SF_UNKNOWN_2 = 512, /*!< Unknown */
        SF_FACEGEN = 1024, /*!< FaceGen */
        SF_PARALLAX_SHADER_INDEX_15 = 2048, /*!< Parallax */
        SF_UNKNOWN_3 = 4096, /*!< Unknown/Crash */
        SF_NON_PROJECTIVE_SHADOWS = 8192, /*!< Non-Projective Shadows */
        SF_UNKNOWN_4 = 16384, /*!< Unknown/Crash */
        SF_REFRACTION = 32768, /*!< Refraction (switches on refraction power) */
        SF_FIRE_REFRACTION = 65536, /*!< Fire Refraction (switches on refraction power/period) */
        SF_EYE_ENVIRONMENT_MAPPING = 131072, /*!< Eye Environment Mapping (does not use envmap light fade or envmap scale) */
        SF_HAIR = 262144, /*!< Hair */
        SF_DYNAMIC_ALPHA = 524288, /*!< Dynamic Alpha */
        SF_LOCALMAP_HIDE_SECRET = 1048576, /*!< Localmap Hide Secret */
        SF_WINDOW_ENVIRONMENT_MAPPING = 2097152, /*!< Window Environment Mapping */
        SF_TREE_BILLBOARD = 4194304, /*!< Tree Billboard */
        SF_SHADOW_FRUSTUM = 8388608, /*!< Shadow Frustum */
        SF_MULTIPLE_TEXTURES = 16777216, /*!< Multiple Textures (base diff/norm become null) */
        SF_REMAPPABLE_TEXTURES = 33554432, /*!< usually seen w/texture animation */
        SF_DECAL_SINGLE_PASS = 67108864, /*!< Decal */
        SF_DYNAMIC_DECAL_SINGLE_PASS = 134217728, /*!< Dynamic Decal */
        SF_PARALLAX_OCCULSION = 268435456, /*!< Parallax Occlusion */
        SF_EXTERNAL_EMITTANCE = 536870912, /*!< External Emittance */
        SF_SHADOW_MAP = 1073741824, /*!< Shadow Map */
        SF_ZBUFFER_TEST = 2147483648, /*!< ZBuffer Test (1=on) */
    }
    public enum AnimationType : ushort
    {
        SIT = 1, /*!< Actor use sit animation. */
        SLEEP = 2, /*!< Actor use sleep animation. */
        LEAN = 4, /*!< Used for lean animations? */
    }
    public enum FurnitureEntryPoints : ushort
    {
        FRONT = 1, /*!< front entry point */
        BEHIND = 2, /*!< behind entry point */
        RIGHT = 4, /*!< right entry point */
        LEFT = 8, /*!< left entry point */
        UP = 16, /*!< up entry point - unknown function. Used on some beds in Skyrim, probably for blocking of sleeping position. */
    }
    [Flags] public enum BSPartFlag : ushort
    {
        PF_EDITOR_VISIBLE = 1, /*!< Visible in Editor */
        PF_START_NET_BONESET = 256, /*!< Start a new shared boneset.  It is expected this BoneSet and the following sets in the Skin Partition will have the same bones. */
    }
    public enum BSDismemberBodyPartType : ushort //Biped bodypart data used for visibility control of triangles.  Options are Fallout 3, except where marked for Skyrim (uses SBP prefix) Skyrim BP names are listed only for vanilla names, different creatures have different defnitions for naming.
    {
        BP_TORSO = 0, /*!< Torso */
        BP_HEAD = 1, /*!< Head */
        BP_HEAD2 = 2, /*!< Head 2 */
        BP_LEFTARM = 3, /*!< Left Arm */
        BP_LEFTARM2 = 4, /*!< Left Arm 2 */
        BP_RIGHTARM = 5, /*!< Right Arm */
        BP_RIGHTARM2 = 6, /*!< Right Arm 2 */
        BP_LEFTLEG = 7, /*!< Left Leg */
        BP_LEFTLEG2 = 8, /*!< Left Leg 2 */
        BP_LEFTLEG3 = 9, /*!< Left Leg 3 */
        BP_RIGHTLEG = 10, /*!< Right Leg */
        BP_RIGHTLEG2 = 11, /*!< Right Leg 2 */
        BP_RIGHTLEG3 = 12, /*!< Right Leg 3 */
        BP_BRAIN = 13, /*!< Brain */
        SBP_30_HEAD = 30, /*!< Skyrim, Head(Human), Body(Atronachs,Beasts), Mask(Dragonpriest) */
        SBP_31_HAIR = 31, /*!< Skyrim, Hair(human), Far(Dragon), Mask2(Dragonpriest),SkinnedFX(Spriggan) */
        SBP_32_BODY = 32, /*!< Skyrim, Main body, extras(Spriggan) */
        SBP_33_HANDS = 33, /*!< Skyrim, Hands L/R, BodyToo(Dragonpriest), Legs(Draugr), Arms(Giant) */
        SBP_34_FOREARMS = 34, /*!< Skyrim, Forearms L/R, Beard(Draugr) */
        SBP_35_AMULET = 35, /*!< Skyrim, Amulet */
        SBP_36_RING = 36, /*!< Skyrim, Ring */
        SBP_37_FEET = 37, /*!< Skyrim, Feet L/R */
        SBP_38_CALVES = 38, /*!< Skyrim, Calves L/R */
        SBP_39_SHIELD = 39, /*!< Skyrim, Shield */
        SBP_40_TAIL = 40, /*!< Skyrim, Tail(Argonian/Khajiit), Skeleton01(Dragon), FX01(AtronachStorm),FXMist (Dragonpriest), Spit(Chaurus,Spider),SmokeFins(IceWraith) */
        SBP_41_LONGHAIR = 41, /*!< Skyrim, Long Hair(Human), Skeleton02(Dragon),FXParticles(Dragonpriest) */
        SBP_42_CIRCLET = 42, /*!< Skyrim, Circlet(Human, MouthFireEffect(Dragon) */
        SBP_43_EARS = 43, /*!< Skyrim, Ears */
        SBP_44_DRAGON_BLOODHEAD_OR_MOD_MOUTH = 44, /*!< Skyrim, Bloodied dragon head, or NPC face/mouth */
        SBP_45_DRAGON_BLOODWINGL_OR_MOD_NECK = 45, /*!< Skyrim, Left Bloodied dragon wing, Saddle(Horse), or NPC cape, scarf, shawl, neck-tie, etc. */
        SBP_46_DRAGON_BLOODWINGR_OR_MOD_CHEST_PRIMARY = 46, /*!< Skyrim, Right Bloodied dragon wing, or NPC chest primary or outergarment */
        SBP_47_DRAGON_BLOODTAIL_OR_MOD_BACK = 47, /*!< Skyrim, Bloodied dragon tail, or NPC backpack/wings/... */
        SBP_48_MOD_MISC1 = 48, /*!< Anything that does not fit in the list */
        SBP_49_MOD_PELVIS_PRIMARY = 49, /*!< Pelvis primary or outergarment */
        SBP_50_DECAPITATEDHEAD = 50, /*!< Skyrim, Decapitated Head */
        SBP_51_DECAPITATE = 51, /*!< Skyrim, Decapitate, neck gore */
        SBP_52_MOD_PELVIS_SECONDARY = 52, /*!< Pelvis secondary or undergarment */
        SBP_53_MOD_LEG_RIGHT = 53, /*!< Leg primary or outergarment or right leg */
        SBP_54_MOD_LEG_LEFT = 54, /*!< Leg secondary or undergarment or left leg */
        SBP_55_MOD_FACE_JEWELRY = 55, /*!< Face alternate or jewelry */
        SBP_56_MOD_CHEST_SECONDARY = 56, /*!< Chest secondary or undergarment */
        SBP_57_MOD_SHOULDER = 57, /*!< Shoulder */
        SBP_58_MOD_ARM_LEFT = 58, /*!< Arm secondary or undergarment or left arm */
        SBP_59_MOD_ARM_RIGHT = 59, /*!< Arm primary or outergarment or right arm */
        SBP_60_MOD_MISC2 = 60, /*!< Anything that does not fit in the list */
        SBP_61_FX01 = 61, /*!< Skyrim, FX01(Humanoid) */
        BP_SECTIONCAP_HEAD = 101, /*!< Section Cap | Head */
        BP_SECTIONCAP_HEAD2 = 102, /*!< Section Cap | Head 2 */
        BP_SECTIONCAP_LEFTARM = 103, /*!< Section Cap | Left Arm */
        BP_SECTIONCAP_LEFTARM2 = 104, /*!< Section Cap | Left Arm 2 */
        BP_SECTIONCAP_RIGHTARM = 105, /*!< Section Cap | Right Arm */
        BP_SECTIONCAP_RIGHTARM2 = 106, /*!< Section Cap | Right Arm 2 */
        BP_SECTIONCAP_LEFTLEG = 107, /*!< Section Cap | Left Leg */
        BP_SECTIONCAP_LEFTLEG2 = 108, /*!< Section Cap | Left Leg 2 */
        BP_SECTIONCAP_LEFTLEG3 = 109, /*!< Section Cap | Left Leg 3 */
        BP_SECTIONCAP_RIGHTLEG = 110, /*!< Section Cap | Right Leg */
        BP_SECTIONCAP_RIGHTLEG2 = 111, /*!< Section Cap | Right Leg 2 */
        BP_SECTIONCAP_RIGHTLEG3 = 112, /*!< Section Cap | Right Leg 3 */
        BP_SECTIONCAP_BRAIN = 113, /*!< Section Cap | Brain */
        SBP_130_HEAD = 130, /*!< Skyrim, Head slot, use on full-face helmets */
        SBP_131_HAIR = 131, /*!< Skyrim, Hair slot 1, use on hoods */
        SBP_141_LONGHAIR = 141, /*!< Skyrim, Hair slot 2, use for longer hair */
        SBP_142_CIRCLET = 142, /*!< Skyrim, Circlet slot 1, use for circlets */
        SBP_143_EARS = 143, /*!< Skyrim, Ear slot */
        SBP_150_DECAPITATEDHEAD = 150, /*!< Skyrim, neck gore on head side */
        BP_TORSOCAP_HEAD = 201, /*!< Torso Cap | Head */
        BP_TORSOCAP_HEAD2 = 202, /*!< Torso Cap | Head 2 */
        BP_TORSOCAP_LEFTARM = 203, /*!< Torso Cap | Left Arm */
        BP_TORSOCAP_LEFTARM2 = 204, /*!< Torso Cap | Left Arm 2 */
        BP_TORSOCAP_RIGHTARM = 205, /*!< Torso Cap | Right Arm */
        BP_TORSOCAP_RIGHTARM2 = 206, /*!< Torso Cap | Right Arm 2 */
        BP_TORSOCAP_LEFTLEG = 207, /*!< Torso Cap | Left Leg */
        BP_TORSOCAP_LEFTLEG2 = 208, /*!< Torso Cap | Left Leg 2 */
        BP_TORSOCAP_LEFTLEG3 = 209, /*!< Torso Cap | Left Leg 3 */
        BP_TORSOCAP_RIGHTLEG = 210, /*!< Torso Cap | Right Leg */
        BP_TORSOCAP_RIGHTLEG2 = 211, /*!< Torso Cap | Right Leg 2 */
        BP_TORSOCAP_RIGHTLEG3 = 212, /*!< Torso Cap | Right Leg 3 */
        BP_TORSOCAP_BRAIN = 213, /*!< Torso Cap | Brain */
        SBP_230_HEAD = 230, /*!< Skyrim, Head slot, use for neck on character head */
        BP_TORSOSECTION_HEAD = 1000, /*!< Torso Section | Head */
        BP_TORSOSECTION_HEAD2 = 2000, /*!< Torso Section | Head 2 */
        BP_TORSOSECTION_LEFTARM = 3000, /*!< Torso Section | Left Arm */
        BP_TORSOSECTION_LEFTARM2 = 4000, /*!< Torso Section | Left Arm 2 */
        BP_TORSOSECTION_RIGHTARM = 5000, /*!< Torso Section | Right Arm */
        BP_TORSOSECTION_RIGHTARM2 = 6000, /*!< Torso Section | Right Arm 2 */
        BP_TORSOSECTION_LEFTLEG = 7000, /*!< Torso Section | Left Leg */
        BP_TORSOSECTION_LEFTLEG2 = 8000, /*!< Torso Section | Left Leg 2 */
        BP_TORSOSECTION_LEFTLEG3 = 9000, /*!< Torso Section | Left Leg 3 */
        BP_TORSOSECTION_RIGHTLEG = 10000, /*!< Torso Section | Right Leg */
        BP_TORSOSECTION_RIGHTLEG2 = 11000, /*!< Torso Section | Right Leg 2 */
        BP_TORSOSECTION_RIGHTLEG3 = 12000, /*!< Torso Section | Right Leg 3 */
        BP_TORSOSECTION_BRAIN = 13000, /*!< Torso Section | Brain */
    }
    public class FurniturePosition : INifReadable
    {
        public Vector3 offset; //Offset of furniture marker.
        public ushort orientation; //Furniture marker orientation.
        public byte positionRef1; //Refers to a furnituremarkerxx.nif file. Always seems to be the same as Position Ref 2.
        public byte positionRef2; //Refers to a furnituremarkerxx.nif file. Always seems to be the same as Position Ref 1.
        public float heading; //Similar to Orientation, in float form.
        public AnimationType animationType;
        public FurnitureEntryPoints entryProperties; //Unknown/unused in nif?

        public void Read(NifReader r)
        {
            offset = r.ReadVector3();
            if (r.UserVersion <= 11)
            {
                orientation = r.ReadUInt16();
                positionRef1 = r.ReadByte();
                positionRef2 = r.ReadByte();
            }
            if ((r.Version >= NiFileVersion.V20_2_0_7) && (r.UserVersion >= 12))
            {
                heading = r.ReadSingle();
                animationType = (AnimationType)r.ReadUInt16();
                entryProperties = (FurnitureEntryPoints)r.ReadUInt16();
            }
        }
    }
    public class BodyPartList : INifReadable
    {
        public BSPartFlag partFlag; //Flags related to the Body Partition
        public BSDismemberBodyPartType bodyPart; //Body Part Index

        public void Read(NifReader r)
        {
            partFlag = (BSPartFlag)r.ReadUInt16();
            bodyPart = (BSDismemberBodyPartType)r.ReadUInt16();
        }
    }
    public struct BSVertexDesc
    {
        public ulong Value;

        public int Stride => (int)(Value & 0xF) * 4;
        public int Stride2 => (int)((Value >> 4) & 0xF) * 4;
        public bool HasPosition => ((Value >> 44) & 1) == 1;
        public bool HasTexcoord0 => ((Value >> 45) & 1) == 1;
        public bool HasTexcoord1 => ((Value >> 46) & 1) == 1;
        public bool HasNormals => ((Value >> 47) & 1) == 1;
        public bool HasTangents => ((Value >> 48) & 1) == 1;
        public bool HasColours => ((Value >> 49) & 1) == 1;
        public bool HasBoneWeights => ((Value >> 50) & 1) == 1;
        public bool HasLandscapeData => ((Value >> 51) & 1) == 1;//is this right..?
        public bool HasEyeData => ((Value >> 52) & 1) == 1;//is this right..?
        public bool IsInstanced => ((Value >> 53) & 1) == 1;
        public bool IsFullPrecision => ((Value >> 54) & 1) == 1;


        public BSVertexDesc(ulong v) { Value = v; }


        public static implicit operator ulong(BSVertexDesc h)
        {
            return h.Value;  //implicit conversion
        }
        public static implicit operator BSVertexDesc(ulong v)
        {
            return new BSVertexDesc(v);
        }

        public override string ToString()
        {
            return Value.ToString("x").PadLeft(16, '0');
        }
    }

    public class BSGeometrySegmentData : INifReadable
    {
        /*
       <compound name="BSGeometrySegmentData" versions="#FO3_AND_LATER#">
           Bethesda-specific. Describes groups of triangles either segmented in a grid (for LOD) or by body part for skinned FO4 meshes.
           <field name="Flags" type="byte" vercond="#NI_BS_LT_FO4#" />
           <field name="Start Index" type="uint">Index = previous Index + previous Num Tris in Segment * 3</field>
           <field name="Num Primitives" type="uint">The number of triangles belonging to this segment</field>
           <field name="Parent Array Index" type="uint" vercond="#BS_GTE_FO4#" />
           <field name="Num Sub Segments" type="uint" vercond="#BS_GTE_FO4#" />
           <field name="Sub Segment" type="BSGeometrySubSegment" arr1="Num Sub Segments" vercond="#BS_GTE_FO4#" />
       </compound>
       <compound name="BSGeometrySubSegment" size="16" versions="#FO3_AND_LATER#">
           This is only defined because of recursion issues.
           <field name="Start Index" type="uint" />
           <field name="Num Primitives" type="uint" />
           <field name="Parent Array Index" type="uint" />
           <field name="Unused" type="uint" />
       </compound>
        */
        public byte flags;
        public uint startIndex;
        public uint numPrimitives;
        public uint parentArrayIndex;
        public uint numSubSegments;
        public BSGeometrySubSegment[] subSegments;

        public void Read(NifReader r)
        {
            if (r.UserVersion2 < 130)
            {
                flags = r.ReadByte();
            }
            startIndex = r.ReadUInt32();
            numPrimitives = r.ReadUInt32();
            if (r.UserVersion2 >= 130)
            {
                parentArrayIndex = r.ReadUInt32();
                numSubSegments = r.ReadUInt32();
                subSegments = r.ReadStructs<BSGeometrySubSegment>((int)numSubSegments);
            }
        }
    }
    public struct BSGeometrySubSegment
    {
        public uint startIndex;
        public uint numPrimitives;
        public uint parentArrayIndex;
        public uint Unused;
    }
    public class BSGeometrySegmentSharedData : INifReadable
    {
        /*
        <compound name="BSGeometrySegmentSharedData" versions="#FO4# #F76#">
            <field name="Num Segments" type="uint" />
            <field name="Total Segments" type="uint" />
            <field name="Segment Starts" type="uint" arr1="Num Segments" />
            <field name="Per Segment Data" type="BSGeometryPerSegmentSharedData" arr1="Total Segments" />>
            <field name="SSF File" type="SizedString16" />
        </compound>
        <compound name="BSGeometryPerSegmentSharedData" size="16" versions="#FO4# #F76#">
            <field name="User Index" type="uint">If Bone ID is 0xffffffff, this value refers to the Segment at the listed index. Otherwise this is the "Biped Object", which is like the body part types in Skyrim and earlier.</field>
            <field name="Bone ID" type="uint" default="#UINT_MAX#">A hash of the bone name string.</field>
            <field name="Num Cut Offsets" type="uint" range="0:8">Maximum of 8.</field>
            <field name="Cut Offsets" type="float" arr1="Num Cut Offsets" />
        </compound>
        */
        public uint numSegments;
        public uint totalSegments;
        public uint[] segmentStarts;
        public BSGeometryPerSegmentSharedData[] perSegmentData;
        public string ssfFile;

        public void Read(NifReader r)
        {
            numSegments = r.ReadUInt32();
            totalSegments = r.ReadUInt32();
            segmentStarts = r.ReadUints(numSegments);
            perSegmentData = r.ReadNifArray<BSGeometryPerSegmentSharedData>(totalSegments);
            ssfFile = r.ReadString2bLen();
        }
    }
    public class BSGeometryPerSegmentSharedData : INifReadable
    {
        public uint userIndex;
        public uint boneID;
        public uint numCutOffsets;
        public float[] cutOffsets;

        public void Read(NifReader r)
        {
            userIndex = r.ReadUInt32();
            boneID = r.ReadUInt32();
            numCutOffsets = r.ReadUInt32();
            cutOffsets = r.ReadFloats(numCutOffsets);
        }
    }

    #endregion


}
