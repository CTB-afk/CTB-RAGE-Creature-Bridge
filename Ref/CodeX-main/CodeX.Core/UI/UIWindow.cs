using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.UI
{
    public class UIWindow : UIControl
    {
        public UIText TitleText;
        public UIControl ContentArea;//child controls should be added to this
        public UIButton CloseButton;//X button in the right of the title bar
        public float BorderWidth = 3;//thickness of the outer border
        public float BorderExtra = 3;//extra pixels to resize with inside the content area
        public float TitleHeight = 20;//height of the title bar
        public bool MinimiseOnClose = true;
        public bool Minimised = false;
        public bool Maximised = false;
        public bool CanResize = true;
        public bool FillHorizontal = false;
        public bool FillVertical = false;
        public UIAnchor Resizing;//current resizing direction(s)
        public Vector3 ResizeStartPos;//position of this control at start of resize
        public Vector3 ResizeStartSize;//size of this control at start of resize
        public Vector3 MinimumSize = new Vector3(100, 30, 0);//limit resizing to this range
        public Vector3 MaximumSize = new Vector3(100000, 100000, 0);
        public WindowAnimation WindowAnim;

        public static Setting WindowColourSetting = Settings.Register("UI.WindowColour", SettingType.Vector4, new Vector4(1, 1, 1, 0.9f), true);

        public UIWindow(string title, float w = 400, float h = 450, bool canClose = true, bool minimiseOnClose = true)
        {
            var bw2 = BorderWidth * 2;
            SetDesignSize(w, h);

            DrawBacking = true;
            BackColour = new ColourF(WindowColourSetting.GetVector4());
            ForeColour = ColourF.Black;
            CanFocus = true;
            CanDrag = true;
            NeedsRenderSync = true;
            BringToFrontOnFocus = true;
            ClipChildren = true;
            MinimiseOnClose = minimiseOnClose;

            TitleText = new UIText(title);
            TitleText.SetDesignPosition(BorderWidth, 2);
            TitleText.SetDesignSize(w - bw2 - (canClose ? 16 : 0), TitleHeight);
            TitleText.ForeColour = ColourF.Black;
            TitleText.ClipChildren = true;
            TitleText.TextAlign = UITextAlign.Left;
            TitleText.TextThresholds = new Vector2(0.3f, 0.7f);
            TitleText.Text = title;
            TitleText.Font = UIFont.SmallFont;
            TitleText.Anchor = UIAnchor.Top | UIAnchor.Left | UIAnchor.Right;
            Add(TitleText);

            ContentArea = new UIControl();
            ContentArea.SetDesignPosition(BorderWidth, BorderWidth + TitleHeight);
            ContentArea.SetDesignSize(w - bw2, h - bw2 - TitleHeight);
            ContentArea.Anchor = UIAnchor.All;
            ContentArea.BackColour = new ColourF(0.0f, 0.0f, 0.0f, 0.75f);
            ContentArea.DrawBacking = true;
            ContentArea.ClipChildren = true;
            //ContentArea.CanFocus = true;
            Add(ContentArea);

            if (canClose)
            {
                var cbsiz = TitleHeight - bw2;//14
                var cboff = BorderWidth + 1;
                CloseButton = new UIButton("");
                CloseButton.Texture = MinimiseOnClose ? UIIcons.MinimiseButton.Default : UIIcons.CloseButton.Default;
                CloseButton.TextureMode = UITextureMode.DistanceField;
                CloseButton.Anchor = UIAnchor.Top | UIAnchor.Right;
                CloseButton.SetDesignSize(cbsiz, cbsiz);
                CloseButton.SetDesignPosition(w - cbsiz - cboff, cboff);
                CloseButton.ClickAnimColour.OffColour = new ColourF(0, 0, 0, 0.5f);
                CloseButton.ClickAnimColour.OnColour = new ColourF(0, 0, 0, 0.7f);
                CloseButton.HoverAnimColour.OnColour = new ColourF(0, 0, 0, 0.3f);
                CloseButton.FocusAnimColour.OnColour = new ColourF(0, 0, 0, 0.1f);
                CloseButton.OnClick += CloseButton_OnClick;
                Add(CloseButton);
            }

            WindowAnim = new WindowAnimation(this);
            SetAnims(WindowAnim);
        }

        protected override void AnchorChildren()
        {
            if (Minimised) return;
            if ((WindowAnim != null) && WindowAnim.Minimise) return;
            base.AnchorChildren();
        }

        public override void MouseDown(int button, int clicks)
        {
            base.MouseDown(button, clicks);
            if (clicks != 2) return;
            var p = Parent;
            if (p == null) return;
            var ps = p.Size;
            var ms = MaximumSize;
            if (ps.X > ms.X) return;
            if (ps.Y > ms.Y) return;
            var mp = CanvasToClient(new Vector3(Canvas.MousePosition, 0));
            var bw = BorderWidth + BorderExtra;
            if (mp.X <= bw) return;
            if (mp.X >= Size.X - bw) return;
            if (mp.Y <= BorderWidth) return;
            if (mp.Y >= TitleHeight) return;

            if (Minimised || WindowAnim.Minimise || WindowAnim.MinRestore)
            {
                return;
            }
            else if (Maximised || WindowAnim.Maximise || WindowAnim.MaxRestore)
            {
                WindowAnim.MaxRestore = true;
            }
            else
            {
                WindowAnim.MaximiseStartPos = Position;
                WindowAnim.MaximiseStartSize = Size;
                WindowAnim.Maximise = true;
            }

        }
        public override void DragBegin()
        {
            base.DragBegin();
            if (Minimised || WindowAnim.Minimise || WindowAnim.MinRestore)
            {
                WindowAnim.MinRestore = true;
                Dragging = false;
                return;
            }
            if (Maximised || WindowAnim.Maximise || WindowAnim.MaxRestore)
            {
                Dragging = false;
                return;
            }
            if (CanResize == false) return;
            Resizing = GetMouseResizeDir();
            ResizeStartPos = DragPosition;
            ResizeStartSize = Size;
            DragNoLimit = Resizing != UIAnchor.None;
        }
        public override void DragEnd()
        {
            base.DragEnd();
            if (Minimised) return;
            if (Maximised) return;
            if (CanResize == false) return;
            Resizing = UIAnchor.None;
            DragNoLimit = false;
        }

        public override void RenderThreadSync()
        {
            MouseCursor = InputMouseCursor.Default;
            if (CanResize && (Minimised == false) && (Maximised == false))
            {
                if (Resizing != UIAnchor.None)
                {
                    var dp = DragPosition;
                    var ps = Parent != null ? Parent.Size : new Vector3(float.MaxValue);
                    var d = dp - ResizeStartPos;
                    var s = Size;
                    var p = Position;
                    var rl = (Resizing & UIAnchor.Left) != 0;
                    var rr = (Resizing & UIAnchor.Right) != 0;
                    var rt = (Resizing & UIAnchor.Top) != 0;
                    var rb = (Resizing & UIAnchor.Bottom) != 0;
                    p.X = rl ? Math.Max(dp.X, 0) : p.X;
                    p.Y = rt ? Math.Max(dp.Y, 0) : p.Y;
                    if (rl) s.X = ResizeStartSize.X - d.X - (p.X - dp.X);
                    if (rr) s.X = ResizeStartSize.X + d.X;
                    if (rt) s.Y = ResizeStartSize.Y - d.Y - (p.Y - dp.Y);
                    if (rb) s.Y = ResizeStartSize.Y + d.Y;
                    var os = s;
                    var maxsize = Vector3.Min(MaximumSize, ps - p);
                    s = Vector3.Min(s, maxsize);
                    s = Vector3.Max(s, MinimumSize);
                    var es = s - os;
                    if (rl) p.X -= es.X;
                    if (rt) p.Y -= es.Y;
                    SetSize(s);
                    SetPosition(p);
                    DragPosition = Position;//don't move later when resizing
                    FillHorizontal = (s.X == ps.X);
                    FillVertical = (s.Y == ps.Y);
                }
                if (Resizing != UIAnchor.None || Hovered)
                {
                    var rs = Dragging ? Resizing : GetMouseResizeDir();
                    var rsl = (rs & UIAnchor.Left) != 0;
                    var rsr = (rs & UIAnchor.Right) != 0;
                    var rst = (rs & UIAnchor.Top) != 0;
                    var rsb = (rs & UIAnchor.Bottom) != 0;
                    if (rsl && rst || rsr && rsb) MouseCursor = InputMouseCursor.SizeNWSE;
                    else if (rsl && rsb || rsr && rst) MouseCursor = InputMouseCursor.SizeNESW;
                    else if (rsl || rsr) MouseCursor = InputMouseCursor.SizeWE;
                    else if (rst || rsb) MouseCursor = InputMouseCursor.SizeNS;
                }
            }
            if ((WindowAnim.IsActive == false) && (Minimised == false) && (Resizing == UIAnchor.None))
            {
                var ps = Parent != null ? Parent.Size : new Vector3(float.MaxValue);
                var s = Size;
                if (Maximised)
                {
                    if (s != ps)
                    {
                        SetSize(ps);
                    }
                }
                else if (FillHorizontal || FillVertical)
                {
                    var ts = s;
                    if (FillHorizontal) ts.X = ps.X;
                    if (FillVertical) ts.Y = ps.Y;
                    if (s != ts)
                    {
                        SetSize(ts);
                    }
                }
            }
            base.RenderThreadSync();
        }

        private UIAnchor GetMouseResizeDir()
        {
            var rs = UIAnchor.None;
            var mp = CanvasToClient(new Vector3(Canvas.MousePosition, 0));
            var bw = BorderWidth + BorderExtra;
            if (mp.X <= bw) rs |= UIAnchor.Left;
            if (mp.X >= Size.X - bw) rs |= UIAnchor.Right;
            if (mp.Y <= BorderWidth) rs |= UIAnchor.Top;//don't add extra resizing area on the titlebar
            if (mp.Y >= Size.Y - bw) rs |= UIAnchor.Bottom;
            return rs;
        }


        public void Show(UIControl parent)
        {
            if (parent == null) return;//can't add to nothing
            if (Parent != null) return;//already visible!
            WindowAnim.Close = false;
            WindowAnim.Closed = false;
            parent.Add(this);
        }
        public void Close(bool animate = true)
        {
            if (Minimised) return;
            if (WindowAnim.Minimise) return;
            if (WindowAnim.MinRestore) return;
            if (WindowAnim.MaxRestore) return;
            if (WindowAnim.Close) return;
            if (animate == false) WindowAnim.Value = 1;
            WindowAnim.MinimiseStartPos = Position;
            WindowAnim.MinimiseStartSize = Size;
            if (MinimiseOnClose) WindowAnim.Minimise = true;
            else WindowAnim.Close = true;
        }

        private void CloseButton_OnClick(UIControl control, int button)
        {
            Close();
        }

        public class WindowAnimation : UIAnim
        {
            public UIWindow Window;
            public bool Close;
            public bool Closed;
            public bool Maximise;
            public bool Minimise;
            public bool MinRestore;
            public bool MaxRestore;
            public bool BarShift;
            public Vector3 MaximiseStartPos;
            public Vector3 MaximiseStartSize;
            public Vector3 MinimiseStartPos;
            public Vector3 MinimiseStartSize;
            public Vector3 MinimisePos;
            public Vector3 BarShiftPos;
            public List<UIWindow> MinimisedList;//for temp use when compacting minimised windows
            public float FocusAnimSpeed = 5.0f;
            public float FocusAnimVal = 0.0f;
            public float FocusOnAlpha = 1.0f;
            public float FocusOffAlpha = 0.8f;
            public float HoverAnimSpeed = 5.0f;
            public float HoverAnimVal = 0.0f;
            public float HoverOnAlphaAdd = 0.1f;

            public bool IsActive => (Close || Maximise || Minimise || MinRestore || MaxRestore || BarShift);

            public WindowAnimation(UIWindow window, float speed = 5) : base(window, speed)
            {
                Window = window;
            }

            public override void Update()
            {
                FocusAnimVal = CalcNewValue(Window.Focused, FocusAnimVal, FocusAnimSpeed);
                HoverAnimVal = CalcNewValue(Window.Hovered, HoverAnimVal, HoverAnimSpeed);
                Window.Alpha = FloatUtil.Saturate(FloatUtil.Lerp(FocusOffAlpha, FocusOnAlpha, FocusAnimVal) + (HoverOnAlphaAdd * HoverAnimVal));

                if (Close)
                {
                    CloseProc();
                }
                else if (Maximise)
                {
                    MaximiseProc();
                }
                else if (Minimise)
                {
                    MinimiseProc();
                }
                else if (MinRestore)
                {
                    MinRestoreProc();
                }
                else if (MaxRestore)
                {
                    MaxRestoreProc();
                }
                else if (BarShift)
                {
                    BarShiftProc();
                }

            }
            private void CloseProc()
            {
                UpdateValue(true);
                Window.Alpha *= FloatUtil.Saturate(1.0f - Value);
                if ((Value >= 1.0f) && (Closed == false))
                {
                    Value = 0;
                    Close = false;
                    Closed = true;
                    Window.Canvas?.RemoveLater(Window);
                }
            }
            private void MaximiseProc()
            {
                UpdateValue(true);

                var startpos = MaximiseStartPos;
                var startsiz = MaximiseStartSize;
                var targetpos = Vector3.Zero;
                var targetsiz = GetMaximiseSize();
                var curpos = Vector3.Lerp(startpos, targetpos, Value);
                var cursiz = Vector3.Lerp(startsiz, targetsiz, Value);
                Window.SetPosition(curpos);
                Window.SetSize(cursiz);
                if (Value >= 1.0f)
                {
                    Value = 0;
                    Maximise = false;
                    Window.Maximised = true;
                }
            }
            private void MinimiseProc()
            {
                UpdateValue(true);

                var startpos = MinimiseStartPos;
                var startsiz = MinimiseStartSize;
                var targetpos = GetMinimisePos();
                var targetsiz = GetMinimiseSize();
                var curpos = Vector3.Lerp(startpos, targetpos, Value);
                var cursiz = Vector3.Lerp(startsiz, targetsiz, Value);
                MinimisePos = targetpos;
                Window.Position = curpos;
                Window.Size = cursiz;
                var tw = cursiz.X - Window.BorderWidth * 2 - 16;
                if (Value >= 1.0f)
                {
                    Value = 0;
                    Minimise = false;
                    Window.Minimised = true;
                    Window.CloseButton.Visible = false;
                    Window.SetPosition(targetpos);
                    tw += 16;//don't need space for the button there anymore
                }
                Window.TitleText.SetDesignSize(tw, Window.TitleHeight);

            }
            private void MinRestoreProc()
            {
                UpdateValue(true);

                Window.CloseButton.Visible = true;
                var startpos = MinimisePos;
                var startsiz = GetMinimiseSize();
                var targetpos = MinimiseStartPos;
                var targetsiz = MinimiseStartSize;
                var curpos = Vector3.Lerp(startpos, targetpos, Value);
                var cursiz = Vector3.Lerp(startsiz, targetsiz, Value);
                Window.Position = curpos;
                Window.Size = cursiz;

                var tw = cursiz.X - Window.BorderWidth * 2;
                if (Value >= 1.0f)
                {
                    Value = 0;
                    MinRestore = false;
                    Window.Minimised = false;
                    Window.SetPosition(targetpos);
                    Window.SetSize(targetsiz);
                    tw -= 16;//add back the padding for the close button
                    AdjustAllMinimisedWindows();//remove the space in the bar that was made
                }
                Window.TitleText.SetDesignSize(tw, Window.TitleHeight);

            }
            private void MaxRestoreProc()
            {
                UpdateValue(true);

                Window.CloseButton.Visible = true;
                var startpos = Vector3.Zero;
                var startsiz = GetMaximiseSize();
                var targetpos = MaximiseStartPos;
                var targetsiz = MaximiseStartSize;
                var curpos = Vector3.Lerp(startpos, targetpos, Value);
                var cursiz = Vector3.Lerp(startsiz, targetsiz, Value);
                Window.SetPosition(curpos);
                Window.SetSize(cursiz);

                if (Value >= 1.0f)
                {
                    Value = 0;
                    MaxRestore = false;
                    Window.Maximised = false;
                }

            }
            private void BarShiftProc()
            {
                UpdateValue(true);

                var curpos = Vector3.Lerp(MinimisePos, BarShiftPos, Value);
                Window.Position = curpos;

                if (Value >= 1.0f)
                {
                    Value = 0;
                    BarShift = false;
                    MinimisePos = BarShiftPos;
                }

            }

            private Vector3 GetMinimisePos()
            {
                var controls = Window?.Parent?.Children;
                if (controls == null) return Vector3.Zero;
                var ps = Window.Parent.Size;
                var s = GetMinimiseSize() + new Vector3(1, 1, 0);
                var count = 0;
                foreach (var c in controls)
                {
                    if (c is not UIWindow w) continue;
                    if (w.Minimised == false) continue;
                    count++;
                }
                var mx = Math.Max(1, (int)((ps.X - s.X) / s.X));
                var x = (count % mx) * s.X;
                var y = (count / mx) * s.Y;
                return new Vector3(x, y, 0);
            }
            private Vector3 GetMinimiseSize()
            {
                return new Vector3(100, Window.TitleHeight + Window.BorderWidth, 0);
            }
            private Vector3 GetMaximiseSize()
            {
                if (Window == null) return new Vector3(100, 100, 0);
                var p = Window.Parent;
                if (p == null) return Window.Size;
                return p.Size;
            }

            private void AdjustAllMinimisedWindows()
            {
                var controls = Window?.Parent?.Children;
                if (controls == null) return;
                if (MinimisedList == null) MinimisedList = new List<UIWindow>();
                foreach (var c in controls)
                {
                    if (c is not UIWindow w) continue;
                    if (w.Minimised == false) continue;
                    MinimisedList.Add(w);
                }
                MinimisedList.Sort((a, b) => (a.Position.Y == b.Position.Y) ? a.Position.X.CompareTo(b.Position.X) : a.Position.Y.CompareTo(b.Position.Y));
                var ps = Window.Parent.Size;
                var s = GetMinimiseSize() + new Vector3(1, 1, 0);
                var mx = Math.Max(1, (int)((ps.X - s.X) / s.X));
                for (var i = 0; i < MinimisedList.Count; i++)
                {
                    var x = (i % mx) * s.X;
                    var y = (i / mx) * s.Y;
                    var v = new Vector3(x, y, 0);
                    var wa = MinimisedList[i].WindowAnim;
                    wa.BarShiftPos = v;
                    wa.BarShift = true;
                }
                MinimisedList.Clear();

            }

        }

    }
}
