using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using CodeX.Core.Numerics;
using CodeX.Core.UI;

namespace CodeX.Core.Engine
{
    public class Scene
    {
        public string Name;
        public SceneManager SceneMan;
        public Game Game;
        public Player Player;
        public Camera Camera;
        public double CurrentRealTime = 0;
        public float CurrentElapsedTime = 0;
        public InputManager CurrentInputManager = null;
        public List<Level> FixedLevels = new List<Level>();//levels that will always exist for the scene's lifetime
        public List<SceneView> SceneViews = new List<SceneView>();
        public SceneView DefaultView;
        public Light DefaultAmbientLight;
        public Light DefaultDirectionalLight;
        public float TimeOfDay;
        public Weather Weather;
        public bool DontRender;//if true, won't be rendered
        public List<UIControl> UIControls;


        public Scene(SceneManager sceneMan, string name = null)
        {
            SceneMan = sceneMan;
            Name = name;
        }

        public void SetWindowSize(int w, int h)
        {
            if (Camera != null)
            {
                Camera.SetWindowSize(w, h);
            }
        }

        public void Dispose()
        {
            for (int i = 0; i < FixedLevels.Count; i++)
            {
                FixedLevels[i].Dispose();
            }
            if (UIControls != null)
            {
                SceneMan.UIScene.Control.Remove(UIControls);
                UIControls = null;
            }
        }

        public void InvalidateEnvironmentMap(bool immediate = true)
        {
            for (int i = 0; i < SceneViews.Count; i++)
            {
                var v = SceneViews[i];
                if (v.Params.Type == SceneViewType.EnviroMap)
                {
                    v.Invalidate(immediate);
                }
            }
        }



        public void CreateDefaultPlayer(bool createUI = true)
        {
            Player = new Player(this, createUI);
        }
        public void CreateDefaultCamera()
        {
            Camera = new Camera();
            Camera.FollowEntity = Player;
            DefaultView = SceneView.CreateDefault(this);
            Player.SetCamera(Camera);
        }
        public void CreateDefaultWeather()
        {
            Weather = new Weather(this);
        }




        public void AddFixedLevel(Level l)
        {
            l.SetScene(this);
            FixedLevels.Add(l);
        }
        public void RemoveFixedLevel(Level l)
        {
            FixedLevels.Remove(l);
        }



        public void AddUIControl(UIControl c)
        {
            if (UIControls == null) UIControls = new List<UIControl>();
            UIControls.Add(c);
            SceneMan.UIScene.Control.Add(c);
        }
        public void RemoveUIControl(UIControl c)
        {
            UIControls?.Remove(c);
            SceneMan.UIScene.Control.Remove(c);
        }



        public virtual void Update(float elapsed, InputManager input)
        {
            CurrentRealTime += elapsed;
            CurrentElapsedTime = elapsed;
            CurrentInputManager = input;

            for (int i = 0; i < FixedLevels.Count; i++)
            {
                FixedLevels[i].Update(elapsed);
            }

            if (DontRender == false)
            {
                if (Player != null)
                {
                    Player.Update(elapsed);
                }
            }

            if (Camera != null)
            {
                Camera.Update(elapsed);
            }
            if (Weather != null)
            {
                Weather.Update(elapsed);
            }

            var curLevel = Camera.FollowEntity.Level;
            if (curLevel != null)
            {
                if (DontRender && (curLevel.IsLoading == false))
                {
                    DontRender = false;
                    InvalidateEnvironmentMap();
                }
            }

            if (DontRender) return;


            SceneViews.Clear();
            SceneViews.Add(DefaultView);
            for (int i = 0; i < FixedLevels.Count; i++)
            {
                FixedLevels[i].GetSceneViews(SceneViews);
            }


            for (int i = 0; i < SceneViews.Count; i++) //update the views and find all their entities - load in required levels and pieces
            {
                var view = SceneViews[i];

                if (view.Update())
                {
                
                    while (view != null) //iterate view cascades and get entities for each
                    {

                        for (int p = 0; p < view.Projections.Count; p++)
                        {
                            var proj = view.Projections[p];
                            proj.Level.GetEntities(proj);
                        }

                        view = view.Cascade;
                    }

                }

            }

            for (int i = 0; i < FixedLevels.Count; i++)
            {
                FixedLevels[i].PreRender();
            }

        }


        public virtual bool ContentThreadProc()
        {
            var itemsPending = false;
            for (int i = 0; i < FixedLevels.Count; i++)
            {
                var b = FixedLevels[i].ContentThreadProc();
                itemsPending = itemsPending || b;
            }
            return itemsPending;
        }

        public override string ToString()
        {
            return Name ?? base.ToString();
        }
    }



    public class SceneRayIntersection
    {
        public Ray Ray;
        public SceneRayIntersectionFlags Flags;
        public SceneViewProjection CurrentHitProjection;
        public float CurrentHitDist;
        public Entity CurrentHitEntity;
        public Piece CurrentHitPiece;
        public Light CurrentHitLight;
        public Model CurrentHitModel;
        public Mesh CurrentHitMesh;
        public Bone CurrentHitBone;
        public int CurrentHitInst;


        public void Reset()
        {
            CurrentHitProjection = null;
            CurrentHitDist = float.MaxValue;
            CurrentHitEntity = null;
            CurrentHitPiece = null;
            CurrentHitLight = null;
            CurrentHitModel = null;
            CurrentHitMesh = null;
            CurrentHitBone = null;
            CurrentHitInst = -1;
        }

        public Vector3 GetHitPosition()
        {
            return Ray.Position + Ray.Direction * CurrentHitDist;
        }

        public bool Flag(SceneRayIntersectionFlags f)
        {
            return (Flags & f) != 0;
        }
        public void SetFlagsFromSelectionMode(string mode)
        {
            switch (mode)
            {
                case "Entity": Flags = SceneRayIntersectionFlags.Entity; break;
                case "Light": Flags = SceneRayIntersectionFlags.Light; break;
                case "Collision": Flags = SceneRayIntersectionFlags.Collision; break;
                default: Flags = SceneRayIntersectionFlags.None; break;
            }
        }

    }

    [Flags]
    public enum SceneRayIntersectionFlags : uint
    {
        None = 0,
        Entity = 1,
        Light = 2,
        Collision = 4,

    }



}
