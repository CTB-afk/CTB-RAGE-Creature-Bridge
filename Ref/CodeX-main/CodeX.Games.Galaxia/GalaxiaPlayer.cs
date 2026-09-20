using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.UI;
using CodeX.Games.Galaxia.Core;
using CodeX.Games.Galaxia.Spaces;
using System;
using System.Numerics;

namespace CodeX.Games.Galaxia
{
    public class GalaxiaPlayer : Player
    {

        public Ship Ship;
        public bool ShipMode;
        public Vector3 ShipCameraBaseOffset = new Vector3(0, 0, 10.0f);
        public Vector3 ShipCameraThrustOffset;
        public Quaternion ShipCameraBaseOri;
        public Vector3 CharacterResetPos = new Vector3(0, 0, 0.6f);
        public Quaternion CharacterResetOri = Quaternion.Identity;
        private static Setting MarkedLocationSetting = Settings.Register("Galaxia.MarkedLocation", SettingType.String, "");

        public GalaxiaPlayer(Scene scene, Universe universe) : base(scene)
        {
            Ship = new Ship();
            Ship.Position64 = new Vector3L(0, -100000, -10000);
            Ship.LocalPlayer = this;
            Ship.SetLights(new[] { scene.DefaultAmbientLight, scene.DefaultDirectionalLight });
            universe.Add(Ship, true);

            Level = Ship;

            InputBindings.Register("ToggleOrbits", "Toggle Orbits", "Toggle Orbits Display", InputKeys.O);

            CharacterResetOri = Orientation;
            ShipCameraBaseOri = Orientation;
        }



        public override void Update(float elapsed)
        {
            //base.Update(elapsed);

            if (elapsed > 0.1f) elapsed = 0.1f;

            if (Input == null)
            {
                Input = Scene.CurrentInputManager;
                //Input.SetMouseCursorVisible(false);//this has issues here if cursor isn't in the window area on startup
            }
            if (Input.IsButtonJustPressed("ToggleView"))
            {
                ChangeShipMode(!ShipMode);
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


            if (Character == null)
            {
                Position = CharacterResetPos;
                SpawnCharacter();
                //ChangeShipMode(true);//DEBUG TEMP: auto enter ship mode on game start
                //Character.EnableLights(true);//start with character light enabled
            }




            if (ShipMode)
            {
                UpdateShipMode(elapsed);
            }
            else
            {
                UpdateCharacterMode(elapsed);//TODO: custom galaxia character mode

                if (Input.IsButtonJustPressed("Slot2") && (Vehicle == null))
                {
                    DespawnCharacter();
                    Level = Ship;
                    SetTransform(CharacterResetPos, CharacterResetOri, false);
                    SpawnCharacter();
                }

                if (Ship != null)//zero out ship inputs if not currently piloting it!
                {
                    Ship.ThrustControl = Vector3.Zero;
                    Ship.RotateControl = Vector3.Zero;
                    Ship.Boost = false;
                }
            }


            Projectiles.Update(elapsed);
            Grabber.Update(elapsed);

            UpdateSceneLight();
        }



        private void ChangeShipMode(bool enable)
        {
            if (enable)
            {
                if ((Ship != null) && (Ship == Level))
                {
                    ShipMode = true;
                    if (Vehicle == null) EnableCharacterPhysics(false);
                    Camera.TargetDistance = 25.0f;
                    Camera.CurrentDistance = 1.0f;
                }
            }
            else
            {
                ShipMode = false;
                if (Vehicle == null) EnableCharacterPhysics(true);
                Camera.TargetDistance = 0.001f;
            }
        }


        private void UpdateShipMode(float elapsed)
        {
            if (Input.MouseCursorVisible)
            {
                Ship?.ApplyRotateInput(new Vector3(0, 0, Input.LookVector.Z), elapsed);//still roll while in this mode
                Camera.Rotate(Input.LookVector);
                Camera.Zoom(Input.ZoomValue);
            }
            else
            {
                Ship?.ApplyRotateInput(Input.LookVector, elapsed);
                Camera.TargetRotation = Vector3.Zero;
                Camera.Zoom(Input.ZoomValue);
            }

            if (Ship == null) return;

            Ship.Boost = Input.IsButtonPressed("MoveBoost");
            Ship.ApplyThrustInput(Input.MoveVector, elapsed);

            var targetThrustOffset = Ship.ThrustControl * (Ship.Boost ? -3.0f : -1.0f);
            ShipCameraThrustOffset = Vector3.Lerp(ShipCameraThrustOffset, targetThrustOffset, elapsed * 1.0f);
            SetTransform(ShipCameraBaseOffset + ShipCameraThrustOffset, ShipCameraBaseOri, false);//TODO: better camera positioning!

            if (Input.IsButtonJustPressed("Slot1"))
            {
                Scene.InvalidateEnvironmentMap();
            }
            if (Input.IsButtonJustPressed("Slot2"))
            {
                //"mark"
                var ptr = new SpacePointer(Ship.Level, Ship);
                var str = ptr.SerialString();
                MarkedLocationSetting.Set(str);
            }
            if (Input.IsButtonJustPressed("Slot3"))
            {
                //"recall" heh
                var str = MarkedLocationSetting.GetString();
                var pt2 = SpacePointer.Parse(str);
                Ship?.Teleport(pt2);
            }
            if (Input.IsButtonJustPressed("ToggleOrbits"))
            {
                StarSystem.ShowOrbitsSetting.Set(!StarSystem.ShowOrbitsSetting.GetBool());
            }

            UpdateShipSpeedometer();
            ShowSpeedometer(true);
        }

        public void ShipLocationChanged(Level level, Level oldlevel)
        {
            var name = string.Empty;
            var hidedisp = (oldlevel is Zone);//don't notify about leaving a zone
            if (level is Zone zone)
            {
                name = zone.Name;
                hidedisp = true;//TODO: show zone title?
            }
            else if (level is Space space)
            {
                name = SpaceTypes.GetItemName(space.Seed);
            }

            CodeX.Core.Engine.Console.Write("Galaxia", name);
            if (hidedisp == false)
            {
                if (UI is GalaxiaPlayerUI ui)
                {
                    ui.SetLocation(name);
                }
            }
        }



        protected override void UpdateSceneLight()
        {
            //base.UpdateSceneLight();

            var dir = Scene.DefaultDirectionalLight;
            var amb = Scene.DefaultAmbientLight;

            var clevel = Level;//this should be a Ship, or a Zone
            var level = clevel?.Level;
            if (level != null)
            {
                if (amb != null)
                {
                    //environment map is kept aligned with the universe to avoid it changing orientation when moving between spaces
                    var ori = clevel.GetOrientationIn(null);
                    amb.Params.UseEnvironmentBasis = true;
                    amb.Params.TangentX = ori.Multiply(Vector3.UnitX);
                    amb.Params.TangentY = ori.Multiply(Vector3.UnitY);
                    amb.Params.Direction = ori.Multiply(Vector3.UnitZ);
                    if (amb.SceneView != null)
                    {
                        var oldlevel = amb.SceneView.EnvLevel;
                        var update = (oldlevel != level) && (level != oldlevel?.Level);
                        amb.SceneView.EnvLevel = level;
                        amb.SceneView.EnvLevelPos64 = clevel.Position64;
                        amb.SceneView.EnvLevelOri = Quaternion.Inverse(level.GetOrientationIn(null));
                        amb.SceneView.EnvLevelRel = clevel.Orientation;//TODO: WHY IS THIS WRONG?
                        if (update)
                        {
                            //amb.SceneView.Invalidate();
                            //amb.SceneView.TryRenderThisFrame = true;//trigger environment map to render again asap
                            //amb.SceneView.CurrentFrameCount += 100; //but don't update immediately!
                        }
                    }
                }

                if (dir != null)
                {
                    if (level is Space space)
                    {
                        var ori = clevel.OrientationInv;
                        space.GetPrimaryLightSources(clevel.Position64, out var l1, out var l2);
                        dir.Params.Direction = ori.Multiply(l1.Direction);
                        dir.Params.Colour1 = l1.ColourFiltered.ToVector3();
                    }
                    else if (level is Zone zone)
                    {
                        var ori = clevel.OrientationInv;
                        zone.GetPrimaryLightSources(clevel.Position, out var l1, out var l2);
                        dir.Params.Direction = ori.Multiply(l1.Direction);
                        dir.Params.Colour1 = l1.ColourFiltered.ToVector3();
                    }
                }

            }

        }



        protected void UpdateShipSpeedometer()
        {
            if (UI == null) return;
            var space = Ship.Level as Space;
            var spmpu = (space != null) ? space.MetersPerUnit : 1.0f;
            var speed = Ship.Velocity.Length() * spmpu;
            if (UI is GalaxiaPlayerUI ui)
            {
                if (ui.ShipSpeedValue != speed)
                {
                    var speedstr = SpaceUtils.FormatVelocity(speed);
                    var unitstr = "";
                    ui.SpeedIndicator.SetText(speedstr);
                    ui.SpeedUnitsIndicator.SetText(unitstr);
                    ui.ShipSpeedValue = speed;
                    ui.SpeedValue = -1;
                }
            }
        }


        protected override void CreateUI()
        {
            UI = new GalaxiaPlayerUI(this);
        }


        public class GalaxiaPlayerUI : PlayerUI
        {
            public UIText LocationTitle;
            public bool LocationTitleShow;
            public float LocationTitleTimer;
            public float LocationTitleFadeIn = 0.5f;
            public float LocationTitleStayOn = 4.0f;
            public float LocationTitleFadeOut = 1.0f;
            public float ShipSpeedValue = -1;

            public GalaxiaPlayerUI(GalaxiaPlayer player) : base(player)
            {
                NeedsRenderSync = true;
                LocationTitle = new UIText();
                LocationTitle.SetDesignSize(500, 50);
                LocationTitle.SetDesignPosition((1920 - 500) / 2, 150);
                LocationTitle.Anchor = UIAnchor.Top | UIAnchor.Left | UIAnchor.Right;
                LocationTitle.ForeColour = new ColourF(1.0f);
                LocationTitle.Font = UIFont.LargeFont;
                LocationTitle.Text = "";
                LocationTitle.TextAlign = UITextAlign.Center;
                LocationTitle.TextShadow = true;
                LocationTitle.Visible = false;
                Add(LocationTitle);


                //var sw = System.Diagnostics.Stopwatch.StartNew();
                ////var tex = Shaders.GalaxyPiece.DustTexture;
                ////var tex = Shaders.StarPiece.NoiseTexture1;
                ////var tex = Shaders.StarPiece.NoiseTexture2;
                //var tex = PlanetTerrainPalette.GetTestBrush();
                //sw.Stop();
                //var test1 = new UIControl();
                //test1.DrawBacking = true;
                //test1.Texture = tex;
                //test1.TextureMode = UITextureMode.RGBA;
                //test1.TextureUVOffsetScale = new Vector4(0.5f, 0.5f, 1, 1);
                //test1.SetDesignPosition(0, 0);
                //test1.SetDesignSize(1024, 1024);
                //Add(test1);
                //var timer1 = new UIText($"{tex.Name} generated in {sw.ElapsedMilliseconds} ms", true);
                //timer1.SetDesignPosition(1030, 10);
                //Add(timer1);

            }

            public override void RenderThreadSync()
            {
                base.RenderThreadSync();
                if (LocationTitleShow)
                {
                    var t1 = FloatUtil.Saturate((LocationTitleTimer - 0) / LocationTitleFadeIn);
                    var t2 = FloatUtil.Saturate((LocationTitleTimer - LocationTitleFadeIn) / LocationTitleStayOn);
                    var t3 = FloatUtil.Saturate((LocationTitleTimer - LocationTitleStayOn) / LocationTitleFadeOut);
                    var a = (t3 > 0) ? (1 - t3) : (t2 > 0) ? 1 : (t1 > 0) ? t1 : 0;
                    LocationTitle.Alpha = a;
                    LocationTitle.Visible = (a > 0);
                    LocationTitleTimer += Canvas.ElapsedTime;
                    if (t3 >= 1)
                    {
                        LocationTitleShow = false;
                    }
                }
            }


            public void SetLocation(string title)
            {
                LocationTitleShow = true;
                LocationTitleTimer = 0.0f;
                LocationTitle.SetText(title);
            }


        }

    }
}
