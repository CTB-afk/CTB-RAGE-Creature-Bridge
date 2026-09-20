using CodeX.Core.Numerics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.UI
{
    public class UIScrollbox : UIControl
    {
        public bool ScrollVertical = true;
        public bool ScrollHorizontal;
        public UIControl ContentArea;
        public UISlider ScrollBarV;
        public UISlider ScrollBarH;
        public float ScrollBarSize = 5.0f;//thickness of scoll bars
        public Vector2 ContentPadding;//internal extra spacing around ContentArea for the scroll bar(s)
        public bool ContentUpdateFlag;//internal flag to signal render thread to update content position
        public bool ContentAutoResize = true;//auto-size ContentArea to fit its contents
        public bool ContentAutoCenter;//center content in the scrolling direction if the content is smaller than the box
        public Vector2 ContentTargetPos;//internal target position to interpolate towards in render thread
        public float ScrollSmoothSpeed = 20.0f;//scrolling interpolation speed
        public float MinSliderSizeFraction = 0.2f;//minimum fraction of box size for the scroll bar slider(s)

        public UIScrollbox(bool vertical = true, bool horizontal = false)
        {
            ScrollVertical = vertical;
            ScrollHorizontal = horizontal;
            CanFocus = true;
            CanScroll = true;
            ClipChildren = true;
            NeedsRenderSync = true;

            ContentArea = new UIControl();
            ContentArea.SetDesignPosition(0, 0);
            Add(ContentArea);

            if (ScrollVertical)
            {
                ScrollBarV = new UISlider(true, false, false);
                ScrollBarV.ReverseScroll = true;
                ScrollBarV.Value = 0;
                ScrollBarV.SmallIncrement = 1;
                ScrollBarV.LargeIncrement = 20;
                ScrollBarV.ScrollIncrement = 20;
                ScrollBarV.OnValueChanged += ScrollBarV_OnValueChanged;
                Add(ScrollBarV);
                ContentPadding.X = ScrollBarSize;
            }
            if (ScrollHorizontal)
            {
                ScrollBarH = new UISlider(false, false, false);
                ScrollBarH.ReverseScroll = true;
                ScrollBarH.Value = 0;
                ScrollBarH.SmallIncrement = 1;
                ScrollBarH.LargeIncrement = 20;
                ScrollBarH.ScrollIncrement = 20;
                ScrollBarH.OnValueChanged += ScrollBarH_OnValueChanged;
                Add(ScrollBarH);
                ContentPadding.Y = ScrollBarSize;
            }

        }

        public override void RenderThreadSync()
        {
            base.RenderThreadSync();
            if (ContentUpdateFlag)
            {
                var tp = ContentTargetPos;
                var cp = ContentArea.DesignPosition.XY();
                var bf = ScrollSmoothSpeed * Canvas.ElapsedTime;
                var p = Vector2.Lerp(cp, tp, bf);
                if ((p - tp).LengthSquared() < 1.0f) p = tp;
                ContentArea.SetDesignPosition(p.X, p.Y);
                ContentUpdateFlag = (p != tp);
            }
        }

        public void UpdateScrollBars()
        {
            var bs = Size.XY();
            var cs = ContentArea.Size.XY() + ContentPadding;
            var scrolldist = Vector2.Max(Vector2.Zero, cs - bs);
            var scrollsize = bs - Vector2.Min(scrolldist, bs * (1.0f - MinSliderSizeFraction));
            if (ScrollVertical)
            {
                ScrollBarV.Minimum = 0;
                ScrollBarV.Maximum = scrolldist.Y;
                ScrollBarV.SetSliderSize(ScrollBarSize, Size.Y, MathF.Round(scrollsize.Y));
                ScrollBarV.SetDesignPosition(bs.X - ScrollBarSize, 0);
                ScrollBarV.Visible = scrolldist.Y > 0;
                if (ScrollBarV.Value < ScrollBarV.Minimum) ScrollBarV.SetValue(0);
                if (ScrollBarV.Value > ScrollBarV.Maximum) ScrollBarV.SetValue(ScrollBarV.Maximum);
            }
            if (ScrollHorizontal)
            {
                var sv = ScrollVertical && (scrolldist.Y > 0);
                var sx = Size.X - (sv ? ScrollBarSize : 0);
                ScrollBarH.Minimum = 0;
                ScrollBarH.Maximum = scrolldist.X;
                ScrollBarH.SetSliderSize(ScrollBarSize, sx, MathF.Round(scrollsize.X));
                ScrollBarH.SetDesignPosition(0, bs.Y - ScrollBarSize);
                ScrollBarH.Visible = scrolldist.X > 0;
                if (ScrollBarH.Value < ScrollBarH.Minimum) ScrollBarH.SetValue(0);
                if (ScrollBarH.Value > ScrollBarH.Maximum) ScrollBarH.SetValue(ScrollBarH.Maximum);
            }
        }

        public void ResizeForChildren()
        {
            if (ContentAutoResize)
            {
                ContentArea.ResizeToFitChildren();
            }
            UpdateScrollBars();
            UpdateContentPosition(true);
        }

        protected override void AnchorChildren()
        {
            base.AnchorChildren();
            ResizeForChildren();
        }

        public virtual void UpdateContentPosition(bool dontAnimate = false)
        {
            var p = Vector2.Zero;
            if (ScrollVertical)
            {
                if (ScrollBarV.Visible)
                {
                    p.Y = -ScrollBarV.Value;
                }
                else if (ContentAutoCenter)
                {
                    p.Y = (Size.Y * 0.5f) - (ContentArea.Size.Y * 0.5f);
                }
            }
            if (ScrollHorizontal)
            {
                if (ScrollBarH.Visible)
                {
                    p.X = -ScrollBarH.Value;
                }
                else if (ContentAutoCenter)
                {
                    p.X = (Size.X * 0.5f) - (ContentArea.Size.X * 0.5f);
                }
            }
            ContentTargetPos = UseRounding ? p.Round() : p;
            if (dontAnimate)
            {
                ContentArea.SetDesignPosition(ContentTargetPos.X, ContentTargetPos.Y);
            }
            else
            {
                ContentUpdateFlag = true;
            }
        }

        public void ScrollIntoView(UIControl c)
        {
            //this assumes the given control is a child of this scrollbox.
            if (c == null) return;
            ScrollIntoView(c.Position.XY(), c.Position.XY() + c.Size.XY());
        }
        public void ScrollIntoView(in Vector2 min, in Vector2 max)
        {
            var bs = Size.XY();
            var dmin = min + ContentTargetPos;
            var dmax = max + ContentTargetPos;
            var target = ContentTargetPos;
            if (ScrollVertical)
            {
                if (dmin.Y < 0) target.Y = -min.Y;
                else if (dmax.Y > bs.Y) target.Y = bs.Y - max.Y;
                if (target.Y != ContentTargetPos.Y)
                {
                    ScrollBarV.SetValue(-target.Y);
                }
            }
            if (ScrollHorizontal)
            {
                if (dmin.X < 0) target.X = -min.X;
                else if (dmax.X > bs.X) target.X = bs.X - max.X;
                if (target.X != ContentTargetPos.X)
                {
                    ScrollBarH.SetValue(-target.X);
                }
            }
        }

        public override void Scroll(float value)
        {
            base.Scroll(value);
            var shift = (Canvas.KeyModifiers & Engine.InputKeys.Shift) != 0;
            if (ScrollVertical && (shift == false))
            {
                ScrollBarV.SliderTrack.Scroll(value);
            }
            else if (ScrollHorizontal)
            {
                ScrollBarH.SliderTrack.Scroll(value);
            }
        }
        private void ScrollBarV_OnValueChanged(float value)
        {
            UpdateContentPosition();
        }
        private void ScrollBarH_OnValueChanged(float value)
        {
            UpdateContentPosition();
        }

        public void SetScrollIncrements(float i)
        {
            if (ScrollVertical)
            {
                ScrollBarV.LargeIncrement = i;
                ScrollBarV.ScrollIncrement = i;
            }
            if (ScrollHorizontal)
            {
                ScrollBarH.LargeIncrement = i;
                ScrollBarH.ScrollIncrement = i;
            }
        }
    }
}
