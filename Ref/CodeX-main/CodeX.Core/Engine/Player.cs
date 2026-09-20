using CodeX.Core.Editor;
using CodeX.Core.Numerics;
using CodeX.Core.Physics;
using CodeX.Core.Physics.Characters;
using CodeX.Core.Physics.Vehicles;
using CodeX.Core.UI;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace CodeX.Core.Engine
{
    public class Player : Entity
    {
        public Scene Scene;
        public Camera Camera;
        public InputManager Input;
        public PlayerMode Mode = PlayerMode.Editor;

        public Vector3 DirectionalLightControl = new Vector3(0.3f, 0.5f, 0.0f);
        public float TimeOfDayControl = 14.0f;
        public bool UseTimeOfDay = true;
        
        public float MoveSpeed = 5.0f;
        public bool FirstPersonMode = true;
        public bool ModeSwitchCursorVisible;

        public Character Character;
        public ProjectileManager Projectiles;
        public EntityGrabber Grabber;
        public Vehicle Vehicle;

        public Vector3 CameraCharacterOffset = new Vector3(0, 0.6f, 0);
        public Vector3 CameraVehicleOffset = new Vector3(0, 1.2f, 0);

        public PlayerUI UI;


        public Player(Scene scene, bool createUI = true)
        {
            Orientation = QuaternionExt.LookAtLH(Vector3.Zero, Vector3.UnitY, Vector3.UnitZ);
            Scene = scene;
            Projectiles = new ProjectileManager(this);
            Grabber = new EntityGrabber(this);
            if (createUI)
            {
                CreateUI();
            }
        }

        public void SetCamera(Camera c)
        {
            Camera = c;
            c.TargetDistance = 0.001f;
            c.CurrentDistance = 0.001f;
        }

        public virtual void Update(float elapsed)
        {

            if (elapsed > 0.1f) elapsed = 0.1f;

            Input = Scene.CurrentInputManager;

            if (Input.IsButtonJustPressed("ToggleView"))
            {
                ChangeModes();
            }
            if (Input.IsButtonJustPressed("ToggleSelect"))
            {
                ToggleSelect();
            }
            if (Input.IsButtonJustPressed("ToggleMouse"))
            {
                Input.SetMouseCursorVisible(!Input.MouseCursorVisible);
            }
            if (Input.IsKeyJustPressed(InputKeys.Escape))
            {
                Input.SetMouseCursorVisible(true);
                Input.KeyboardStop();
            }


            switch (Mode)
            {
                case PlayerMode.Editor: UpdateEditorMode(elapsed); break;
                case PlayerMode.Character: UpdateCharacterMode(elapsed); break;
            }

            UpdateSceneLight();


            Projectiles.Update(elapsed);
            Grabber.Update(elapsed);
        }

        protected virtual void UpdateSceneLight()
        {
            if (Scene.DefaultDirectionalLight == null) return;

            var input = Scene.CurrentInputManager;
            var pos = Camera.FollowEntity.Level.Position64;
            var space = Camera.FollowEntity.Level;
            while ((space != null) && (space.Name != "Planet"))
            {
                pos = space.Position64;//this isn't really correct, but close enough..
                space = space.Level;
            }

            var planet = space;
            Atmosphere atmosphere = null;
            if (planet?.Piece?.Lods != null)
            {
                if (planet.Piece.Lods.Length > 0)
                {
                    var lod0 = planet.Piece.Lods[0];
                    if ((lod0?.Models != null) && (lod0.Models.Length > 0))
                    {
                        atmosphere = planet.Piece.Lods[0].Models[0] as Atmosphere;
                    }
                }
            }




            var changed = false;
            var starcolour = Vector3.One;// Scene.DefaultDirectionalLight.Params.Colour1;
            var mooncolour = starcolour * 0.001f;
            if (atmosphere != null)
            {
                starcolour = atmosphere.LightSources[0].Colour.XYZ();
                mooncolour = atmosphere.LightSources[1].Colour.XYZ();
            }

            if (input.MouseRButtonDown)
            {
                var dx = input.MouseControlXDeltaF;
                var dy = input.MouseControlYDeltaF;
                if ((dx != 0) || (dy != 0))
                {
                    if (UseTimeOfDay)
                    {
                        TimeOfDayControl = (TimeOfDayControl + ((/*dx +*/ dy) * 5.0f)) % 24.0f;
                        if (TimeOfDayControl < 0) TimeOfDayControl += 24.0f;
                    }
                    else
                    {
                        DirectionalLightControl += new Vector3(dy, dx, 0);
                    }
                    changed = true;
                }
            }


            Vector3 psdir, dir, colour;
            if (UseTimeOfDay)
            {
                var planetaxis = Quaternion.CreateFromAxisAngle(Vector3.UnitX, FloatUtil.DegToRad(66.5f));
                var planetrot = Quaternion.CreateFromAxisAngle(Vector3.UnitY, TimeOfDayControl / 24.0f * FloatUtil.TwoPi + FloatUtil.Pi);
                var planetori = Quaternion.Multiply(planetaxis, planetrot);
                planet.SetOrientation(planetori);

                psdir = Vector3.UnitY;// planet.Orientation.Multiply(ssdir);
                colour = starcolour;
                dir = planet.OrientationInv.Multiply(psdir);
            }
            else
            {
                planet.SetOrientation(Quaternion.Identity);
                var dirctrl = DirectionalLightControl;
                var cryd = MathF.Cos(dirctrl.Y);
                psdir.X = -MathF.Sin(-dirctrl.X) * cryd;
                psdir.Z = -MathF.Cos(-dirctrl.X) * cryd;
                psdir.Y = MathF.Sin(dirctrl.Y);
                colour = starcolour;
                dir = psdir;
            }
            if (dir.Z > 0.0f)
            {
                //hacky moon replacing sun, in the opposite direction
                dir = -dir;
                colour = mooncolour;
            }


            if (atmosphere != null)
            {
                colour = atmosphere.GetAttenuatedLight(pos, colour, -dir);
                atmosphere.LightSources[0].Direction = new Vector4(-psdir, 0);
                atmosphere.LightSources[1].Direction = new Vector4(psdir, 0);
            }


            Scene.DefaultDirectionalLight.Params.Direction = dir;
            Scene.DefaultDirectionalLight.Params.Colour1 = colour;
            Scene.TimeOfDay = TimeOfDayControl;



            if (changed)
            {
                Scene.InvalidateEnvironmentMap(false);
            }
        }

        protected virtual void CreateUI()
        {
            UI = new PlayerUI(this);
        }


        protected void ToggleSelect()
        {
            var editor = Scene?.SceneMan?.EditorScene as Editor.EditorScene;
            editor?.SetMouseSelectEnabled(!editor.EnableMouseSelect);
        }

        protected void ChangeModes()
        {
            switch (Mode)
            {
                case PlayerMode.Editor: ChangeToMode(PlayerMode.Character); break;
                case PlayerMode.Character: ChangeToMode(PlayerMode.Editor); break;
            }
        }
        protected void ChangeToMode(PlayerMode m)
        {
            if (m == Mode) return;
            if (m == PlayerMode.Editor)//switching to editor mode
            {
                if (ModeSwitchCursorVisible)
                {
                    Input.SetMouseCursorVisible(true);
                }
            }
            if (Mode == PlayerMode.Editor)//switching from editor mode
            {
            }
            if (m == PlayerMode.Character)//switching to character mode - spawn character
            {
                ModeSwitchCursorVisible = Input.MouseCursorVisible;
                Input.SetMouseCursorVisible(false);
                SpawnCharacter();
                if (Vehicle != null)
                {
                    EnterVehicle(Vehicle);
                    ResetVehicle();
                }
            }
            if (Mode == PlayerMode.Character)//switching from character mode - despawn character
            {
                DespawnCharacter();
            }
            Mode = m;
        }

        protected void UpdateEditorMode(float elapsed)
        {
            Camera.Rotate(Input.LookVector);
            Camera.Zoom(Input.ZoomValue);

            var moveSpeed = MoveSpeed;
            var zoommovefac = Camera.TargetDistance;
            if (FirstPersonMode) zoommovefac *= 1000.0f;//TODO: remove/rethink this
            if (Input.IsButtonPressed("MoveBoost")) moveSpeed *= 5.0f;
            if (Input.IsButtonPressed("MoveSlow")) moveSpeed *= 0.2f;
            var mv = Input.MoveVector * moveSpeed * Math.Min(zoommovefac, 20.0f) * elapsed;
            Position += Camera.ViewInvQuaternion.Multiply(new Vector3(mv.X, mv.Z, -mv.Y));
        }
        protected void UpdateCharacterMode(float elapsed)
        {
            Camera.Rotate(Input.LookVector);
            Camera.Zoom(Input.ZoomValue);

            if (Character == null) return;
            if (Level == null) return;

            if (Input.IsButtonJustPressed("Activate"))
            {
                if (Vehicle != null)
                {
                    ExitVehicle();
                }
                else if (Grabber.Entity != null)
                {
                    Grabber.Drop();
                }
                else
                {
                    var ray = GetAimingRay();
                    var raylen = 3.0f;
                    var rayend = ray.Position + ray.Direction * raylen;
                    var raymin = Vector3.Min(ray.Position, rayend);
                    var raymax = Vector3.Max(ray.Position, rayend);
                    var raybox = new BoundingBox(raymin, raymax);
                    var ents = new List<Entity>();
                    Level.GetEntities(raybox, ents);
                    var sri = new SceneRayIntersection();//this isn't ideal
                    sri.Reset();
                    sri.Ray = ray;
                    sri.Flags = SceneRayIntersectionFlags.Entity;
                    foreach (var ent in ents)
                    {
                        if (ent is Vehicle v)
                        {
                            ent.RayIntersect(sri);
                        }
                        else if (ent.PhysicsType == PhysicsObjectType.Dynamic)
                        {
                            ent.RayIntersect(sri);
                        }
                    }
                    if (sri.CurrentHitEntity is Vehicle vehicle)
                    {
                        EnterVehicle(vehicle);
                    }
                    else if (sri.CurrentHitEntity != null)
                    {
                        Grabber.Grab(sri.CurrentHitEntity, sri.Ray, sri.CurrentHitDist);
                    }
                }
            }

            if (Input.IsButtonJustPressed("Slot1"))
            {
                SpawnVehicle(false);
            }
            if (Input.IsButtonJustPressed("Slot2"))
            {
                ResetVehicle();
            }


            if (Level != Character.Level)//in case the character changed levels, be sure to follow them
            {
                Level = Character.Level;
                if (Vehicle != null)
                {
                    EnableCharacterPhysics(false);//if changed level while in a vehicle, make sure the character physics stays disabled!
                }
            }

            if (Vehicle != null)
            {
                var ppos = Character.Position;
                if (Input.IsButtonJustPressed("ToggleLight")) Vehicle.EnableLights(!Vehicle.LightsEnabled);
                Vehicle.Boost = Input.IsButtonPressed("MoveBoost");
                Vehicle.Jump = Input.IsButtonJustPressed("Jump");
                Vehicle.HandBrake = Input.IsButtonPressed("Jump");//maybe use something else for this
                Vehicle.Acceleration = Input.GetAnalogState("Accelerate");
                Vehicle.Braking = Input.GetAnalogState("Brake");
                Vehicle.ViewDirection = Camera.ViewDirection;
                Vehicle.RotationInput = Input.LookVector;
                Vehicle.MovementInput = Input.MoveVector;
                Vehicle.Update(elapsed);
                Character.SetPosition(Vehicle.LocalToWorld(Vehicle.DriverSeatPosition));
                if (Vehicle.Level == Character.Level)
                {
                    SetTransform(Vehicle.Position + Character.Orientation.Multiply(CameraVehicleOffset), Character.Orientation, false);
                    UpdateSpeedometer((Character.Position - ppos).Length() / elapsed);
                    ShowSpeedometer(true);
                }
            }
            else
            {
                if (Input.IsButtonJustPressed("ToggleLight")) Character.EnableLights(!Character.LightsEnabled);
                if (Input.IsButtonJustPressed("ToggleJetpack")) Character.Jetpack = !Character.Jetpack;
                if (Input.IsButtonJustPressed("MoveBoost")) Character.Sprint = !Character.Sprint;
                Character.TryJump = Input.IsButtonJustPressed("Jump");
                Character.ViewDirection = Camera.ViewDirection;
                Character.RotationInput = Input.LookVector;
                Character.MovementInput = Input.MoveVector;
                Character.UpdateCharacterGoals(elapsed);
                SetTransform(Character.LocalToWorld(CameraCharacterOffset), Character.Orientation, false);
                ShowSpeedometer(false);
            }

            if (Input.IsButtonJustPressed("Fire") && (Input.MouseCursorVisible == false))
            {
                Projectiles.FireProjectile();
            }
        }

        protected void ShowSpeedometer(bool show)
        {
            if (UI == null) return;
            UI.SpeedIndicator.Visible = show;
        }
        protected void UpdateSpeedometer(float velms)
        {
            if (UI == null) return;
            var units = 1.0f;
            var unitstr = PlayerUI.SpeedUnitsSetting.GetString();
            switch (unitstr)
            {
                case "kph": units = 3.6f; break;//convert m/s to kph
                case "mph": units = 2.237136f; break;//convert m/s to mph
            }
            var speed = (int)Math.Round(units * velms);
            if (UI.SpeedValue != speed)
            {
                UI.SpeedIndicator.SetText(speed.ToString());
                UI.SpeedUnitsIndicator.SetText(unitstr);
                UI.SpeedValue = speed;
            }
        }

        protected virtual void SpawnCharacter(bool createNew = false)
        {
            if (createNew || (Character == null)) Character = new Character();
            Character.SetTransform(Position - new Vector3(0, 0, 0.6f), Orientation);
            Character.Velocity = Vector3.Zero;
            Character.AngularVelocity = Vector3.Zero;
            Level?.Add(Character, true);
        }
        protected virtual void DespawnCharacter()
        {
            Level?.Remove(Character);
            Character.Level = null;
        }
        protected void EnableCharacterPhysics(bool enable)
        {
            if (Character == null) return;
            var p = Level?.PhysicsSim;
            if (p == null) return;
            if (enable)
            {
                p.Add(Character);
            }
            else
            {
                p.Remove(Character);
            }
        }
        protected void ResetCharacter(Vector3 pos)
        {
            Position = pos;
            DespawnCharacter();
            SpawnCharacter();
        }

        protected void SpawnVehicle(bool charInside)
        {
            if (Level == null) return;
            var viewDir = Camera.ViewDirection;
            var spawnAng = MathF.Atan2(viewDir.Y, viewDir.X) + (charInside ? -FloatUtil.HalfPi : FloatUtil.Pi);
            var spawnOri = GetVehicleSpawnOrientation(spawnAng);
            var spawnPos = Position + (charInside ? Vector3.Zero : viewDir * 4.0f);
            var car = new Vehicle();
            car.Position = spawnPos;
            car.Orientation = spawnOri;
            car.OrientationInv = Quaternion.Inverse(spawnOri);
            car.CreateCar();
            Level.Add(car, true);
            if (charInside && (Character != null))
            {
                EnterVehicle(car);
            }
        }
        protected void EnterVehicle(Vehicle v)
        {
            Vehicle = v;
            EnableCharacterPhysics(false);
            Camera.TargetDistance = 5.0f;
            Camera.CurrentDistance = 1.0f;
        }
        protected void ExitVehicle()
        {
            Character.Position = Vehicle.LocalToWorld(new Vector3(2.0f, 0.0f, 0.5f));
            Vehicle = null;
            EnableCharacterPhysics(true);
            Camera.TargetDistance = 0.001f;
            Level?.PhysicsSim?.SendCommand(PhysicsCommandType.UpdateEntity, Character);
        }
        protected void ResetVehicle()
        {
            if (Vehicle == null) return;
            var viewDir = Camera.ViewDirection;
            var spawnAng = MathF.Atan2(viewDir.Y, viewDir.X) - FloatUtil.HalfPi;
            var spawnOri = GetVehicleSpawnOrientation(spawnAng);
            var spawnPos = Position + (viewDir * 1.0f);
            Vehicle.SetTransform(spawnPos, spawnOri);
            Vehicle.Velocity = Vector3.Zero;
            Vehicle.AngularVelocity = Vector3.Zero;
            Level?.PhysicsSim?.SendCommand(PhysicsCommandType.UpdateEntity, Vehicle);
        }
        protected Quaternion GetVehicleSpawnOrientation(float angle)
        {
            var viewDir = Camera.ViewDirection;
            var spawnOri = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, angle);
            var phys = Level?.PhysicsSim;
            if (phys != null)
            {
                var gv = phys.GravityVec;
                if ((gv.X != 0) || (gv.Y != 0) || (gv.Z == 0))
                {
                    spawnOri = Quaternion.Inverse(QuaternionExt.LookAtRH(Vector3.Zero, -Camera.UpDirection, viewDir));
                }
            }
            return spawnOri;
        }

        protected Ray GetAimingRay()
        {
            var projs = Scene?.DefaultView?.Projections;
            if (projs != null)
            {
                for (int i = 0; i < projs.Count; i++)
                {
                    var p = projs[i];
                    if (p?.Level == Level)
                    {
                        return p.GetMouseRay(Input);
                    }
                }
            }
            return new Ray(Vector3.Zero, Vector3.UnitZ);
        }


        public class ProjectileManager
        {
            private Player Player;
            private Random Random;
            private HashSet<Entity> Entities = new HashSet<Entity>();
            private List<Entity> RemoveEntities = new List<Entity>();

            public ProjectileManager(Player player)
            {
                Player = player;
                Random = new Random();
            }

            public void FireProjectile()
            {
                var size = 1.0f;//master projectile size control
                Mesh mesh;
                var type = Random.Next(10);
                if (type == 0)//sphere
                {
                    var radius = Random.NextFloat(0.025f, 0.15f) * size;
                    mesh = Shape.CreateSphere(4, false, radius, 0xFFFFFFFF, 1.0f);
                }
                else if (type == 1)//capsule
                {
                    var radius = Random.NextFloat(0.025f, 0.15f) * size;
                    var length = Random.NextFloat(0.05f, 0.30f) * size;
                    mesh = Shape.CreateCapsule(4, false, radius, length, true, 0xFFFFFFFF, null, 1.0f);
                }
                else if (type == 2)//cylinder
                {
                    var radius = Random.NextFloat(0.025f, 0.15f) * size;
                    var length = Random.NextFloat(0.05f, 0.30f) * size;
                    mesh = Shape.CreateCylinder(4, false, radius, length, true, 0xFFFFFFFF, null, 1.0f);
                }
                else //box
                {
                    var length = Random.NextFloat(0.05f, 0.30f) * size;
                    var widdth = Random.NextFloat(0.05f, 0.30f) * size;
                    var height = Random.NextFloat(0.05f, 0.30f) * size;
                    mesh = Shape.CreateBox(new Vector3(length, widdth, height), 0xFFFFFFFF, 1.0f);
                }
                var roughness = Random.NextFloat(0.0f, 1.0f);
                var metalness = Random.NextFloat(0.0f, 1.0f);
                var parmtex = Texture.CreateOnePx(new Colour(1.0f - roughness, metalness, 1.0f, 1.0f));
                var colourtex = (Texture)null;
                if (Random.Next(10) == 0)
                {
                    colourtex = Texture.CreateOnePx(Random.NextColour());
                }
                mesh.SetDefaultTextures(colourtex, null, parmtex);

                var charvel = Player.Character?.Velocity ?? Vector3.Zero;
                var viewdir = Player.Camera.ViewDirection;
                var spawndist = 1.0f * size;
                var spawnvel = 10.0f;
                var spawnrot = 10.0f;
                var pos = Player.Position + viewdir * spawndist;
                var ori = Random.NextQuaternion();
                var ent = new Entity(mesh, pos, ori) { PhysicsType = PhysicsObjectType.Dynamic };
                ent.Velocity = charvel + viewdir * spawnvel;
                ent.AngularVelocity = Random.NextVector3(-Vector3.One, Vector3.One) * spawnrot;
                ent.Piece.Collider.BodyFriction = 3.0f;
                ent.Piece.Collider.SpeculativeMargin = 20.0f;

                Player.Level?.Add(ent, true);

                Entities.Add(ent);
            }

            public void Update(float elapsed)
            {

                var pp = Player.Position;
                foreach (var ent in Entities)
                {
                    if ((ent.Position - pp).Length() > 100.0f)
                    {
                        RemoveEntities.Add(ent);
                    }
                }
                foreach (var ent in RemoveEntities)
                {
                    Entities.Remove(ent);
                    Player.Level?.Remove(ent);
                }
                RemoveEntities.Clear();
            }

        }

        public class EntityGrabber
        {
            public Player Player;
            public Entity Entity;
            private Vector3 GrabStartEntityPos;
            private Vector3 GrabStartHitPos;
            private float GrabStartDist;

            public EntityGrabber(Player p)
            {
                Player = p;
            }

            public void Grab(Entity e, Ray r, float d)
            {
                Entity = e;
                GrabStartEntityPos = e.Position;
                GrabStartHitPos = r.Position + r.Direction * d;
                GrabStartDist = d;
            }
            public void Drop()
            {
                Entity = null;
            }
            public void Update(float elapsed)
            {
                if (Entity == null) return;

                //TODO: replace this with physics constraints
                var ray = Player.GetAimingRay();
                var hitpos = ray.Position + ray.Direction * GrabStartDist;
                var entpos = GrabStartEntityPos + (hitpos - GrabStartHitPos);
                var entvel = (entpos - Entity.Position) / elapsed;
                Entity.Position = entpos;
                Entity.Velocity = entvel;
                Entity.AngularVelocity = Vector3.Clamp(Entity.AngularVelocity, new Vector3(-10.0f), new Vector3(10.0f));//just prevent this from going out of control
                Entity.UpdateBounds();
                Player.Level?.PhysicsSim?.SendCommand(PhysicsCommandType.UpdateEntity, Entity);
            }
        }

        public class PlayerUI : UIControl
        {
            public Player Player;
            public int SpeedValue;
            public UIText SpeedIndicator;
            public UIText SpeedUnitsIndicator;
            public static Setting SpeedUnitsSetting = Settings.Register("PlayerUI.SpeedUnits", SettingType.String, "kph");

            public PlayerUI(Player player)
            {
                Player = player;
                SetDesignSize(1920, 1080);
                Anchor = UIAnchor.All;
                Player.Scene.AddUIControl(this);

                SpeedIndicator = new UIText();
                SpeedIndicator.SetDesignSize(50, 50);
                SpeedIndicator.SetDesignPosition(1700, 1000);
                SpeedIndicator.Anchor = UIAnchor.Bottom | UIAnchor.Right;
                SpeedIndicator.DrawBacking = false;
                SpeedIndicator.ForeColour = new ColourF(1.0f);
                SpeedIndicator.Font = UIFont.LargeFont;
                SpeedIndicator.Text = "0";
                SpeedIndicator.TextAlign = UITextAlign.Right;
                SpeedIndicator.TextShadow = true;
                SpeedIndicator.Visible = false;
                SpeedUnitsIndicator = new UIText();
                SpeedUnitsIndicator.SetDesignSize(20, 20);
                SpeedUnitsIndicator.SetDesignPosition(55, UIFont.SmallFont.GetBaselineOffset(UIFont.LargeFont));
                SpeedUnitsIndicator.DrawBacking = false;
                SpeedUnitsIndicator.ForeColour = new ColourF(1.0f);
                SpeedUnitsIndicator.Font = UIFont.SmallFont;
                SpeedUnitsIndicator.Text = SpeedUnitsSetting.GetString();
                SpeedUnitsIndicator.TextShadow = true;
                SpeedIndicator.Add(SpeedUnitsIndicator);
                Add(SpeedIndicator);

            }

        }
    }

    public enum PlayerMode
    {
        Editor = 0,
        Character = 1,
    }
}
