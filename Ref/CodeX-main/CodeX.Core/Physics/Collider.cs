using System;
using System.Numerics;
using BepuPhysics;
using BepuPhysics.Collidables;
using BepuPhysics.Constraints;
using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Utilities;

namespace CodeX.Core.Physics
{
    public enum ColliderType
    {
        None,
        Box,
        Sphere,
        Capsule,
        Capsule2,//TODO //tapered
        Cylinder,
        Triangle,//TODO
        ConvexHull,//TODO
        Compound,
        Skeleton,//TODO
        Cloth,//TODO
        Mesh,
    }
    public class Collider : EditablePart
    {
        public Constraint[] Constraints;
        public ColliderType ColliderType;
        public float Mass;
        public float SpeculativeMargin = 0.02f;
        public float SleepThreshold = 0.01f;
        public float BodyFriction = 1.0f;
        public BodyInertia BodyInertia;
        public ContinuousDetection Continuity = ContinuousDetection.Discrete;
        public ulong FilterGroups;//bit mask of which groups this collider is in
        public ulong FilterTargets;//bit mask of which groups this collider can collide with
        public bool DisablePhysics;//object won't be loaded into the physics engine
        public Vector3 CenterOfMassOffset;//used when synchronising entity to/from collider

        public Collider()
        { }
        public Collider(ColliderType type)
        {
            InitCollider(type);
        }

        public void InitCollider(ColliderType type)
        {
            ColliderType = type;
            PartShape = GetPartShape(type);
        }


        public void ComputeBodyInertia()
        {
            if (Mass == 0)
            {
                BodyInertia = new BodyInertia();
                return;
            }

            switch (ColliderType)
            {
                case ColliderType.Box:
                    BodyInertia = new Box(PartSize.X, PartSize.Y, PartSize.Z).ComputeInertia(Mass);
                    break;
                case ColliderType.Sphere:
                    BodyInertia = new Sphere(PartSize.X).ComputeInertia(Mass);
                    break;
                case ColliderType.Capsule:
                    BodyInertia = new Capsule(PartSize.X, PartSize.Y).ComputeInertia(Mass);
                    break;
                case ColliderType.Cylinder:
                    BodyInertia = new Cylinder(PartSize.X, PartSize.Y).ComputeInertia(Mass);
                    break;
                case ColliderType.ConvexHull://TODO: compute convex hull inertia
                case ColliderType.Compound://TODO: compute compound inertia
                case ColliderType.Skeleton://TODO: compute skeleton inertia
                case ColliderType.Cloth://TODO: compute cloth inertia
                case ColliderType.Mesh://TODO: compute mesh inertia
                default:
                    BodyInertia = new BodyInertia();
                    break;
            }
        }
        public void ComputeBasicBodyInertia(ColliderType type, Vector3 size)
        {
            switch (type)
            {
                default:
                case ColliderType.Box:
                    BodyInertia = new Box(size.X, size.Y, size.Z).ComputeInertia(Mass);
                    break;
                case ColliderType.Sphere:
                    BodyInertia = new Sphere(size.X).ComputeInertia(Mass);
                    break;
                case ColliderType.Capsule:
                    BodyInertia = new Capsule(size.X, size.Y).ComputeInertia(Mass);
                    break;
                case ColliderType.Cylinder:
                    BodyInertia = new Cylinder(size.X, size.Y).ComputeInertia(Mass);
                    break;
            }
        }
        public void ComputeMass(ColliderType type, Vector3 size, float density)
        {
            var d = density * 1000.0f;
            switch (type)
            {
                default:
                case ColliderType.Box:
                    Mass = d * size.X * size.Y * size.Z;
                    break;
                case ColliderType.Sphere:
                    Mass = d * size.X * size.X * size.X * MathF.PI * (4.0f / 3.0f);
                    break;
                case ColliderType.Capsule:
                    Mass = d * ((size.X * size.X * size.X * MathF.PI * (4.0f / 3.0f)) + (size.X * size.X * size.Y * MathF.PI));
                    break;
                case ColliderType.Cylinder:
                    Mass = d * size.X * size.X * size.Y * MathF.PI;
                    break;
            }
        }


        public EditablePartShape GetPartShape(ColliderType type)
        {
            switch (type)
            {
                case ColliderType.Box: return EditablePartShape.Box;
                case ColliderType.Sphere: return EditablePartShape.Sphere;
                case ColliderType.Capsule: return EditablePartShape.Capsule;
                case ColliderType.Cylinder: return EditablePartShape.Cylinder;
                case ColliderType.ConvexHull: return EditablePartShape.PolyMesh;
                case ColliderType.Compound: return EditablePartShape.None;
                case ColliderType.Skeleton: return EditablePartShape.None;
                case ColliderType.Cloth: return EditablePartShape.None;
                case ColliderType.Mesh: return EditablePartShape.TriMesh;
                default: return EditablePartShape.None;
            }
        }


        public static Collider CreateCompound(Collider[] parts)
        {
            var c = new Collider(ColliderType.Compound);
            c.PartChildren = parts;
            if (parts != null)
            {
                var m = 0.0f;
                foreach (var pc in parts)
                {
                    m += pc.Mass;
                }
                c.Mass = m;
            }
            //c.ComputeBodyInertia();//do this when creating physics shape instead
            return c;
        }


        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            ColliderType = reader.ReadEnum("ColliderType", ColliderType.None);
            Mass = reader.ReadSingle("Mass", 0.0f);
            SpeculativeMargin = reader.ReadSingle("SpeculativeMargin", 0.02f);
            SleepThreshold = reader.ReadSingle("SleepThreshold", 0.01f);
            BodyFriction = reader.ReadSingle("BodyFriction", 1.0f);
            FilterGroups = reader.ReadUInt64("FilterGroups", 0);
            FilterTargets = reader.ReadUInt64("FilterTargets", 0);
            Constraints = reader.ReadNodeArray<Constraint>("Constraints");
            ComputeBodyInertia();
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            if (ColliderType != ColliderType.None) writer.WriteEnum("ColliderType", ColliderType);
            if (Mass != 0) writer.WriteSingle("Mass", Mass);
            if (SpeculativeMargin != 0.02f) writer.WriteSingle("SpeculativeMargin", SpeculativeMargin);
            if (SleepThreshold != 0.01f) writer.WriteSingle("SleepThreshold", SleepThreshold);
            if (BodyFriction != 1.0f) writer.WriteSingle("BodyFriction", BodyFriction);
            if (FilterGroups != 0) writer.WriteUInt64("FilterGroups", FilterGroups);
            if (FilterTargets != 0) writer.WriteUInt64("FilterTargets", FilterTargets);
            if (Constraints != null) writer.WriteNodeArray("Constraints", Constraints);
        }


        public override string ToString()
        {
            return ColliderType.ToString();
        }
    }

    public enum ConstraintType
    {
        None,
        AngularAxisGearMotor, // Constrains body B's angular velocity around an axis anchored to body A to equal body A's velocity around that axis with a scaling factor applied.
        AngularAxisMotor, // Constrains the relative angular velocity of two bodies around a local axis attached to body A to a target velocity.
        AngularHinge, // Angular component of a hinge. Constrains the angular degrees of freedom of two bodies such that they can only rotate relative to each other around the hinge's axis.
        AngularMotor, // Constrains the relative angular velocity between two bodies to a target.
        AngularServo, // The target relative rotation from body A to body B in body A's local space. The constraint tries to maintain OrientationB = TargetRelativeRotationLocalA * OrientationA.
        AngularSwivelHinge, // Constrains two bodies with the angular component of a swivel hinge that allows rotation around two axes, like a laptop monitor hinge that allows flipping the screen.
        Area, // Constrains the area of a triangle connecting the centers of three bodies to match a goal area. Scaled volume computed from ||ab x ac||.
        BallSocket, // Constrains a point on one body to a point on another body.
        BallSocketMotor, // Controls the relative linear velocity from the center of body A to an attachment point on body B.
        BallSocketServo, // Constrains a point on one body to a point on another body. Provides speed and force configuration that the BallSocket joint does not.
        CenterDistance, // Constrains the center of two bodies to be separated by a goal distance.
        CenterDistanceLimit, // Constrains the center of two bodies to be separated by a distance within a range.
        DistanceLimit, // Constrains points on two bodies to be separated by a distance within a range. (using offsets)
        DistanceServo, // Constrains points on two bodies to be separated by a goal distance.
        Hinge, // Constrains two bodies with a hinge. Equivalent to a BallSocket constraint and an AngularHinge constraint solved together.
        LinearAxisLimit, // Constrains points on two bodies to a range of offsets from each other along a direction anchored to body A.
        LinearAxisMotor, // Constrains points on two bodies to move relative to each other along a direction.
        LinearAxisServo, // Constrains points on two bodies to be on a plane defined in the local space of one of the bodies.
        OneBodyAngularMotor, // Constrains the angular velocity of one body to the target.
        OneBodyAngularServo, // Constrains a single body to a target orientation.
        OneBodyLinearMotor, // Constrains a point on a body to have a target linear velocity.
        OneBodyLinearServo, // Constrains a point on a body to a target location.
        PointOnLineServo, // Constrains a point on body B to be on a line attached to body A.
        SwingLimit, // Restricts axes attached to two bodies to fall within a maximum swing angle.
        SwivelHinge, // Constrains two bodies with a swivel hinge that allows rotation around two axes, like a laptop monitor hinge that allows flipping the screen. Equivalent to a BallSocket constraint and an AngularSwivelHinge constraint solved together.
        TwistLimit, // Constrains two bodies' rotations around attached twist axes to a range of permitted twist angles.
        TwistMotor, // Constrains the twist velocity between two bodies to a target.
        TwistServo, // Constrains two bodies to maintain a target twist angle around body-attached axes.
        Volume, // Constrains the volume of a tetrahedron connecting the centers of four bodies to match a goal volume. Scaled volume computed from (ab x ac) * ad; the volume may be negative depending on the winding of the tetrahedron.
        Weld, // Constrains two bodies to maintain a relative position and orientation. All six degrees of freedom are solved simultaneously.
    }
    public class Constraint : MetaNode
    {
        public ConstraintType Type;
        public bool IsDynamic;//if true, the description will be applied to the simulation before each update
        public bool NeedsUpdate;//description will only be applied to the simulation if this is true (to avoid waking up sleeping objects!)
        //public Collider TargetA;//use parent if null, otherwise must be a sibling before this one in the parent's list
        public Vector3 AxisA;
        public Vector3 AxisB;
        public Vector3 OffsetA;
        public Vector3 OffsetB;
        public Quaternion BasisA;
        public Quaternion BasisB;
        public Vector4 Params;
        public float SpringFrequency = 30.0f;
        public float SpringDampingRatio = 1.0f;
        public float MotorMaximumForce;
        public float MotorSoftness = 1e-6f;
        public float ServoBaseSpeed = 0.0f;
        public float ServoMaximumSpeed = float.MaxValue;
        public float ServoMaximumForce = float.MaxValue;

        public SpringSettings Spring => new SpringSettings() { Frequency = SpringFrequency, DampingRatio = SpringDampingRatio };
        public MotorSettings Motor => new MotorSettings() { MaximumForce = MotorMaximumForce, Softness = MotorSoftness };
        public ServoSettings Servo => new ServoSettings() { BaseSpeed = ServoBaseSpeed, MaximumSpeed = ServoMaximumSpeed, MaximumForce = ServoMaximumForce };

        public int AddToSimulation(Simulation s, int bodyHandle, int parentHandle)
        {
            return AddOrUpdate(s, bodyHandle, parentHandle, -1);
        }
        public void UpdateSimulation(Simulation s, int handle)
        {
            AddOrUpdate(s, -1, -1, handle);
        }

        private int AddOrUpdate(Simulation s, int bodyHandle, int parentHandle, int constraintHandle)
        {
            //if constraintHandle is >= 0, it will be updated.. otherwise new constraint will be added
            var pbh = new BodyHandle(parentHandle);
            var cbh = new BodyHandle(bodyHandle);
            var ch = new ConstraintHandle(constraintHandle);
            int proc1<TDesc>(TDesc desc) where TDesc : unmanaged, IOneBodyConstraintDescription<TDesc>
            {
                if (constraintHandle >= 0)
                {
                    s.Solver.ApplyDescription(ch, desc);
                    return constraintHandle;
                }
                else
                {
                    return s.Solver.Add(cbh, desc).Value;
                }
            }
            int proc2<TDesc>(TDesc desc) where TDesc : unmanaged, ITwoBodyConstraintDescription<TDesc>
            {
                if (constraintHandle >= 0)
                {
                    s.Solver.ApplyDescription(ch, desc);
                    return constraintHandle;
                }
                else
                {
                    return s.Solver.Add(pbh, cbh, desc).Value;
                }
            }
            switch (Type)
            {
                case ConstraintType.AngularAxisGearMotor:   return proc2(new AngularAxisGearMotor() { LocalAxisA = AxisA, VelocityScale = Params.X, Settings = Motor });
                case ConstraintType.AngularAxisMotor:       return proc2(new AngularAxisMotor() { LocalAxisA = AxisA, TargetVelocity = Params.X, Settings = Motor });
                case ConstraintType.AngularHinge:           return proc2(new AngularHinge() { LocalHingeAxisA = AxisA, LocalHingeAxisB = AxisB, SpringSettings = Spring });
                case ConstraintType.AngularMotor:           return proc2(new AngularMotor() { TargetVelocityLocalA = Params.XYZ(), Settings = Motor });
                case ConstraintType.AngularServo:           return proc2(new AngularServo() { TargetRelativeRotationLocalA = Params.ToQuaternion(), SpringSettings = Spring, ServoSettings = Servo });
                case ConstraintType.AngularSwivelHinge:     return proc2(new AngularSwivelHinge() { LocalSwivelAxisA = AxisA, LocalHingeAxisB = AxisB, SpringSettings = Spring });
                //case ConstraintType.Area:                   return proc3(new AreaConstraint() { TargetScaledArea = Params.X, SpringSettings = Spring });
                case ConstraintType.BallSocket:             return proc2(new BallSocket() { LocalOffsetA = OffsetA, LocalOffsetB = OffsetB, SpringSettings = Spring });
                case ConstraintType.BallSocketMotor:        return proc2(new BallSocketMotor() { LocalOffsetB = OffsetB, TargetVelocityLocalA = Params.XYZ(), Settings = Motor });
                case ConstraintType.BallSocketServo:        return proc2(new BallSocketServo() { LocalOffsetA = OffsetA, LocalOffsetB = OffsetB, SpringSettings = Spring, ServoSettings = Servo });
                case ConstraintType.CenterDistance:         return proc2(new CenterDistanceConstraint() { TargetDistance = Params.X, SpringSettings = Spring });
                case ConstraintType.CenterDistanceLimit:    return proc2(new CenterDistanceLimit() { MinimumDistance = Params.X, MaximumDistance = Params.Y, SpringSettings = Spring });
                case ConstraintType.DistanceLimit:          return proc2(new DistanceLimit() { LocalOffsetA = OffsetA, LocalOffsetB = OffsetB, MinimumDistance = Params.X, MaximumDistance = Params.Y, SpringSettings = Spring });
                case ConstraintType.DistanceServo:          return proc2(new DistanceServo() { LocalOffsetA = OffsetA, LocalOffsetB = OffsetB, TargetDistance = Params.X, ServoSettings = Servo, SpringSettings = Spring });
                case ConstraintType.Hinge:                  return proc2(new Hinge() { LocalHingeAxisA = AxisA, LocalHingeAxisB = AxisB, LocalOffsetA = OffsetA, LocalOffsetB = OffsetB, SpringSettings = Spring });
                case ConstraintType.LinearAxisLimit:        return proc2(new LinearAxisLimit() { LocalAxis = AxisA, LocalOffsetA = OffsetA, LocalOffsetB = OffsetB, MinimumOffset = Params.X, MaximumOffset = Params.Y, SpringSettings = Spring });
                case ConstraintType.LinearAxisMotor:        return proc2(new LinearAxisMotor() { LocalAxis = AxisA, LocalOffsetA = OffsetA, LocalOffsetB = OffsetB, TargetVelocity = Params.X, Settings = Motor });
                case ConstraintType.LinearAxisServo:        return proc2(new LinearAxisServo() { LocalPlaneNormal = AxisA, LocalOffsetA = OffsetA, LocalOffsetB = OffsetB, TargetOffset = Params.X, SpringSettings = Spring, ServoSettings = Servo });
                case ConstraintType.OneBodyAngularMotor:    return proc1(new OneBodyAngularMotor() { TargetVelocity = Params.XYZ(), Settings = Motor });
                case ConstraintType.OneBodyAngularServo:    return proc1(new OneBodyAngularServo() { TargetOrientation = Params.ToQuaternion(), SpringSettings = Spring, ServoSettings = Servo });
                case ConstraintType.OneBodyLinearMotor:     return proc1(new OneBodyLinearMotor() { LocalOffset = OffsetA, TargetVelocity = Params.XYZ(), Settings = Motor });
                case ConstraintType.OneBodyLinearServo:     return proc1(new OneBodyLinearServo() { LocalOffset = OffsetA, Target = Params.XYZ(), SpringSettings = Spring, ServoSettings = Servo });
                case ConstraintType.PointOnLineServo:       return proc2(new PointOnLineServo() { LocalDirection = AxisA, LocalOffsetA = OffsetA, LocalOffsetB = OffsetB, SpringSettings = Spring, ServoSettings = Servo });
                case ConstraintType.SwingLimit:             return proc2(new SwingLimit() { AxisLocalA = AxisA, AxisLocalB = AxisB, MinimumDot = Params.X, SpringSettings = Spring });
                case ConstraintType.SwivelHinge:            return proc2(new SwivelHinge() { LocalSwivelAxisA = AxisA, LocalHingeAxisB = AxisB, LocalOffsetA = OffsetA, LocalOffsetB = OffsetB, SpringSettings = Spring });
                case ConstraintType.TwistLimit:             return proc2(new TwistLimit() { LocalBasisA = BasisA, LocalBasisB = BasisB, MinimumAngle = Params.X, MaximumAngle = Params.Y, SpringSettings = Spring });
                case ConstraintType.TwistMotor:             return proc2(new TwistMotor() { LocalAxisA = AxisA, LocalAxisB = AxisB, TargetVelocity = Params.X, Settings = Motor });
                case ConstraintType.TwistServo:             return proc2(new TwistServo() { LocalBasisA = BasisA, LocalBasisB = BasisB, TargetAngle = Params.X, SpringSettings = Spring, ServoSettings = Servo });
                //case ConstraintType.Volume:                 return proc4(new VolumeConstraint() { TargetScaledVolume = Params.X, SpringSettings = Spring });
                case ConstraintType.Weld:                   return proc2(new Weld() { LocalOffset = OffsetA, LocalOrientation = BasisB, SpringSettings = Spring });
                default:
                    return -1;
            }
        }


        public virtual void Read(MetaNodeReader reader)
        {
            Type = reader.ReadEnum("Type", ConstraintType.None);
            IsDynamic = reader.ReadBool("IsDynamic");
            AxisA = reader.ReadVector3("AxisA");
            AxisB = reader.ReadVector3("AxisB");
            OffsetA = reader.ReadVector3("OffsetA");
            OffsetB = reader.ReadVector3("OffsetB");
            BasisA = reader.ReadVector4("BasisA").ToQuaternion();
            BasisB = reader.ReadVector4("BasisB").ToQuaternion();
            Params = reader.ReadVector4("Params");
            SpringFrequency = reader.ReadSingle("SpringFrequency", 30.0f);
            SpringDampingRatio = reader.ReadSingle("SpringDampingRatio", 1.0f);
            MotorMaximumForce = reader.ReadSingle("MotorMaximumForce", 0.0f);
            MotorSoftness = reader.ReadSingle("MotorSoftness", 1e-6f);
            ServoBaseSpeed = reader.ReadSingle("ServoBaseSpeed", 0.0f);
            ServoMaximumSpeed = reader.ReadSingle("ServoMaximumSpeed", float.MaxValue);
            ServoMaximumForce = reader.ReadSingle("ServoMaximumForce", float.MaxValue);
        }
        public virtual void Write(MetaNodeWriter writer)
        {
            if (Type != ConstraintType.None) writer.WriteEnum("Type", Type);
            if (IsDynamic) writer.WriteBool("IsDynamic", IsDynamic);
            if (AxisA != default) writer.WriteVector3("AxisA", AxisA);
            if (AxisB != default) writer.WriteVector3("AxisB", AxisB);
            if (OffsetA != default) writer.WriteVector3("OffsetA", OffsetA);
            if (OffsetB != default) writer.WriteVector3("OffsetB", OffsetB);
            if (BasisA != default) writer.WriteVector4("BasisA", BasisA.ToVector4());
            if (BasisB != default) writer.WriteVector4("BasisB", BasisB.ToVector4());
            if (Params != default) writer.WriteVector4("Params", Params);
            if (SpringFrequency != 30.0f) writer.WriteSingle("SpringFrequency", SpringFrequency);
            if (SpringDampingRatio != 1.0f) writer.WriteSingle("SpringDampingRatio", SpringDampingRatio);
            if (MotorMaximumForce != 0.0f) writer.WriteSingle("MotorMaximumForce", MotorMaximumForce);
            if (MotorSoftness != 1e-6f) writer.WriteSingle("MotorSoftness", MotorSoftness);
            if (ServoBaseSpeed != 0.0f) writer.WriteSingle("ServoBaseSpeed", ServoBaseSpeed);
            if (ServoMaximumSpeed != float.MaxValue) writer.WriteSingle("ServoMaximumSpeed", ServoMaximumSpeed);
            if (ServoMaximumForce != float.MaxValue) writer.WriteSingle("ServoMaximumForce", ServoMaximumForce);
        }

    }

}
