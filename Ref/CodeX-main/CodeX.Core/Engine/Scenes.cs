using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using CodeX.Core.Numerics;
using CodeX.Core.Physics;
using CodeX.Core.Shaders;
using CodeX.Core.UI;
using CodeX.Core.Utilities;

namespace CodeX.Core.Engine
{
    public static class Scenes
    {


        public static Scene CreateEarthScene(SceneManager sceneMan, Level wrapper = null, Level child = null, bool createPlayerUI = true)
        {
            var scene = new Scene(sceneMan, "EarthScene");

            var earthInnerRad = 6000000.0f;
            var earthOuterRad = 6150000.0f;
            var starColour = new Vector4(10.0f, 10.0f, 12.1f, 1.0f);
            var moonColour = starColour * 0.002f;

            var starsystem = new Level("Star System", 1.0f, true, true);
            var planet = new Level("Planet", 0.0001f, true);
            var level = child ?? new Level() { Name = "Level" };
            level.Position64 = new Vector3L(0, 0, (long)earthInnerRad * 10000);
            starsystem.Position64 = new Vector3L(0, -1000000, -100000);//don't be in the center of the universe

            var box = new BoundingBox(new Vector3(-earthOuterRad), new Vector3(earthOuterRad));
            var sph = new BoundingSphere(Vector3.Zero, earthOuterRad);
            var atmo = Atmosphere.CreateEarthLike(earthInnerRad, earthOuterRad);
            atmo.LightSources[0].Colour = starColour;
            atmo.LightSources[1].Colour = moonColour;

            //var om = Shape.CreateSphere(6, false, 5000000.0f); //"ocean" sphere
            //var ocol = new Color(0.1f, 0.2f, 0.6f, 1.0f);
            //var opar = new Color(0.0f, 0.0f, 0.0f, 1.0f);
            //om.SetDefaultTextures(Texture.CreateOnePx(ocol), null, Texture.CreateOnePx(opar));
            //var o = new Model() { Meshes = new[] { om }, Name = "Ocean" };

            var amb = Light.CreateAmbient(true, new Vector3(0.001f, 0.001f, 0.0015f), new Vector3(0.005f, 0.005f, 0.0075f), new Vector3(0.002f, 0.002f, 0.001f), new Vector3(0.008f, 0.008f, 0.004f), 1.0f);
            var dir = Light.CreateDirectional(new Vector3(0.2593434f, 0.4794255f, -0.8383867f), new Vector3(1.608618f, 1.392422f, 0.9535328f), new Vector3(0.002f, 0.002f, 0.002f), 10.0f);

            planet.Piece = new Piece()
            {
                Lods = new[] { new PieceLod() { Models = new[] { atmo, /*o*/ }, LodDist = 100000000000000.0f } },
                Name = "Planet",
                BoundingBox = box,
                BoundingSphere = sph,
                ImmediateLoad = true,
            };
            planet.BoundingSphere = sph;
            planet.BoundingBox = box;
            planet.UseBoundingSphere = true;
            planet.Position64 = new Vector3L(0, 148280000000L, 0);
            planet.SetLights(new[] { amb, dir });

            var planetaxis = Quaternion.CreateFromAxisAngle(Vector3.UnitY, FloatUtil.DegToRad(66.5f));
            planet.SetOrientation(planetaxis);

            starsystem.Add(planet);
            planet.Add(level);


            var normtex = Texture.CreateOnePx(new Colour(0.5f, 0.5f, 1.0f, 1.0f));
            //var starmesh = Shape.CreateSphere(5, false, 696340000.0f);
            //var starcol = new Color(1.0f, 1.0f, 1.0f, 1.0f);
            //var starpar = new Color(0, 0, 1.0f, 1.0f);
            //starmesh.SetDefaultTextures(Texture.CreateOnePx(starcol), normtex, Texture.CreateOnePx(starpar));
            //var star = new Entity(starmesh);
            //star.Position64 = planet.Position64;
            //starsystem.Add(star);

            var moonmesh = Shape.CreateSphere(5, false, 1734000.0f);
            var mooncol = new Colour(1.0f, 1.0f, 1.0f, 1.0f);
            var moonpar = new Colour(0, 0, 1.0f, 1.0f);
            moonmesh.SetDefaultTextures(Texture.CreateOnePx(mooncol), normtex, Texture.CreateOnePx(moonpar));
            var moon = new Entity(moonmesh);
            moon.Position64 = planet.Position64 + new Vector3L(0L, 384400000L, 0L);
            starsystem.Add(moon);



            var root = planet;
            while (root.Level != null) root = root.Level;
            if (wrapper != null)
            {
                wrapper.Add(root);
                root = wrapper;
                while (root.Level != null) root = root.Level;
            }

            scene.CreateDefaultPlayer(createPlayerUI);
            scene.CreateDefaultCamera();
            scene.CreateDefaultWeather();
            scene.AddFixedLevel(root);
            scene.DefaultAmbientLight = amb;
            scene.DefaultDirectionalLight = dir;
            scene.Player.Level = level;

            return scene;
        }
        
        public static Scene CreateTestScene(SceneManager sceneMan, Level wrapper = null)
        {
            var level = new Level() { Name = "Test Level" };
            var scene = CreateEarthScene(sceneMan, wrapper, level);
            scene.Name = "TestScene";
            scene.Player.Position = new Vector3(0, -9, 1);


            //level.Water = new Water();
            //level.Water.Ocean = new WaterOcean();
            //level.Add(level.Water.Ocean);

            level.InitPhysicsSim();

            var albotex = Texture.CreateChecker(8, 128, 0xFF444444, 0xFF666666); //Texture.CreateOnePx(new Colour(0.3f, 0.3f, 0.3f, 1.0f));
            var normtex = Texture.CreateOnePx(new Colour(0.5f, 0.5f, 1.0f, 1.0f));
            var parmtex = Texture.CreateOnePx(new Colour(0.5f, 0.2f, 1.0f, 1.0f));


            var ground = Shape.CreateBox(new Vector3(100, 100, 1), 0xFFFFFFFF, 1.0f); //Shape.CreateQuad(true, true, 20);
            ground.SetDefaultTextures(albotex, normtex, parmtex);
            level.Add(new Entity(ground, new Vector3(0, 0, -0.5f)) { PhysicsType = PhysicsObjectType.Static });

            var donut = Shape.CreateTorus(50, 30, false, 1, 0.5f, 0xFF1F2F4F);//yum
            var donutparmtex = Texture.CreateOnePx(new Colour(0.9f, 0.0f, 1.0f, 1.0f));
            donut.SetDefaultTextures(null, null, donutparmtex);
            var donute = new Entity(donut, new Vector3(0, 10, 0.5f));
            var donutc = new Collider(ColliderType.Mesh) { PartMesh = donut };
            donute.Piece.Collider = donutc;
            level.Add(donute);

            var arrowrot = Quaternion.CreateFromAxisAngle(Vector3.Normalize(new Vector3(1.0f, 0.8f, 0.1f)), 2.0f);//Quaternion.RotationAxis(Vector3.UnitX, FloatUtil.Pi)
            var arrow = Shape.CreateArrow(20, 30, false, 1.5f, 0.3f, 0.7f, 0.5f, 0xFF00D7FF);
            var arrowparmtex = Texture.CreateOnePx(new Colour(0.7f, 0.0f, 1.0f, 1.0f));
            arrow.SetDefaultTextures(null, null, arrowparmtex);
            var arrowe = new Entity(arrow, new Vector3(0, 10, 3), arrowrot);
            var arrowc = new Collider(ColliderType.Mesh) { PartMesh = arrow };
            arrowe.Piece.Collider = arrowc;
            level.Add(arrowe);

            var cone = Shape.CreateCone(6, false, 1, 2);
            var conee = new Entity(cone, new Vector3(-7, 1, 0.1f));
            var conec = new Collider(ColliderType.Mesh) { PartMesh = cone };
            conee.Piece.Collider = conec;
            level.Add(conee);

            #region unused test shapes
            //level.Add(new Entity(Shape.CreateSphere(4, false, 4), new Vector3(3, 0, 0)));
            //level.Add(new Entity(Shape.CreateCapsule(6, false, 1, 5), new Vector3(-8, 0, 1)));
            //level.Add(new Entity(Shape.CreateCylinder(7, false, 1, 5), new Vector3(7, 4, 1)));
            //level.Add(new Entity(Shape.CreateSphere(4, false, 1), new Vector3(3, 5, 1)));
            ////level.Add(new Entity(Shape.CreateCube(true, false, 1), new Vector3(0, 0, 1)));
            ////level.Add(new Entity(Shape.CreateDisc(30, false, 1), new Vector3(4, 10, 10)));
            //var rnd = new Random(123);
            //for (int i = 0; i < 100; i++)
            //{
            //    var size = rnd.NextFloat(0.05f, 0.5f);
            //    var pos = new Vector3(rnd.NextFloat(-9.9f, 9.9f), rnd.NextFloat(-9.9f, 9.9f), size);
            //    if (i % 5 == 0)
            //    {
            //        var ori = Quaternion.RotationAxis(Vector3.UnitZ, rnd.NextFloat(0.0f, MathF.PI));
            //        level.Add(new Entity(Shape.CreateCube(true, false, size), pos, ori));
            //    }
            //    else
            //    {
            //        level.Add(new Entity(Shape.CreateSphere(4, false, size), pos));
            //    }
            //}
            #endregion

            var size = 0.25f;
            var dropheight = 0.0f;
            for (int x = 0; x <= 10; x++)
            {
                for (int y = 0; y <= 10; y++)
                {
                    var fx = x * 0.1f;
                    var fy = y * 0.1f;
                    var col = Colour.White;// new Color(fx, fy, Math.Max(1.0f - (fx + fy), 0), 1.0f);//
                    var par = new Colour(Math.Min(fx, 0.98f), fy, 1.0f, 1.0f);
                    var pos = new Vector3(x - 5.0f, y - 5.0f, size + dropheight);
                    var mesh = Shape.CreateSphere(4, false, size, 0xFFFFFFFF, 1.0f);
                    mesh.SetDefaultTextures(Texture.CreateOnePx(col), normtex, Texture.CreateOnePx(par));
                    level.Add(new Entity(mesh, pos) { PhysicsType = PhysicsObjectType.Dynamic });
                }
            }

            var box = Shape.CreateBox(new Vector3(3.0f, 2.0f, 1.0f), 0xFFFFFFFF, 1.0f);
            var boxparmtex = Texture.CreateOnePx(new Colour(0.7f, 0.9f, 1.0f, 1.0f));
            var boxori = Quaternion.CreateFromAxisAngle(new Vector3(0.1f, 0.2f, 0.3f), 1.4f);
            box.SetDefaultTextures(null, null, boxparmtex);
            level.Add(new Entity(box, new Vector3(-2.0f, 0, 20.0f), boxori) { PhysicsType = PhysicsObjectType.Dynamic });

            var capsule = Shape.CreateCapsule(4, false, 0.5f, 1.0f, true, 0xFFFFFFFF, null, 1.0f);
            capsule.SetDefaultTextures(null, null, boxparmtex);
            level.Add(new Entity(capsule, new Vector3(0.0f, 0.0f, 10.0f), boxori) { PhysicsType = PhysicsObjectType.Dynamic });

            var cylinder = Shape.CreateCylinder(4, false, 0.5f, 1.0f, true, 0xFFFFFFFF, null, 1.0f);
            cylinder.SetDefaultTextures(null, null, boxparmtex);
            level.Add(new Entity(cylinder, new Vector3(2.0f, 0.0f, 10.0f), boxori) { PhysicsType = PhysicsObjectType.Dynamic });

            var car = new Physics.Vehicles.Vehicle();
            car.Position = new Vector3(7.0f, 0.0f, 2.0f);
            car.CreateCar();
            level.Add(car);

            var table = Piece.CreateCompound("Table",
                new[] { 
                    Shape.CreateBox(new Vector3(1.8f, 0.8f, 0.1f), 0xFFFFFFFF, 1.0f),
                    Shape.CreateBox(new Vector3(0.1f, 0.1f, 0.7f), 0xFFFFFFFF, 1.0f),
                    Shape.CreateBox(new Vector3(0.1f, 0.1f, 0.7f), 0xFFFFFFFF, 1.0f),
                    Shape.CreateBox(new Vector3(0.1f, 0.1f, 0.7f), 0xFFFFFFFF, 1.0f),
                    Shape.CreateBox(new Vector3(0.1f, 0.1f, 0.7f), 0xFFFFFFFF, 1.0f),
                },
                new[] { 
                    Matrix3x4.CreateTranslation(new Vector3(0, 0, 0.75f)),
                    Matrix3x4.CreateTranslation(new Vector3(-0.85f, -0.35f, 0.35f)),
                    Matrix3x4.CreateTranslation(new Vector3(-0.85f, 0.35f, 0.35f)),
                    Matrix3x4.CreateTranslation(new Vector3(0.85f, -0.35f, 0.35f)),
                    Matrix3x4.CreateTranslation(new Vector3(0.85f, 0.35f, 0.35f)),
                });
            level.Add(new Entity(table, new Vector3(9.0f, -8.0f, 0.0f)) { PhysicsType = PhysicsObjectType.Dynamic });

            level.Add(new Entity(CreateLogoPiece(), new Vector3(0.4f, -6, 1.5f)));

            var textrg = Matrix3x4.CreateTransform(Vector3.Zero, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -FloatUtil.HalfPi));
            var text3 = "[ALT] - Toggle Mouse Cursor\n[MMB] - Toggle Character Mode\n[WASD] - Movement\n[LMB] - Fire Projectile\n[Space] - Jump\n[Shift] - Toggle Sprint";
            var textm3 = UIFont.LargeFont.GetText3D(text3, Colour.White, 0.9f, null, textrg, 0.7f);
            level.Add(new Entity(textm3, new Vector3(3.5f, -7, 0.02f)));

            var textlf = Matrix3x4.CreateTransform(Vector3.Zero, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, FloatUtil.HalfPi));
            var text4 = "[ESC] - Toggle Main Menu\n[F11] - Toggle Full Screen\n[F1] - Toggle Status Bar\n[T] - Toggle Toolbar\n[I] - Toggle Information Panel";
            var textm4 = UIFont.LargeFont.GetText3D(text4, Colour.White, 0.9f, null, textlf, 0.7f);
            level.Add(new Entity(textm4, new Vector3(-3.3f, -10, 0.02f)));

            var textbk = Matrix3x4.CreateTransform(Vector3.Zero, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, FloatUtil.Pi));
            var text5 = "[RMB] (Drag up/down) - Change Time of Day\n[MOUSEWHEEL] - Change Movement Speed";
            var textm5 = UIFont.LargeFont.GetText3D(text5, Colour.White, 0.9f, null, textbk, 0.7f);
            level.Add(new Entity(textm5, new Vector3(2, -12, 0.02f)));

            var text6 = "[E] - Enter/Exit Vehicle, or\n[E] - Pick Up / Drop Object\n(Character Mode only)";
            var textm6 = UIFont.LargeFont.GetText3D(text6, Colour.White, 0.9f, null, null, 0.7f);
            level.Add(new Entity(textm6, new Vector3(6, -3, 0.02f)));

            var text7 = "[L] - Toggle Vehicle Lights\n[1] - Spawn Vehicle\n[2] - Reset Vehicle\n(While in a Vehicle)";
            var textm7 = UIFont.LargeFont.GetText3D(text7, Colour.White, 0.9f, null, null, 0.7f);
            level.Add(new Entity(textm7, new Vector3(6, 6, 0.02f)));

            var text8 = Patrons.CodeContributorInfo + "\n\n" + string.Join('\n', Patrons.CodeContributors);
            var textm8 = UIFont.LargeFont.GetText3D(text8, Colour.White, 0.9f, new Vector2(700, 1e6f), null, 0.7f);
            level.Add(new Entity(textm8, new Vector3(-12, -5, 0.02f)));

            var textcrawlpos = new Vector3(0, 0, 0);
            var textcrawlori = Quaternion.CreateFromAxisAngle(Vector3.UnitX, 1.0f);
            var textcrawlmat = Matrix3x4.Identity;//.CreateTransform(Vector3.Zero, textcrawlori);
            var text9 = Patrons.Thanks + "\n\n" + string.Join('\n', Patrons.AllPatrons) + "\n\n" + Patrons.Apology;
            var textm9 = UIFont.LargeFont.GetText3D(text9, Colour.White, 0.9f, new Vector2(700, 1e6f), textcrawlmat, 0.7f);
            var textcrawl = new Entity(textm9, textcrawlpos, textcrawlori);
            level.Add(textcrawl);


            var cloud1 = Shape.CreateSphere(4, false, 0.5f);
            cloud1.SetCoreShader<CloudShader>(ShaderBucket.CloudAndFog2);
            level.Add(new Entity(cloud1, new Vector3(-1.0f, -5.5f, 0.25f)));

            var cloud2 = Shape.CreateSphere(4, false, 3.5f);
            cloud2.SetCoreShader<CloudShader>(ShaderBucket.CloudAndFog2);
            level.Add(new Entity(cloud2, new Vector3(-9.0f, 8.5f, 1.25f)));

            var glass1 = Shape.CreateSphere(4, false, 1.0f);
            glass1.SetCoreShader<RefractShader>(ShaderBucket.Translucency);
            level.Add(new Entity(glass1, new Vector3(-3.0f, -6.0f, 0.5f)));

            //var glass2 = Shape.CreateSphere(4, false, 0.75f);
            //glass2.SetCoreShader<RefractShader>(ShaderBucket.Translucency);
            //level.Add(new Entity(glass2, new Vector3(-4.5f, -7.0f, 0.5f)));

            var glass3 = Shape.CreateBox(Vector3.One, 0xFFFFFFFF, 0.1f);
            glass3.SetCoreShader<RefractShader>(ShaderBucket.Translucency);
            level.Add(new Entity(glass3, new Vector3(10.5f, -1.0f, 0.5f)) { PhysicsType = PhysicsObjectType.Dynamic });

            for (int i = 0; i <= 10; i++)
            {
                var pos = new Vector3(9.0f, i - 5.0f, size + dropheight);
                var glassn = Shape.CreateSphere(4, false, size, 0xFFFFFFFF, 1.0f);
                glassn.SetCoreShader<RefractShader>(ShaderBucket.Translucency);
                level.Add(new Entity(glassn, pos) { PhysicsType = PhysicsObjectType.Dynamic });
            }


            var light1dir = Vector3.Normalize(new Vector3(0, -0.5f, -1));
            var light1 = Light.CreateSpot(Vector3.Zero, light1dir, Vector3.UnitX, -Vector3.UnitY, Vector3.One, 1, 5, 2, 0.5f, 0.9f);
            var light1e = new Entity(light1, new Vector3(-2.25f, 0.1f, 2.0f));
            level.Add(light1e);

            var light2 = Light.CreatePoint(Vector3.Zero, Vector3.One, 1, 3, 2);
            level.Add(new Entity(light2, new Vector3(5.0f, 0, 1.0f)));

            var light3 = Light.CreateCapsule(Vector3.Zero, new Vector3(0, 5, 0), Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, Vector3.One, 1, 0.9f, 2);
            level.Add(new Entity(light3, new Vector3(0.0f, 4.5f, 0.2f)));

            var t = 0.0f;
            var p1 = light1e.Position;
            level.UpdateAction = (elapsed) =>
            {
                t += elapsed;
                var fr = t;
                var fx = MathF.Cos(fr);
                var fy = MathF.Sin(fr);
                var pos = p1 + new Vector3(fx, fy, 0);
                light1e.SetPosition(pos);

                var tcspd = elapsed * 0.3f;
                var tcp = textcrawl.Position + textcrawlori.Multiply(new Vector3(0, tcspd, 0));
                if (tcp.Z > 100) tcp = textcrawlpos;
                textcrawl.SetPosition(tcp);
            };

            return scene;
        }
        
        public static Scene CreateLoadingScene(SceneManager sceneMan)
        {
            var rnd = new Random((int)DateTime.Now.Ticks / 1000000);//approx 1sec intervals
            var level = new Level() { Name = "Loading Level" };
            var scene = CreateEarthScene(sceneMan, null, level, false);
            scene.Name = "LoadingScene";
            //scene.Player.UI.Visible = false;
            scene.Player.FirstPersonMode = false;
            scene.Player.TimeOfDayControl = rnd.NextFloat(3.0f, 21.0f);

            //var albotex = Texture.CreateOnePx(new Color(0.3f, 0.3f, 0.3f, 1.0f));
            //var normtex = Texture.CreateOnePx(new Color(0.5f, 0.5f, 1.0f, 1.0f));
            //var parmtex = Texture.CreateOnePx(new Color(0.5f, 0.2f, 1.0f, 1.0f));

            //var ground = Shape.CreateQuad(true, true, 20);
            //ground.SetDefaultTextures(albotex, normtex, parmtex);
            //level.Add(new Entity(ground, new Vector3(0, 0, 0)));

            var size = 0.1f;
            var albotex = Texture.CreateOnePx(Colour.White);
            var normtex = Texture.CreateOnePx(new Colour(0.5f, 0.5f, 1.0f, 1.0f));
            var parmtex = Texture.CreateOnePx(new Colour(0.9f, 0.0f, 1.0f, 1.0f));
            var mesh0 = Shape.CreateSphere(4, false, size);
            mesh0.SetDefaultTextures(albotex, normtex, parmtex);
            mesh0.ShaderInputs = mesh0.Shader.CreateShaderInputs();
            mesh0.ShaderInputs.SetFloat(0x83DDF493, 0.1f);//"EmissiveMult"
            var mesh1 = Shape.CreateSphere(4, false, size);
            mesh1.SetCoreShader<RefractShader>(ShaderBucket.Translucency);


            parmtex = Texture.CreateOnePx(new Colour(0.5f, 0.9f, 1.0f, 1.0f));
            var mesh = Shape.CreateSphere(4, false, size);
            mesh.SetDefaultTextures(albotex, normtex, parmtex);

            var t = rnd.NextFloat(0.0f, 30.0f);
            var num = 40;
            var frot = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1.5707963f);
            Vector3 entPos(int i)
            {
                var f = (float)i / num;
                var fr = f * 6.2831853f + t;
                var fx = MathF.Cos(fr);
                var fy = MathF.Sin(fr);
                var pos = new Vector3(-fx, fy, fx * fy);
                var quat = frot * Quaternion.CreateFromAxisAngle(Vector3.UnitY, t * 0.2f);
                return quat.Multiply(pos);
            }

            var ents = new Entity[num];
            for (int i = 0; i < num; i++)
            {
                var pos = entPos(i);
                var ent = new Entity((i == 0) ? mesh0 : (i == 1) ? mesh1 : mesh, pos);
                ents[i] = ent;
                level.Add(ent);
            }

            var logoent = new Entity(CreateLogoPiece(), new Vector3(-0.5f, 0, 0.4f));
            var patronent = new Entity(CreatePatronPiece(), new Vector3(-2.0f, 0, -1.4f));
            var loadingent = new Entity(CreateLoadingPiece(), new Vector3(-2.0f, 0, 1.5f));
            level.Add(logoent);
            level.Add(patronent);
            level.Add(loadingent);

            var wasdisabled = true;
            level.UpdateAction = (elapsed) =>
            {
                level.IsLoading = scene.DontRender;//don't switch this level back on automatically
                if (scene.DontRender)
                {
                    wasdisabled = true;
                    return;
                }
                if (wasdisabled)
                {
                    scene.Camera.FollowEntity.Position = new Vector3(0, -2, 0);
                    scene.Camera.TargetRotation = Vector3.Zero;
                    scene.Camera.TargetDistance = 1.0f;//zoomzoom
                    scene.Player.TimeOfDayControl = rnd.NextFloat(3.0f, 21.0f);
                    scene.InvalidateEnvironmentMap();
                    patronent.SetPiece(CreatePatronPiece());
                    wasdisabled = false;
                }
                t += elapsed;
                for (int i = 0; i < num; i++)
                {
                    var pos = entPos(i);
                    ents[i].SetPosition(pos);
                }
            };

            return scene;
        }

        public static Piece CreateLogoPiece()
        {
            var textupq = Quaternion.CreateFromAxisAngle(Vector3.UnitX, FloatUtil.HalfPi);
            var textup1 = Matrix3x4.CreateTransform(Vector3.Zero, textupq);
            var textup2 = Matrix3x4.CreateTransform(new Vector3(0, 0, -0.4f), textupq);
            var textm1 = UIFont.LargeFont.GetText3D("CodeX", Colour.White, 0.9f, null, textup1);
            var textm2 = UIFont.LargeFont.GetText3D("by dexyfex", Colour.White, 0.9f, null, textup2, 0.5f);
            var textp1 = new Piece(200.0f, textm1, textm2);
            return textp1;
        }
        public static Piece CreatePatronPiece()
        {
            var name = Patrons.PatronOfTheMoment(out var type);
            var text = type + " of the moment - " + name + " - Thanks!";
            var textupq = Quaternion.CreateFromAxisAngle(Vector3.UnitX, FloatUtil.HalfPi);
            var textup1 = Matrix3x4.CreateTransform(Vector3.Zero, textupq);
            var textm1 = UIFont.LargeFont.GetText3D(text, Colour.White, 0.9f, new Vector2(1000.0f), textup1, 0.4f);
            var textp1 = new Piece(200.0f, textm1);
            return textp1;
        }
        public static Piece CreateLoadingPiece()
        {
            var text = "Loading...";
            var textupq = Quaternion.CreateFromAxisAngle(Vector3.UnitX, FloatUtil.HalfPi);
            var textup1 = Matrix3x4.CreateTransform(Vector3.Zero, textupq);
            var textm1 = UIFont.LargeFont.GetText3D(text, Colour.White, 0.9f, new Vector2(1000.0f), textup1, 0.4f);
            var textp1 = new Piece(200.0f, textm1);
            return textp1;
        }

    }
}
