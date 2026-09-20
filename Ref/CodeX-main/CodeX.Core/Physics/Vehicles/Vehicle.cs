using System;
using System.Numerics;
using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.UI;
using CodeX.Core.Utilities;

namespace CodeX.Core.Physics.Vehicles
{
    public class Vehicle : Entity
    {


        public Vector3 ViewDirection = Vector3.UnitY;
        public Vector3 RotationInput;//x=yaw, y=pitch, z=roll
        public Vector3 MovementInput;//+x=right, +y=forward, +z=up
        public Vector2 MovementDirection;//+x=right, +y=forward
        public bool Jump;
        public bool Boost;
        public bool HandBrake;
        public float Acceleration;
        public float Braking;
        public float SteeringSpeed = 3.0f;
        public float MaxSteeringAngle = FloatUtil.Pi * 0.3f;
        public float SteeringCenterY;//the base point to do ackerman steering calculations from
        public float WheelBaseLength;//max Y distance between steering center and steer wheels, used to calculate turn radius
        public float AckermanSteeringAmount = 1.0f;
        public float ForwardSpeed = 100.0f;
        public float ForwardForce = 2000.0f;
        public float ReverseSpeed = 50.0f;
        public float ReverseForce = 1000.0f;
        public float IdleForce = 0.25f;
        public float BrakeForce = 2000.0f;
        public float BoostMultiplier = 2.0f;
        public float WheelFriction = 2.7f;
        public float SuspensionFrequency = 5.0f;
        public float SuspensionDamping = 5.0f;
        public Vector3 DriverSeatPosition = new Vector3(0.6f, 0.0f, 0.5f);

        private Collider[] AllWheels;
        private Collider[] SteerWheels;
        private Collider[] DriveWheels;
        private float SteerAngle;
        private float TargetSpeed;
        private float TargetForce;
        private float TargetBraking;

        public Vehicle()
        {
            PhysicsType = PhysicsObjectType.Dynamic;

        }



        public void CreateCar()
        {

            var body = Shape.CreateBox(new Vector3(1.85f, 4.73f, 0.7f), 0xFFFFFFFF, 0.1f);
            var bodyparmtex = Texture.CreateOnePx(new Colour(0.8f, 0.2f, 1.0f, 1.0f));
            var bodycolourtex = Texture.CreateOnePx(new Colour(0.4f, 0.4f, 0.4f, 1.0f));
            body.SetDefaultTextures(bodycolourtex, null, bodyparmtex);
            body.BoneIndex = 0;
            var wheelfl = CreateWheelShape(1);
            var wheelfr = CreateWheelShape(2);
            var wheelrl = CreateWheelShape(3);
            var wheelrr = CreateWheelShape(4);
            var hubfl = CreateHubShape(1);
            var hubfr = CreateHubShape(2);
            var hubrl = CreateHubShape(3);
            var hubrr = CreateHubShape(4);
            var model = new Model(body, wheelfl, wheelfr, wheelrl, wheelrr, hubfl, hubfr, hubrl, hubrr);
            var oril = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -FloatUtil.HalfPi);
            var orir = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, FloatUtil.HalfPi);
            var bones = new Bone[5];
            bones[0] = new Bone() { Name = "Chassis" };
            bones[1] = new Bone() { Name = "WheelFL", Position = new Vector3(-0.9f,  1.7f, -0.25f), Rotation = oril };
            bones[2] = new Bone() { Name = "WheelFR", Position = new Vector3( 0.9f,  1.7f, -0.25f), Rotation = orir };
            bones[3] = new Bone() { Name = "WheelRL", Position = new Vector3(-0.9f, -1.5f, -0.25f), Rotation = oril };
            bones[4] = new Bone() { Name = "WheelRR", Position = new Vector3( 0.9f, -1.5f, -0.25f), Rotation = orir };
            for (int i = 1; i < 5; i++)
            {
                var b = bones[i];
                b.Index = i;
                b.Parent = bones[0];
                b.ResetAnimTransform();
            }
            var skel = new Skeleton() { Bones = bones, AnimateRenderables = true };
            skel.BuildBonesDictionary();
            skel.UpdateBoneTransforms();


            var bodyc = body.Collider;
            var bodymass = 700.0f;
            bodyc.Mass = bodymass;//just the shell mass
            bodyc.ComputeBasicBodyInertia(ColliderType.Box, new Vector3(1.8f, 4.0f, 0.2f));
            
            BepuUtilities.Symmetric3x3 m = default(BepuUtilities.Symmetric3x3);
            BepuUtilities.Symmetric3x3.Invert(bodyc.BodyInertia.InverseInertiaTensor, out var bodyinertiamat);
            BepuPhysics.Collidables.CompoundBuilder.GetOffsetInertiaContribution(new Vector3(0, 0, -0.5f), bodymass, out var bodyweight);
            BepuUtilities.Symmetric3x3.Add(in bodyweight, in m, out m);
            BepuUtilities.Symmetric3x3.Add(in m, in bodyinertiamat, out m);
            var enginemass = 400.0f;
            var engineinertia = new BepuPhysics.Collidables.Box(0.5f, 1.0f, 0.5f).ComputeInertia(enginemass);
            BepuUtilities.Symmetric3x3.Invert(engineinertia.InverseInertiaTensor, out var engineinertiamat);
            BepuPhysics.Collidables.CompoundBuilder.GetOffsetInertiaContribution(new Vector3(0, 3.5f, -0.5f), enginemass, out var engineweight);
            BepuUtilities.Symmetric3x3.Add(in engineweight, in m, out m);
            BepuUtilities.Symmetric3x3.Add(in m, in engineinertiamat, out m);
            BepuUtilities.Symmetric3x3.Invert(in m, out bodyc.BodyInertia.InverseInertiaTensor);
            bodyc.BodyInertia.InverseMass = 1.0f / (bodymass + enginemass);


            var wheelflc = wheelfl.Collider;
            var wheelfrc = wheelfr.Collider;
            var wheelrlc = wheelrl.Collider;
            var wheelrrc = wheelrr.Collider;
            bodyc.PartChildren = new[] { wheelflc, wheelfrc, wheelrlc, wheelrrc };
            bodyc.BoneIndex = -1;//this will signal physics to update the entity rather than the root bone


            CreateSuspension(wheelflc, new Vector3(-0.9f,  1.7f, 0.0f));
            CreateSuspension(wheelfrc, new Vector3( 0.9f,  1.7f, 0.0f));
            CreateSuspension(wheelrlc, new Vector3(-0.9f, -1.5f, 0.0f));
            CreateSuspension(wheelrrc, new Vector3( 0.9f, -1.5f, 0.0f));

            AllWheels = new[] { wheelflc, wheelfrc, wheelrlc, wheelrrc };
            SteerWheels = new[] { wheelflc, wheelfrc };
            DriveWheels = new[] { wheelrlc, wheelrrc };

            SteeringCenterY = -1.5f;//rear wheels are fixed, so this is the rear axle
            WheelBaseLength = 3.2f;


            var logom = CreateBadgeModel(new Vector3(0.6f, -2.39f, 0.25f));
            var platem = CreateNumberplate(new Vector3(0, 2.37f, -0.28f));

            var piece = new Piece(model, logom, platem);
            piece.Name = "Car";
            piece.Skeleton = skel;
            piece.Collider = bodyc;
            piece.UpdateBounds();
            SetSkeleton(skel);

            var h1 = CreateHeadLight(new Vector3( 0.7f, 2.4f, 0.0f), new Vector3(0.0f, 1.0f, 0.0f));
            var h2 = CreateHeadLight(new Vector3(-0.7f, 2.4f, 0.0f), new Vector3(0.0f, 1.0f, 0.0f));
            var n1 = CreateNeonLight(new Vector3( 0.8f, 0.1f, -0.37f), new Vector3(0.0f, 1.0f, 0.0f), 1.0f);
            var n2 = CreateNeonLight(new Vector3(-0.8f, 0.1f, -0.37f), new Vector3(0.0f, 1.0f, 0.0f), 1.0f);
            var n3 = CreateNeonLight(new Vector3( 0.0f, 2.2f, -0.37f), new Vector3(1.0f, 0.0f, 0.0f), 0.7f);
            var n4 = CreateNeonLight(new Vector3( 0.0f,-2.2f, -0.37f), new Vector3(1.0f, 0.0f, 0.0f), 0.7f);
            SetLights(h1, h2, n1, n2, n3, n4);
            EnableLights(false);

            Name = piece.Name;
            SetPiece(piece);
            UpdateBounds();


        }

        protected Shape CreateWheelShape(int boneIndex)
        {
            var w = Shape.CreateCylinder(4, false, 0.4f, 0.18f, true, 0xFFFFFFFF, null, 0.25f);
            w.BoneIndex = boneIndex;
            var wc = w.Collider;
            wc.BoneIndex = boneIndex;
            wc.BodyFriction = WheelFriction;
            //wc.Continuity = BepuPhysics.Collidables.ContinuousDetection.Continuous();
            return w;
        }
        protected Shape CreateHubShape(int boneIndex)
        {
            var h = Shape.CreateBox(new Vector3(0.05f, 0.2f, 0.2f));
            var parmtex = Texture.CreateOnePx(new Colour(0.8f, 0.9f, 1.0f, 1.0f));
            var colourtex = (Texture)null;
            h.SetDefaultTextures(colourtex, null, parmtex);
            h.BoneIndex = boneIndex;
            return h;
        }
        protected void CreateSuspension(Collider wheel, Vector3 top)
        {
            var spring = new Constraint()
            {
                Type = ConstraintType.LinearAxisServo,
                AxisA = new Vector3(0, 0, -1),
                Params = new Vector4(0.25f, 0, 0, 0),//spring target length
                OffsetA = top,
                SpringFrequency = SuspensionFrequency,
                SpringDampingRatio = SuspensionDamping
            };
            var track = new Constraint()
            {
                Type = ConstraintType.PointOnLineServo,
                AxisA = new Vector3(0, 0, -1),
                OffsetA = top,
                SpringFrequency = 100.0f,
                SpringDampingRatio = 3.0f
            };
            var motor = new Constraint()
            {
                IsDynamic = true,
                Type = ConstraintType.AngularAxisMotor,
                AxisA = new Vector3(1, 0, 0)
            };
            var hinge = new Constraint()
            {
                IsDynamic = true,
                Type = ConstraintType.AngularHinge,
                AxisA = new Vector3(1, 0, 0),
                AxisB = new Vector3(0, 1, 0),
                SpringFrequency = 100.0f,
                SpringDampingRatio = 3.0f
            };
            wheel.Constraints = new[] { spring, track, motor, hinge };
        }
        
        protected Model CreateBadgeModel(Vector3 pos)
        {
            var logop1 = pos;
            var logop2 = pos - new Vector3(0, 0, 0.08f);
            var logoupq = Quaternion.CreateFromAxisAngle(Vector3.UnitX, FloatUtil.HalfPi);
            var logoup1 = Matrix3x4.CreateTransform(logop1, logoupq);
            var logoup2 = Matrix3x4.CreateTransform(logop2, logoupq);
            var logom1 = UIFont.LargeFont.GetText3D("CodeX", Colour.White, 0.9f, null, logoup1, 0.2f);
            var logom2 = UIFont.LargeFont.GetText3D("by dexyfex", Colour.White, 0.9f, null, logoup2, 0.1f);
            var logom = new Model(logom1, logom2);
            logom.RenderInShadowView = false;
            logom1.ShaderInputs.SetFloat4(0xB7683B34, new Vector4(1, 1, 1, 0));//"TextSurfaceParams"//smoothness, metallicity, AO
            logom2.ShaderInputs.SetFloat4(0xB7683B34, new Vector4(1, 1, 1, 0));//"TextSurfaceParams"//smoothness, metallicity, AO
            return logom;
        }
        protected Model CreateNumberplate(Vector3 pos)
        {
            var platex = Matrix3x4.CreateTranslation(pos);
            var plate = Shape.CreateBox(new Vector3(0.45f, 0.01f, 0.13f), 0xFFFFFFFF, 0, platex);
            var plateupq = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, FloatUtil.Pi) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, FloatUtil.HalfPi);
            var plateupp = new Vector3(0.3f, 0.01f, 0.08f);
            var plateup = Matrix3x4.CreateTransform(pos + plateupp, plateupq);
            var platetx = Patrons.PatronNumberplate();
            var platet = UIFont.LargeFont.GetText3D(platetx, Colour.Black, 0, new Vector2(200.0f), plateup, 0.3f, new Vector2(0.3f, 0.5f));
            var platem = new Model(plate, platet);
            platet.DontCastShadows = true;
            return platem;
        }

        protected Light CreateHeadLight(Vector3 pos, Vector3 dir)
        {
            var ty = dir.GetPerpVec();
            var tx = Vector3.Normalize(Vector3.Cross(dir, ty));
            var col = new Vector3(1, 1, 1);
            var range = 10.0f;
            var power = 5.0f;
            var intensity = 1.0f;
            var innerangle = 0.3f;
            var outerangle = 1.0f;
            var l = Light.CreateSpot(pos, dir, tx, ty, col, intensity, range, power, innerangle, outerangle);
            l.Params.BoneIndex = 0;
            l.Params.UseBone = true;
            l.Entity = this;
            return l;
        }
        protected Light CreateNeonLight(Vector3 pos, Vector3 dir, float length)
        {
            var ext = new Vector3(0, length, 0);
            var ty = dir.GetPerpVec();
            var tx = Vector3.Normalize(Vector3.Cross(dir, ty));
            var col = new Vector3(0, 0.6f, 0);
            var range = 0.4f;
            var power = 5.0f;
            var intensity = 1.0f;
            var l = Light.CreateCapsule(pos, ext, dir, tx, ty, col, intensity, range, power);
            l.Params.BoneIndex = 0;
            l.Params.UseBone = true;
            return l;
        }


        public void Update(float elapsed)
        {
            if (Skeleton == null) return;

            MovementDirection = MovementInput.XY();

            //steering.
            var steerAngleTarget = MovementDirection.X;
            var steerAngleDiff = steerAngleTarget - SteerAngle;
            var steerAngleChangeMax = SteeringSpeed * elapsed;
            var steerAngleChange = MathF.Min(steerAngleChangeMax, MathF.Max(-steerAngleChangeMax, steerAngleDiff));
            var steerAnglePrev = SteerAngle;
            SteerAngle = MathF.Min(MaxSteeringAngle, MathF.Max(-MaxSteeringAngle, SteerAngle + steerAngleChange));
            if ((SteerAngle != steerAnglePrev) && (SteerWheels != null))
            {
                var steerSign = (float)MathF.Sign(SteerAngle);//+ right, - left
                var steerAngleAbs = MathF.Abs(SteerAngle);
                var turnRadius = MathF.Abs(WheelBaseLength * MathF.Tan(MathF.PI * 0.5f - steerAngleAbs));
                for (int i = 0; i < SteerWheels.Length; i++)
                {
                    var wheel = SteerWheels[i];
                    if (wheel.Constraints == null) continue;
                    if (wheel.Constraints.Length < 4) continue;//should always have at least 4 constraints per wheel.. the 3rd and 4th are the motor and hinge
                    var wheelAngle = 0.0f;
                    var steerAngleNeg = -SteerAngle;
                    if (steerAngleAbs > 1e-6)
                    {
                        var wheelOffsetX = wheel.Position.X * steerSign;
                        var wheelOffsetY = wheel.Position.Y - SteeringCenterY;
                        var wheelSign = steerSign * MathF.Sign(-wheelOffsetY);
                        var wheelBaseLength = MathF.Abs(wheelOffsetY);
                        wheelAngle = MathF.Atan(wheelBaseLength / (turnRadius + wheelOffsetX)) * wheelSign;
                        wheelAngle = steerAngleNeg + (wheelAngle - steerAngleNeg) * AckermanSteeringAmount;
                    }
                    var steerhinge = wheel.Constraints[3];
                    var steermat = Matrix3x3.RotationAxis(new Vector3(0, 0, 1), wheelAngle);
                    steerhinge.AxisA = steermat.Transform(new Vector3(1, 0, 0));
                    steerhinge.NeedsUpdate = true;
                }
            }



            //acceleration/braking
            var targetSpeed = 0.0f;
            var targetForce = IdleForce;
            var braking = Math.Min(1.0f, Braking + (HandBrake ? 1.0f : 0.0f));
            var brakeval = Braking;
            var brakeForce = IdleForce + brakeval * BrakeForce;
            var boost = (Boost ? BoostMultiplier : 1.0f);
            if (Acceleration > 0.0f)//forward acceleration
            {
                targetForce = ForwardForce;// * boost;
                targetSpeed = Acceleration * ForwardSpeed * boost;
                brakeForce = 0;
            }
            else if (MovementDirection.Y < 0.0f)//backward acceleration
            {
                var lv = OrientationInv.Multiply(Velocity);
                if (lv.Y <= 0.1f)
                {
                    targetForce = ReverseForce;// * boost;
                    targetSpeed = MovementDirection.Y * ReverseSpeed * boost;
                    brakeForce = 0;
                }
                else
                {
                    targetForce = brakeForce;
                    targetSpeed = 0;
                }
            }
            if ((TargetSpeed != targetSpeed || TargetForce != targetForce || TargetBraking != brakeForce) && (DriveWheels != null) && (AllWheels != null))
            {
                TargetSpeed = targetSpeed;
                TargetForce = targetForce;
                TargetBraking = brakeForce;

                for (int i = 0; i < AllWheels.Length; i++)//apply main braking value to all wheels first
                {
                    var wheel = AllWheels[i];
                    if (wheel.Constraints == null) continue;
                    if (wheel.Constraints.Length < 4) continue;//should always have at least 4 constraints per wheel.. the 3rd and 4th are the motor and hinge
                    var motor = wheel.Constraints[2];
                    motor.MotorMaximumForce = brakeForce;
                    motor.Params = Vector4.Zero;//target velocity
                    motor.NeedsUpdate = true;
                }
                for (int i = 0; i < DriveWheels.Length; i++)//then apply acceleration to drive wheels
                {
                    var wheel = DriveWheels[i];
                    if (wheel.Constraints == null) continue;
                    if (wheel.Constraints.Length < 4) continue;
                    var motor = wheel.Constraints[2];
                    motor.MotorMaximumForce = HandBrake ? BrakeForce : targetForce;
                    motor.Params = new Vector4(HandBrake ? 0.0f : targetSpeed, 0, 0, 0);
                    motor.NeedsUpdate = true;
                }

            }

        }


    }
}
