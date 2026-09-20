using CodeX.Core.Numerics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.UI
{
    public abstract class UIAnim
    {
        public UIControl Control;
        public float Speed;//inverse time (seconds) needed to completely change state
        public float Value;//current animation value
        public bool Additive = false;//only use this if another anim is already controlling the same control property
        public abstract void Update();

        public UIAnim(UIControl control, float speed = 20)
        {
            Control = control;
            Speed = speed;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void UpdateValue(bool input)
        {
            Value = CalcNewValue(input, Value, Speed, Control.Canvas.ElapsedTime);
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float CalcNewValue(bool input, float val, float speed)
        {
            return CalcNewValue(input, val, speed, Control.Canvas.ElapsedTime);
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float CalcNewValue(bool input, float val, float speed, float elapsed)
        {
            if (input)
            {
                val += speed * elapsed;
                if (val > 1) val = 1;
            }
            else
            {
                val -= speed * elapsed;
                if (val < 0) val = 0;
            }
            return val;
        }
    }

    public abstract class UIClickAnim : UIAnim
    {
        public UIClickAnim(UIControl control, float speed = 20) : base(control, speed)
        { }
        public override void Update()
        {
            UpdateValue(Control.Pressed);//TODO: handle no-mouse situation
        }
    }
    public class UIClickAnimColour : UIClickAnim
    {
        public ColourF OffColour = new ColourF(0.0f);
        public ColourF OnColour = new ColourF(0.1f);
        public UIClickAnimColour(UIControl control) : base(control, 3)
        { }
        public override void Update()
        {
            base.Update();
            Control.BackColour = (Additive ? Control.BackColour : new ColourF(0)) + ColourF.Lerp(OffColour, OnColour, Value);
        }
    }
    public class UIClickAnimOffset : UIClickAnim
    {
        public UIControl OffsetControl;
        public Vector3 OffOffset = Vector3.Zero;
        public Vector3 OnOffset = new Vector3(1, 1, 0);
        public UIClickAnimOffset(UIControl control) : base(control, 20)
        { OffsetControl = control; }
        public override void Update()
        {
            base.Update();
            OffsetControl.Offset = (Additive ? OffsetControl.Offset : Vector3.Zero) + Vector3.Lerp(OffOffset, OnOffset, Value);
        }
    }

    public abstract class UIHoverAnim : UIAnim
    {
        public UIHoverAnim(UIControl control, float speed = 5) : base(control, speed)
        { }
        public override void Update()
        {
            UpdateValue(Control.Hovered);
        }
    }
    public class UIHoverAnimColour : UIHoverAnim
    {
        public ColourF OffColour = new ColourF(0.0f);
        public ColourF OnColour = new ColourF(0.1f);
        public UIHoverAnimColour(UIControl control) : base(control)
        { }
        public override void Update()
        {
            base.Update();
            Control.BackColour = (Additive ? Control.BackColour : new ColourF(0)) + ColourF.Lerp(OffColour, OnColour, Value);
        }
    }

    public abstract class UIFocusAnim : UIAnim
    {
        public UIFocusAnim(UIControl control, float speed = 10) : base(control, speed)
        { }
        public override void Update()
        {
            UpdateValue(Control.Focused);
        }
    }
    public class UIFocusAnimColour : UIFocusAnim
    {
        public ColourF OffColour = new ColourF(0.0f);
        public ColourF OnColour = new ColourF(0.1f);
        public UIFocusAnimColour(UIControl control) : base(control)
        { }
        public override void Update()
        {
            base.Update();
            Control.BackColour = (Additive ? Control.BackColour : new ColourF(0)) + ColourF.Lerp(OffColour, OnColour, Value);
        }
    }
    public class UIFocusAnimAlpha : UIFocusAnim
    {
        public float OffAlpha = 0.0f;
        public float OnAlpha = 1.0f;
        public UIFocusAnimAlpha(UIControl control) : base(control)
        { }
        public override void Update()
        {
            base.Update();
            Control.Alpha = FloatUtil.Lerp(OffAlpha, OnAlpha, Value);
        }
    }

    public class UIShowHideAnim : UIAnim
    {
        public float OffAlpha = 0.0f;
        public float OnAlpha = 1.0f;
        public UIShowHideAnim(UIControl control) : base(control)
        { }
        public override void Update()
        {
            UpdateValue(Control.Visible);
            Control.Alpha = FloatUtil.Lerp(OffAlpha, OnAlpha, Value);
        }
    }

    public class UIPopupShowHideAnim : UIAnim
    {
        //show: vertically expand popup from the control's position/width to the popup's design position/size
        //hide: alpha fade out
        public UIControl Popup;
        public bool PopupVisible;//main trigger for the anim
        public bool WasVisible;
        public bool Showing;
        public bool Hiding;
        public float ShowSpeed = 8;
        public float HideSpeed = 4;
        public float ShowValue;//value to control the popping out behaviour
        public float HideValue;//value to control the hiding behaviour
        public float StartFraction = 0.5f;//position fraction in the control to start the animation from (0.5=center)

        public UIPopupShowHideAnim(UIControl control, UIControl popup) : base(control, 0)
        {
            Popup = popup;
        }

        public override void Update()
        {
            var elapsed = Control.Canvas.ElapsedTime;
            var popup = Popup;
            var visible = PopupVisible;
            if (visible && (WasVisible == false))
            {
                Showing = true;
            }
            if ((visible == false) && WasVisible)
            {
                Hiding = true;
            }
            if (Showing)
            {
                ShowValue += ShowSpeed * elapsed;
                if (ShowValue > 1) ShowValue = 1;
                var ls = popup.DesignSize;
                ls.Y = ls.Y * ShowValue;
                popup.Size = ls;
                var lp = popup.DesignPosition;
                var dp = Control.ClientToCanvas(Control.Size * StartFraction);
                lp.Y = lp.Y * ShowValue + dp.Y * (1.0f - ShowValue);
                popup.Position = lp;
                if (popup.Children != null)
                {
                    for (int i = 0; i < popup.Children.Count; i++)
                    {
                        var child = popup.Children[i];
                        child.Position = child.DesignPosition - new Vector3(0, lp.Y, 0);
                    }
                }
            }
            if (Hiding)
            {
                HideValue += HideSpeed * elapsed;
                popup.Alpha = FloatUtil.Saturate(1.0f - HideValue);
                if (HideValue >= 1)
                {
                    Hiding = false;
                    HideValue = 1;
                    ShowValue = 0;
                    Control.Canvas?.RemoveLater(popup);
                }
            }
            else
            {
                popup.Alpha = 1;
            }
            if (popup.Parent == null)
            {
                Showing = false;
                Hiding = false;
                ShowValue = 0;
                HideValue = 0;
            }
            WasVisible = visible;
        }
    }

}
