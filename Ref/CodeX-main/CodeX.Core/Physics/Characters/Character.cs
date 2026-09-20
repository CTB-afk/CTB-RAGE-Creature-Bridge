using System;
using System.Diagnostics;
using System.Numerics;
using BepuPhysics;
using BepuPhysics.Collidables;
using BepuUtilities;
using CodeX.Core.Engine;
using CodeX.Core.Numerics;

namespace CodeX.Core.Physics.Characters
{

    public class Character : Entity
    {
        public CharacterControllers Characters;
        public float CapsuleRadius = 0.5f;
        public float CapsuleLength = 1.0f;
        public float Mass = 100.0f;
        public float MaximumSlope = MathF.PI * 0.35f;
        public float MaximumVerticalForce = 10000.0f;
        public float MaximumHorizontalForce = 2000.0f;
        public float MinimumSupportDepth = -0.002f;//CapsuleRadius * -0.01f;
        public float MinimumSupportContinuationDepth = -0.02f;//-MinimumSpeculativeMargin;
        public float JumpVelocity = 6.0f;
        public float MoveVelocity = 4.0f;
        public float SprintVelocity = 7.0f;
        public float AirControlForceScale = 0.2f;
        public float AirControlSpeedScale = 0.2f;
        public float JetpackAccel = 10.0f;
        public float JetpackRollDamping = 10.0f;
        public float JetpackLinearDamping = 1.0f;
        public float GravityCorrectionSpeed = 2.0f;
        public bool GravityCorrection = true;
        public Vector3 LocalUp = Vector3.UnitY;
        public Vector3 ViewDirection = Vector3.UnitY;
        public Vector3 RotationInput;//x=yaw, y=pitch, z=roll
        public Vector3 MovementInput;//+x=right, +y=forward, +z=up
        public Vector2 MovementDirection;//+x=right, +y=forward
        public bool TryJump;
        public bool Sprint;
        public bool Jetpack;

        public Character(bool createPiece = true)
        {
            Name = "Character";
            PhysicsType = PhysicsObjectType.Dynamic;
            DisableMouseSelect = true;//this isn't ideal, but stops the capsule blocking selecting other things

            if (createPiece)
            {
                CreatePiece();
            }
        }

        private void CreatePiece()
        {
            var r = CapsuleRadius;
            var l = CapsuleLength;
            var capsule = Shape.CreateCapsule(4, false, r, l, true);
            var collider = new Collider(ColliderType.Capsule);
            collider.PartSize = new Vector3(r, l, 0);
            collider.Mass = Mass;
            collider.BodyInertia = new BodyInertia() { InverseMass = 1.0f / Mass };//zero inverse inertia tensor disallows rotation in the physics sim
            collider.Continuity = ContinuousDetection.Passive;
            collider.SleepThreshold = r * 0.02f;
            var p = new Piece(capsule);
            p.Collider = collider;
            capsule.Enabled = false;//just hide the player capsule for now

            var light = Light.CreatePoint(new Vector3(0, 1.0f, 0), Vector3.One, 1.0f, 5.0f, 5.0f);
            light.Entity = this;
            SetLights(light);
            EnableLights(false);

            SetPiece(p);
            UpdateBounds();
        }


        public void UpdateCharacterGoals(float elapsed)
        {
            var lphys = Level?.PhysicsSim;
            if (lphys == null) return;
            if (Characters == null) return;
            if (Characters != lphys.Characters) return;//maybe doing a transition to another level?
            if (PhysicsHandle < 0) return;

            MovementDirection = MovementInput.XY();
            var movementDirectionLengthSquared = MovementDirection.LengthSquared();
            if (movementDirectionLengthSquared > 0)
            {
                MovementDirection /= MathF.Sqrt(movementDirectionLengthSquared);
            }
            var gravityVec = lphys.GravityVec;
            var gravity = gravityVec.Length();

            var bodyHandle = new BodyHandle(PhysicsHandle);
            ref var character = ref Characters.GetCharacterByBodyHandle(bodyHandle);
            character.TryJump |= TryJump;
            var characterBody = new BodyReference(bodyHandle, Characters.Simulation.Bodies);
            
            var usejetpack = (!character.Supported && Jetpack) || (gravity < 3.0f);
            var gravitywake = false;
            if (GravityCorrection && (gravity != 0)) //try to slowly align the character to gravity
            {
                var gravUp = -gravityVec.GetSafeNormal();
                QuaternionEx.Transform(character.LocalUp, characterBody.Pose.Orientation, out var charUp);
                var cosang = Vector3.Dot(gravUp, charUp);
                if (cosang < 1.0f)
                {
                    var gravl = FloatUtil.Saturate(elapsed * GravityCorrectionSpeed);
                    var rotaxis = Vector3.Cross(gravUp, charUp).GetSafeNormal();
                    var maxangle = MathF.Acos(cosang);
                    var angle = Math.Sign(maxangle) * Math.Min(Math.Abs(maxangle) * gravl, gravl);
                    if ((rotaxis != Vector3.Zero) && float.IsNormal(angle))
                    {
                        var rotq = Quaternion.CreateFromAxisAngle(rotaxis, -angle);
                        characterBody.Pose.Orientation = rotq * characterBody.Pose.Orientation;
                        gravitywake = true;
                    }
                }
            }

            //Modifying the character's raw data does not automatically wake the character up, so we do so explicitly if necessary.
            //If you don't explicitly wake the character up, it won't respond to the changed motion goals.
            //(You can also specify a negative deactivation threshold in the BodyActivityDescription to prevent the character from sleeping at all.)
            var effectiveSpeed = Sprint ? SprintVelocity : MoveVelocity;
            var newTargetVelocity = MovementDirection * effectiveSpeed;
            if (!characterBody.Awake &&
                ((character.TryJump && character.Supported) ||
                usejetpack || gravitywake ||
                newTargetVelocity != character.TargetVelocity ||
                (newTargetVelocity != Vector2.Zero && character.ViewDirection != ViewDirection)))
            {
                Characters.Simulation.Awakener.AwakenBody(character.BodyHandle);
            }
            character.TargetVelocity = newTargetVelocity;
            character.ViewDirection = ViewDirection;

            if (usejetpack)
            {
                var moveinput = MovementInput.GetSafeNormal();
                QuaternionEx.Transform(character.LocalUp, characterBody.Pose.Orientation, out var charUp);
                var charFwd = character.ViewDirection;
                var charRight = Vector3.Cross(charFwd, charUp);
                var accelDir = (moveinput.X * charRight) + (moveinput.Y * charFwd) + (moveinput.Z * charUp);
                var accelDt = accelDir * (JetpackAccel * elapsed);
                if (accelDt != Vector3.Zero)
                {
                    characterBody.Velocity.Linear += accelDt;
                }
                else
                {
                    characterBody.Velocity.Linear *= (1.0f - FloatUtil.Saturate(elapsed * JetpackLinearDamping));
                }
                if (RotationInput.Z != 0)
                {
                    var rollAxis = Vector3.Cross(charUp, charRight).GetSafeNormal();
                    characterBody.Velocity.Angular += rollAxis * RotationInput.Z * elapsed;
                }
                else
                {
                    characterBody.Velocity.Angular *= (1.0f - FloatUtil.Saturate(elapsed * JetpackRollDamping));
                }
            }
            else if (!character.Supported && movementDirectionLengthSquared > 0)
            {
                //The character's motion constraints aren't active while the character is in the air, so if we want air control, we'll need to apply it ourselves.
                //(You could also modify the constraints to do this, but the robustness of solved constraints tends to be a lot less important for air control.)
                //There isn't any one 'correct' way to implement air control- it's a nonphysical gameplay thing, and this is just one way to do it.
                //Note that this permits accelerating along a particular direction, and never attempts to slow down the character.
                //This allows some movement quirks common in some game character controllers.
                //Consider what happens if, starting from a standstill, you accelerate fully along X, then along Z- your full velocity magnitude will be sqrt(2) * maximumAirSpeed.
                //Feel free to try alternative implementations. Again, there is no one correct approach.
                QuaternionEx.Transform(character.LocalUp, characterBody.Pose.Orientation, out var charUp);
                var charRight = Vector3.Cross(character.ViewDirection, charUp);
                var rightLengthSquared = charRight.LengthSquared();
                if (rightLengthSquared > 1e-10f)
                {
                    charRight /= MathF.Sqrt(rightLengthSquared);
                    var charForward = Vector3.Cross(charUp, charRight);
                    var worldMovementDirection = charRight * MovementDirection.X + charForward * MovementDirection.Y;
                    var currentVelocity = Vector3.Dot(characterBody.Velocity.Linear, worldMovementDirection);
                    //We'll arbitrarily set air control to be a fraction of supported movement's speed/force.
                    var airAccelerationDt = characterBody.LocalInertia.InverseMass * character.MaximumHorizontalForce * AirControlForceScale * elapsed;
                    var maximumAirSpeed = effectiveSpeed * AirControlSpeedScale;
                    var targetVelocity = MathF.Min(currentVelocity + airAccelerationDt, maximumAirSpeed);
                    //While we shouldn't allow the character to continue accelerating in the air indefinitely, trying to move in a given direction should never slow us down in that direction.
                    var velocityChangeAlongMovementDirection = MathF.Max(0, targetVelocity - currentVelocity);
                    characterBody.Velocity.Linear += worldMovementDirection * velocityChangeAlongMovementDirection;
                    //Debug.Assert(characterBody.Awake, "Velocity changes don't automatically update objects; the character should have already been woken up before applying air control.");
                }
            }
        }


    }

}
