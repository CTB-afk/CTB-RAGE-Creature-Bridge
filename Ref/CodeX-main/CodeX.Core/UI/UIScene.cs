using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Shaders;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Numerics;

namespace CodeX.Core.UI
{
    public class UIScene : Scene
    {
        public SceneView OverlayView;
        public UICanvas MainCanvas;
        public UIControl Control;


        public UIScene(SceneManager sceneMan) : base(sceneMan, "UIScene")
        {

            DefaultAmbientLight = Light.CreateAmbient(false, new Vector3(0.2f), new Vector3(0.4f), new Vector3(0.2f), new Vector3(0.4f), 1.0f);
            DefaultDirectionalLight = Light.CreateDirectional(new Vector3(0.0f, 0.0f, -1.0f), new Vector3(2.0f, 2.0f, 2.0f), new Vector3(0.5f, 0.5f, 0.5f), 1.0f);


            OverlayView = SceneView.CreateOverlay(this);
            OverlayView.LocalOnly = true;//only need one projection for this
            OverlayView.Params.Order = 100000000;//this really should be last
            MainCanvas = new UICanvas(this);
            Control = MainCanvas.Control;

            if (UIDebug.DebugEnabled)
            {
                Control.Add(new UIDebug());
            }
        }


        public override void Update(float elapsed, InputManager input)
        {
            //base.Update(elapsed, input);
            CurrentRealTime += elapsed;
            CurrentElapsedTime = elapsed;
            CurrentInputManager = input;


            Camera = SceneMan.Camera;
            if (Camera == null) return;
            DefaultDirectionalLight.Params.Direction = Camera.CurrentLevel?.Scene?.DefaultDirectionalLight?.Params.Direction ?? -Vector3.UnitZ;
            
            MainCanvas.SetSize(Camera.Width, Camera.Height);
            MainCanvas.SetTime(elapsed, CurrentRealTime);
            MainCanvas.ProcessInputs(input);
            MainCanvas.Update();
            
            OverlayView.Camera = Camera;
            OverlayView.Update();
            OverlayView.ClearProjections();
            OverlayView.LocalProjection.Clear();
            OverlayView.LocalProjection.Entities.Add(MainCanvas.OverlayEntity);

            SceneViews.Clear();
            SceneViews.AddRange(MainCanvas.AdditionalViews);
            SceneViews.Add(MainCanvas);
            SceneViews.Add(OverlayView);

        }


    }


    public class UICanvas : SceneView
    {
        public Level Level;
        public Texture Texture;
        public Mesh OverlayMesh;
        public Entity OverlayEntity;//used to render the texture into an overlay view
        public UIEntity ControlEntity;//used to render the UI controls into the texture
        public UIControl Control;//the root control to render for this canvas
        public float ControlScaling = 1.0f;//how many control pixels per canvas pixel
        public float ElapsedTime;
        public double CurrentTime;
        public float Alpha = 1.0f;
        public Vector2 MousePosition;
        public Vector2 MouseDelta;
        public Vector2 MouseDragStart;
        public Vector3 ControlDragStart;
        public List<UIControl> HoveredControls = new();
        public UIControl FocusedControl;
        public UIControl PressedControl;
        public UIControl DraggedControl;
        public InputKeys KeyModifiers;
        public List<SceneView> AdditionalViews = new();//if any controls need to render custom textures
        public ConcurrentQueue<Action> InvokeActions = new();

        public UICanvas(UIScene scene)
        {
            Scene = scene;
            RenderEveryFrame = true;
            Params.Type = SceneViewType.Texture;
            Params.Shading = SceneViewShading.Forward;
            Params.LodLevel = 0;
            Params.Order = 10000;//render this before the overlay, but allow child views to render first
            Params.Width = 1920;//currently this gets updated later from the camera - TODO: fix
            Params.Height = 1080;
            Params.SampleCount = -1;//uses MSAA setting
            Params.SampleQuality = -1;

            Level = new Level("UI Level");
            LocalProjection.Level = Level;//this is needed for the renderer!

            Texture = new Texture();
            Texture.SourceView = this;
            Texture.Sampler = TextureSampler.PointClamp;
            //Texture = Texture.CreateChecker(8, 64, 0xFFFFFFFF, 0x00FFFFFF);//just testing

            OverlayMesh = Shape.CreateQuad(true, true, 1.0f);
            OverlayMesh.SetOverlayShader<OverlayShader>(ShaderBucket.Overlay0);
            OverlayMesh.ShaderInputs = OverlayMesh.Shader.CreateShaderInputs();
            OverlayMesh.ShaderInputs.SetUInt32(0xE1AFD0BC, 1u);//"TransformMode"
            OverlayMesh.ShaderInputs.SetUInt32(0x3F492388, 0u);//"ShadingMode"
            OverlayMesh.ShaderInputs.SetFloat(0x293C9122, Alpha);//"AlphaMult"
            OverlayMesh.Textures = new[] { Texture };
            OverlayEntity = new Entity(OverlayMesh);

            ControlEntity = new UIEntity(this);

            Control = new UIControl();
            Control.Canvas = this;
            Control.SetDesignSize(1920, 1080);
            Control.SortChildrenByOrder = true;
        }

        public override bool Update()
        {
            //return base.Update();
            AdditionalViews.Clear();

            while (InvokeActions.TryDequeue(out var action))
            {
                action();
            }

            Control.Update();

            Projections.Clear();
            Projections.Add(LocalProjection);

            LocalProjection.Entities.Clear();
            LocalProjection.Entities.Add(ControlEntity);

            return true;
        }
        public override bool RenderThreadSync()
        {
            //return base.RenderThreadSync();

            Control.RecurseUpdateChildrenArr();
            Control.RenderThreadSync();

            OverlayMesh.ShaderInputs.SetFloat(0x293C9122, Alpha);//"AlphaMult"

            return true;
        }

        public void SetSize(int w, int h)
        {
            if ((Params.Width == w) && (Params.Height == h)) return;

            Params.Width = w;
            Params.Height = h;

            var cw = w * ControlScaling;
            var ch = h * ControlScaling;

            ref var p = ref LocalProjection.Params;
            p.ViewMatrix = Matrix4x4.Identity;
            p.ViewInvMatrix = Matrix4x4.Identity;
            p.ProjMatrix = Matrix4x4.CreateOrthographicOffCenter(0, cw, ch, 0, -1000, 1000);
            p.ProjInvMatrix = Matrix4x4Ext.Invert(p.ProjMatrix);
            p.ViewProjMatrix = p.ProjMatrix;
            p.ViewProjInvMatrix = p.ProjInvMatrix;
            p.Position = Vector3.Zero;

            Control.SetSize(new Vector3(cw, ch, 0));

        }

        public void SetTime(float elapsed, double current)
        {
            ElapsedTime = elapsed;
            CurrentTime = current;
        }

        public void ProcessInputs(InputManager input)
        {
            var mousepos = new Vector2(input.MouseX, input.MouseY);
            var mousemoved = mousepos != MousePosition;
            var mousedown = input.IsButtonPressed("UIClick");
            var mousepressed = input.IsButtonJustPressed("UIClick");
            var mousereleased = input.IsButtonJustReleased("UIClick");
            MouseDelta = mousepos - MousePosition;
            MousePosition = mousepos;
            KeyModifiers = input.KeyModifiers;

            if (input.IsButtonJustPressed("ToggleUI"))
            {
                Control.Visible = !Control.Visible;
            }

            //if (mousemoved || mousepressed || mousereleased)//TODO: handle stationary mouse with animated controls movements?
            {
                for (int i = 0; i < HoveredControls.Count; i++)
                {
                    HoveredControls[i].Hovered = false;
                }
                HoveredControls.Clear();
                var ray = new Ray(new Vector3(MousePosition, -10), Vector3.UnitZ);
                RecurseHoverCheck(Control, ray);
                if (PressedControl != null)
                {
                    PressedControl.Pressed = PressedControl.Hovered;
                }
            }

            if (input.MouseCursorVisible)
            {
                if (!mousedown)//stops mouse control inputs if the user could click/drag the UI
                {
                    for (int i = 0; i < HoveredControls.Count; i++)
                    {
                        var c = HoveredControls[i];
                        if (c.CanFocus || c.CanDrag)
                        {
                            input.MouseControlDisableThisFrame = true;
                            break;
                        }
                    }
                }
                if ((FocusedControl != null) && FocusedControl.CaptureKeyStrokes)
                {
                    input.KeyControlDisableThisFrame = true;
                    for (int i = 0; i < input.KeyStrokes.Count; i++)
                    {
                        FocusedControl.KeyStroke(input.KeyStrokes[i]);
                    }
                }
                if (mousepressed)
                {
                    TryFocusHovered(true);//just for mouse, don't click if click missed the control
                    SetPressed(FocusedControl);
                    BeginDrag();
                    FocusedControl?.MouseDown(0, input.MouseClickCount);
                }
                if (mousereleased)
                {
                    if ((PressedControl != null) && PressedControl.Hovered)
                    {
                        PressedControl.Click(0);//only click if it was released while hovering over this button
                    }
                    SetPressed(null);
                    EndDrag();
                    FocusedControl?.MouseUp(0, input.MouseClickCount);
                }
            }
            if (input.IsButtonJustPressed("UIActivate"))//same as UIClick but for keys/buttons input
            {
                //TryFocusHovered(false);
                SetPressed(FocusedControl);
            }
            if (input.IsButtonJustReleased("UIActivate"))
            {
                PressedControl?.Click(0);
                SetPressed(null);
            }
            if (input.IsButtonJustPressed("UISecondary"))
            {
                //TryFocusHovered(false);//TODO: handle no-mouse situation!
                //FocusedControl?.Click(1);
            }
            if (input.IsButtonJustPressed("UILeft"))
            {
                TryFocusChange(-Vector2.UnitX);
            }
            if (input.IsButtonJustPressed("UIRight"))
            {
                TryFocusChange(Vector2.UnitX);
            }
            if (input.IsButtonJustPressed("UIDown"))
            {
                TryFocusChange(Vector2.UnitY);
            }
            if (input.IsButtonJustPressed("UIUp"))
            {
                TryFocusChange(-Vector2.UnitY);
            }
            if (input.IsButtonJustPressed("UICancel"))
            {
                SetFocus(null);
                //GoBack();
            }

            var scrollsens = InputManager.MouseWheelSensitivity.GetFloat() / 12.0f;//wheel delta usually +-120, and input sensitivity 0.1
            var scrollup = input.GetAnalogState("UIScrollUp");//mouse wheel doesn't normally get thru here due to being disabled when hovering UI
            var scrolldn = input.GetAnalogState("UIScrollDown");
            var scroll = scrollup - scrolldn + (input.MouseControlDisabledWheelDelta * scrollsens);
            if (scroll != 0)
            {
                var sc = (UIControl)null;
                for (int i = 0; i < HoveredControls.Count; i++)
                {
                    var c = HoveredControls[i];
                    if (c.CanScroll) sc = c;
                }
                sc?.Scroll(scroll);
            }

            if (DraggedControl != null)
            {
                var dd = MousePosition - MouseDragStart;
                var dp = ControlDragStart + new Vector3(dd, 0);//TODO: handle control transform - 3D dragging
                var ds = dp + DraggedControl.Size;
                var ps = (DraggedControl.Parent != null) ? DraggedControl.Parent.Size : DraggedControl.Size;
                if (DraggedControl.DragNoLimit == false)
                {
                    if (dp.X < 0) dp.X = 0;
                    if (dp.Y < 0) dp.Y = 0;
                    if (ds.X > ps.X) dp.X = ps.X - DraggedControl.Size.X;
                    if (ds.Y > ps.Y) dp.Y = ps.Y - DraggedControl.Size.Y;
                }
                DraggedControl.DragPosition = dp;
                input.MouseControlDisableThisFrame = true;
                input.SetMouseCursorTypeThisFrame(DraggedControl.MouseCursor);
            }
            else if (mousedown == false)
            {
                var cursor = InputMouseCursor.Default;
                for (int i = 0; i < HoveredControls.Count; i++)
                {
                    var c = HoveredControls[i];
                    if (c.CanFocus || (c.MouseCursor != InputMouseCursor.Default)) cursor = c.MouseCursor;
                }
                if (cursor != InputMouseCursor.Default)
                {
                    input.SetMouseCursorTypeThisFrame(cursor);
                }
            }

        }

        public void SetPressed(UIControl c)
        {
            if (PressedControl == c) return;
            if (PressedControl != null)
            {
                PressedControl.Pressed = false;
            }
            if (c != null)
            {
                c.Pressed = true;
            }
            PressedControl = c;
        }
        public void SetFocus(UIControl c)
        {
            if (FocusedControl == c) return;
            if (FocusedControl != null)
            {
                FocusedControl.SetFocusedBubble(false);
            }
            if (c != null)
            {
                c.SetFocusedBubble(true);
            }
            FocusedControl = c;
        }
        private void TryFocusHovered(bool allowreset)
        {
            var f = (UIControl)null;
            for (int i = 0; i < HoveredControls.Count; i++)
            {
                var c = HoveredControls[i];
                if (c.CanFocus == false) continue;
                //if ((f == null) || (c.Position.Z <= f.Position.Z))//this won't work properly if transform is involved!
                {
                    f = c;
                }
            }
            if ((f != null) || allowreset)
            {
                SetFocus(f);
            }
        }
        private void TryFocusChange(Vector2 dir)
        {
            var children = FocusedControl?.Parent?.Children;
            if (children == null) return;//TODO: auto focus a default control?

            var fcen = FocusedControl.Position + FocusedControl.Size * 0.5f;
            var dist = float.MaxValue;
            var t = (UIControl)null;
            for (int i = 0; i < children.Count; i++)
            {
                var c = children[i];
                if (c == FocusedControl) continue;
                if (c.CanFocus == false) continue;
                if (c.Visible == false) continue;
                var ccen = c.Position + c.Size * 0.5f;
                var crel = (ccen - fcen).XY();
                var cdist = crel.Length();
                if (cdist > dist) continue;
                var cdir = crel / Math.Max(cdist, 1e-5f);
                var cdot = Vector2.Dot(dir, cdir);
                if (cdot < 0.5f) continue;
                dist = cdist;
                t = c;
            }

            if (t != null)
            {
                SetFocus(t);
            }
        }
        private void RecurseHoverCheck(UIControl c, in Ray ray)
        {
            if (c.Visible == false) return;
            var rr = ray.Position - c.Position;
            var rp = c.UseTransform ? c.TransformInv.MultiplyW(rr) : rr;
            var rd = c.UseTransform ? c.TransformInv.MultiplyRot(ray.Direction).GetSafeNormal() : ray.Direction;
            var r = new Ray(rp, rd);
            var b = new BoundingBox(Vector3.Zero, c.Size);
            c.Hovered = r.Intersects(ref b);
            if (c.Hovered)
            {
                HoveredControls.Add(c);
            }
            if ((c.Hovered || (c.ClipMouse == false)) && (c.Children != null))
            {
                for (int i = 0; i < c.Children.Count; i++)
                {
                    RecurseHoverCheck(c.Children[i], r);
                }
            }
        }

        private void BeginDrag()
        {
            MouseDragStart = MousePosition;
            if (PressedControl == null) return;
            ControlDragStart = PressedControl.Position;
            DraggedControl = PressedControl;
            DraggedControl.Dragging = true;
            DraggedControl.DragPosition = ControlDragStart;
            DraggedControl.DragBegin();
        }
        private void EndDrag()
        {
            if (DraggedControl == null) return;
            DraggedControl.Dragging = false;
            DraggedControl.DragEnd();
            DraggedControl = null;
        }

        public void RemoveLater(UIControl c)//allows a control to be safely removed from its parent
        {
            if (c == null) return;
            Invoke(() =>
            {
                c.Parent?.Remove(c);
            });
        }
        public void Invoke(Action a)
        {
            if (a == null) return;
            InvokeActions.Enqueue(a);
        }
    }

    public class UIEntity : Entity
    {
        public static Piece ControlPiece;
        static UIEntity()
        {
            var m = Shape.CreateQuad(false, false, 1.0f);
            m.SetCoreShader<UIShader>(ShaderBucket.Solid);
            ControlPiece = new Piece(m);
        }

        public UICanvas Canvas;

        public UIEntity(UICanvas canvas) : base(ControlPiece)
        {
            Canvas = canvas;
        }

    }

}
