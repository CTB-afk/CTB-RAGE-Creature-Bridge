using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Physics;
using CodeX.Core.Physics.Vehicles;
using CodeX.Core.UI;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace CodeX.Games.Galaxia.Core
{
    public class Ship : Level
    {
        public GalaxiaPlayer LocalPlayer;
        public Vector3 RotateControl;
        public Vector3 ThrustControl;
        public float RotateSpeed = 10.0f;
        public bool Boost = false;
        public float Brake = 0.0f;
        public float AutoStop = 0.001f;
        public float StrafeDamping = 1.0f;
        public float CollisionRadius = 5.0f;//for space/zone basic ship collision
        public float EnterExitRadius = 26;//radius of EnterExitBox, for performance reasons
        public BoundingBox EnterExitBox = new BoundingBox(new Vector3(-15, -15, -2), new Vector3(15));
        public List<Entity> EntitiesAddList = new List<Entity>();
        public List<Entity> EntitiesRemList = new List<Entity>();

        public Ship()
        {
            HideWhenInside = true;
            PhysicsType = PhysicsObjectType.Kinematic;

            InitPhysicsSim();

            CreateTestShip();//TODO: remove this
        }

        public override void UpdateBounds()
        {
            UpdateWorldTransform();
            var r = 1e30f;
            BoundingBox = new BoundingBox(new Vector3(-r), new Vector3(r));
            BoundingSphere = new BoundingSphere(Vector3.Zero, r);
        }

        public override void Update(float elapsed)
        {

            ApplyMotion(elapsed);


            //try let entities leave the ship if currently in a zone
            var ents = TempEntities;
            if (ents != null)
            {
                var zone = Level as Zone;
                foreach (var ent in ents)
                {
                    if (TryLeaveShip(zone, ent))
                    {
                        EntitiesRemList.Add(ent);
                    }
                }
                foreach (var ent in EntitiesRemList)
                {
                    Remove(ent);
                }
                EntitiesRemList.Clear();
            }

            base.Update(elapsed);

        }

        private bool TryLeaveShip(Zone zone, Entity e)
        {
            //try to make an entity leave the ship into the given zone
            if (zone == null) return false;//TODO: stop entities going outside when ship not in a zone?
            if (EnterExitBox.Contains(e.Position) == ContainmentType.Contains) return false;
            
            var newpos = Orientation.Multiply(e.Position) + Position;
            var newori = Orientation * e.Orientation;
            var newvel = Orientation.Multiply(e.Velocity) + Velocity;
            var newang = Orientation.Multiply(e.AngularVelocity);
            e.SetTransform(newpos, newori);
            e.Velocity = newvel;
            e.AngularVelocity = newang;
            zone.Add(e, true);
            return true;
        }

        private void ApplyMotion(float elapsed)
        {
            var space = Level as Space;
            var zone = Level as Zone;
            var minvel = 0.1f;
            var maxvel = 1000.0f;
            var baseacc = 1000.0f;
            var accacc = 0.1f;
            var pos64 = false;
            if (space != null)
            {
                minvel = space.MinVelocity;
                maxvel = space.MaxVelocity;
                accacc = 0.001f;
                baseacc = 100000.0f;
                pos64 = true;
            }

            var ori = Orientation;
            var orinv = OrientationInv;
            var cvel = orinv.Multiply(Velocity);

            var invelapsed = (elapsed != 0.0f) ? (1.0f / elapsed) : 0.001f;
            var brakeFactor = 5.0f;
            var accfac = (Math.Max(cvel.Length(), minvel) * accacc + 1.0f);
            var linacc = (ThrustControl * elapsed * baseacc) * (Boost ? 2.0f : 1.0f) * accfac;
            var moveDir = ThrustControl.GetSafeNormal();
            var moveAmount = ThrustControl.Length();
            var accelerating = moveAmount > 0.000001f;
            var braking = (Brake > 0.0f);
            var stopacc = Vector3.Zero;

            if (Brake > 0.0f)
            {
                stopacc = (cvel) * -FloatUtil.Saturate(Brake * brakeFactor) * invelapsed;
            }
            
            if (accelerating)
            {
                var cveldir = cvel.GetSafeNormal();
                var dotMoveVel = Vector3.Dot(moveDir, cveldir);
                if (dotMoveVel < -0.9f)
                {
                    var brakeamt = (dotMoveVel + 0.9f) * -10.0f;
                    stopacc = (cvel) * -FloatUtil.Saturate(brakeamt * elapsed * brakeFactor) * invelapsed;
                    linacc = Vector3.Zero;
                    braking = true;
                }
            }
            else
            {
                if (AutoStop > 0.0f)
                {
                    //gravacc = V3F(0.0f);
                    stopacc = cvel * -FloatUtil.Saturate(AutoStop * elapsed * brakeFactor) * invelapsed;
                    braking = true;
                }
                if (StrafeDamping > 0.0f)
                {
                    var dampFactor = -FloatUtil.Saturate(StrafeDamping * elapsed * brakeFactor) * invelapsed;
                    var cori = Quaternion.Identity;//use character orientation?
                    var ydir = cori.Multiply(new Vector3(1.0f, 0.0f, 0.0f));
                    var zdir = cori.Multiply(new Vector3(0.0f, 0.0f, 1.0f));
                    var yacc = ydir * Vector3.Dot(ydir, cvel);
                    var zacc = zdir * Vector3.Dot(zdir, cvel);
                    stopacc += (yacc + zacc) * dampFactor;
                }
            }

            var totacc = linacc + stopacc;// + gravacc;
            var nvel = cvel + (totacc * elapsed);
            var nvellen = nvel.Length();
            if (nvellen > maxvel)
            {
                nvel = Vector3.Normalize(nvel) * ((maxvel + nvellen) * 0.5f);//smooth limit to maxvel + a bit
            }
            if (braking && (nvellen < minvel))
            {
                nvel = Vector3.Zero;
            }

            var dispf = cvel * elapsed + (totacc * (elapsed * elapsed * 0.5f));
            var disp = ori.Multiply(dispf);


            //apply base spatial motion when close to planets
            //if (SpaceType == Star)//TODO!

            if (pos64)
            {
                Position64 = Position64 + new Vector3L(disp);
                SetPosition(Vector3.Zero);
            }
            else
            {
                Position64 = Vector3L.Zero;
                SetPosition(Position + disp);
            }
            Velocity = ori.Multiply(nvel);


            //process collisions with terrain etc
            if (space != null)
            {
                space.ResolveCollisions(this, disp, elapsed);
            }
            else if (zone != null)
            {
                zone.ResolveCollisions(this, disp, elapsed);
            }
        }


        public void ApplyRotateInput(Vector3 v, float elapsed)
        {
            RotateControl += v;
            var rot = RotateControl * FloatUtil.Saturate(RotateSpeed * elapsed);//TODO: better rotation
            RotateControl -= rot;

            var r = rot * new Vector3(-1, -1, 0.01f);
            var q = Quaternion.CreateFromYawPitchRoll(r.Z, r.Y, r.X);
            var o = Orientation * q;
            var vel = OrientationInv.Multiply(Velocity);
            SetOrientation(o);
            Velocity = o.Multiply(vel);//totally on rails motion! TODO: add newtonian-style motion option
        }
        public void ApplyThrustInput(Vector3 v, float elapsed)
        {
            ThrustControl = v;
        }


        public override void OnLevelChanged(Level oldLevel)
        {
            LocalPlayer?.ShipLocationChanged(Level, oldLevel);
        }


        public void Teleport(SpacePointer to)
        {
            var zone = Level as Zone;
            if (zone != null)
            {
                zone.TryLeaveZoneImmediate(this);
            }

            var space = Level as Space;
            if (space == null) return;
            if (to == null) return;

            while (space != null)
            {
                if (space.TryLeaveSpaceImmediate(this) == false) break;
                space = Level as Space;
            }
            space = Level as Space;

            if (to.SpaceSeeds != null)
            {
                var seeds = to.SpaceSeeds;
                for (int i = seeds.Count - 1; i >= 0; i--)
                {
                    var seed = seeds[i];
                    if (space.TryEnterSubSpaceImmediate(this, seed) == false) break;
                    space = Level as Space;
                }
            }

            Velocity = Vector3.Zero;
            Position64 = to.Position;
            SetOrientation(to.Orientation);

        }



        public void CreateTestShip()
        {
            Name = "Test Ship";

            var albotex = Texture.CreateChecker(8, 128, 0xFF444444, 0xFF666666);
            var normtex = Texture.CreateOnePx(new Colour(0.5f, 0.5f, 1.0f, 1.0f));
            var parmtex = Texture.CreateOnePx(new Colour(0.5f, 0.2f, 1.0f, 1.0f));

            var hull = Shape.CreateBox(new Vector3(30, 30, 1), 0xFFFFFFFF, 1.0f, Matrix3x4.CreateTranslation(new Vector3(0, 0, -1.5f)));
            hull.SetDefaultTextures(albotex, normtex, parmtex);
            hull.Collider.SpeculativeMargin = 0.5f;
            var hullmodel = new Model() { Meshes = new[] { hull }, Name = "Hull" };
            hullmodel.RenderInEnvmapView = false;
            var hullpiece = new Piece(hullmodel);
            hullpiece.Collider = hull.Collider;
            SetPiece(hullpiece);

            var ground = Shape.CreateBox(new Vector3(30, 30, 1), 0xFFFFFFFF, 1.0f);
            ground.SetDefaultTextures(albotex, normtex, parmtex);
            Add(new Entity(ground, new Vector3(0, 0, -1.5f)) { PhysicsType = PhysicsObjectType.Static });

            var col = Colour.White;
            var par = new Colour(0.89f, 1.0f, 1.0f, 1.0f);
            var pos = new Vector3(10.0f, 3.0f, 2.0f);
            var mesh = Shape.CreateSphere(4, false, 2.0f, 0xFFFFFFFF, 1.0f);
            mesh.SetDefaultTextures(Texture.CreateOnePx(col), normtex, Texture.CreateOnePx(par));
            Add(new Entity(mesh, pos) { PhysicsType = PhysicsObjectType.Dynamic });


            var text1t = Matrix3x4.CreateTransform(Vector3.Zero, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 0));
            var text1 = "[ALT] - Toggle Mouse Cursor\n[MMB] - Toggle Ship Mode";
            var text1m = UIFont.LargeFont.GetText3D(text1, Colour.White, 0.0f, null, text1t, 0.7f);
            Add(new Entity(text1m, new Vector3(-1.5f, 4f, -0.99f)));

            var text2t = Matrix3x4.CreateTransform(Vector3.Zero, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, FloatUtil.HalfPi));
            var text2 = "Character Controls:\n[WASD] - Movement\n[LMB] - Fire Projectile\n[Space] - Jump\n[Shift] - Toggle Sprint\n[L] - Toggle Light\n[E] - Interact\n[1] - Spawn Vehicle\n[2] - Reset Position";
            var text2m = UIFont.LargeFont.GetText3D(text2, Colour.White, 0.0f, null, text2t, 0.7f);
            Add(new Entity(text2m, new Vector3(-4.5f, 0f, -0.99f)));

            var text3t = Matrix3x4.CreateTransform(Vector3.Zero, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -FloatUtil.HalfPi));
            var text3 = "Ship Controls:\n[W/S] - Throttle\n[A/D] - Strafe\n[Q/E] - Roll\n[O] - Toggle Orbits Display\n[1] - Update Lighting\n[2] - Mark\n[3] - Recall";
            var text3m = UIFont.LargeFont.GetText3D(text3, Colour.White, 0.0f, null, text3t, 0.7f);
            Add(new Entity(text3m, new Vector3(4.1f, 2.0f, -0.99f)));

            var car = new Vehicle();
            car.Position = new Vector3(-7.0f, 0.0f, 2.0f);
            car.CreateCar();
            Add(car, true);


            //var vox = Voxels.CreateSurfaceNet(32, 0.05f, p =>
            //{
            //    var pu = (p.ToVector3() / 32);
            //    var pn = (pu * 2) - Vector3.One;
            //    //var val = (1.0f - pn.Length());//sphere
            //    //var val = -pn.Z;//flat plane
            //    var val = Math.Max(0.7f - pn.Length(), -0.3f-pn.Z);//melted icecream
            //    return new VoxelData() 
            //    {
            //        Value = val,
            //        Colour = (Colour)new ColourF(pu, 1.0f),
            //    };
            //});
            //if (vox != null)
            //{
            //    var voxent = new Entity(vox, new Vector3(-0.8f, 4.0f, -1.0f));
            //    var voxc = new Collider(ColliderType.Mesh) { PartMesh = vox };
            //    voxent.Piece.Collider = voxc;
            //    Add(voxent);
            //}

            UpdateBounds();
        }


    }
}
