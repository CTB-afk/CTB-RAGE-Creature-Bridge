using CodeX.Core.Numerics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.UI
{
    public class UISlider : UIControl
    {
        public UIButton UpButton;
        public UIButton DownButton;
        public UIButton SliderButton;
        public UIButton SliderTrack;
        public UIText ValueLabel;
        public float Value = 50;
        public float Minimum = 0;
        public float Maximum = 100;
        public float SmallIncrement = 1;
        public float LargeIncrement = 10;
        public float ScrollIncrement = 3;
        public float SliderSize = 60;
        public float MaxSliderOffset;
        public bool SnapToIncrement;
        public bool SnapToPowerTwo;
        public bool IsVertical;
        public bool ReverseScroll;
        public bool ShowButtons;
        public bool ShowValue;
        public string NumberFormat = "F0"; //see https://learn.microsoft.com/en-us/dotnet/standard/base-types/standard-numeric-format-strings
        private bool LabelUpdate = true;

        public delegate void UISliderValueChangeHandler(float value);
        public event UISliderValueChangeHandler OnValueChanged;



        public UISlider(bool vertical = false, bool buttons = true, bool showvalue = true)
        {
            IsVertical = vertical;
            ShowButtons = buttons;
            ShowValue = showvalue;
            SliderButton = new UIButton("");
            SliderButton.CanDrag = true;
            SliderButton.CanScroll = true;
            SliderButton.FocusAnimColour.OffColour = new ColourF(0.05f);
            SliderButton.OnScroll += SliderTrack_OnScroll;
            SliderTrack = new UIButton("", false);
            SliderTrack.Anchor = UIAnchor.All;
            SliderTrack.CanScroll = true;
            SliderTrack.SetAnims(new UIHoverAnimColour(SliderTrack) { OnColour = new ColourF(1, 1, 1, 0.03f) });
            SliderTrack.OnClick += SliderTrack_OnClick;
            SliderTrack.OnScroll += SliderTrack_OnScroll;
            if (ShowButtons)
            {
                UpButton = new UIButton("+");
                UpButton.Anchor = UIAnchor.Bottom | UIAnchor.Right;
                UpButton.TextOffset = Vector2.Zero;
                UpButton.OnClick += UpButton_OnClick;
                DownButton = new UIButton("-");
                DownButton.TextOffset = Vector2.Zero;
                DownButton.OnClick += DownButton_OnClick;
            }
            if (ShowValue)
            {
                ValueLabel = new UIText();
                ValueLabel.Anchor = UIAnchor.Bottom | UIAnchor.Right;
                ValueLabel.ForeColour = ColourF.White;
                ValueLabel.TextOffset = new Vector2(5, 0);
                ValueLabel.TextOverflow = true;
            }

            BackColour = new ColourF(0.1f, 0.1f, 0.1f, 0.5f);
            DrawBacking = true;

            SetSliderSize(20, 300, SliderSize);//default design size


            Add(SliderTrack);
            SliderTrack.Add(SliderButton);
            if (ShowButtons)
            {
                Add(UpButton);
                Add(DownButton);
            }
            if (ShowValue)
            {
                Add(ValueLabel);
            }

        }

        public void SetSliderSize(float width, float length, float slidersize)
        {
            SliderSize = slidersize;
            var vertical = IsVertical;
            var tracklen = ShowButtons ? (length - width * 2) : length;
            var trackoff = ShowButtons ? width : 0;
            var dsx = vertical ? width : length;
            var dsy = vertical ? length : width;
            SetDesignSize(dsx, dsy);

            SliderButton.SetDesignSize(vertical ? width : SliderSize, vertical ? SliderSize : width);
            SliderButton.SetDesignPosition(0, 0);
            SliderTrack.SetDesignSize(vertical ? width : tracklen, vertical ? tracklen : width);
            SliderTrack.SetDesignPosition(vertical ? 0 : trackoff, vertical ? trackoff : 0);
            if (ShowButtons)
            {
                UpButton.SetDesignSize(width, width);
                UpButton.SetDesignPosition(vertical ? 0 : length - width, 0);
                DownButton.SetDesignSize(width, width);
                DownButton.SetDesignPosition(0, vertical ? length - width : 0);
            }
            if (ShowValue)
            {
                ValueLabel.SetDesignSize(vertical ? width : width * 2, width * 2);
                ValueLabel.SetDesignPosition(vertical ? 0 : length, vertical ? length : 0);
            }

            UpdateSliderPosition();

        }

        public void UpdateValueLabel()
        {
            if (ValueLabel == null) return;
            var text = Value.ToString(NumberFormat, System.Globalization.CultureInfo.InvariantCulture);
            ValueLabel.SetText(text);
        }
        public void UpdateSliderPosition()
        {
            if (SliderTrack == null) return;
            if (SliderButton == null) return;
            var tracklen = GetTrackLength();
            var svalpos = tracklen * FloatUtil.Saturate((Value - Minimum) / (Maximum - Minimum));
            var sposx = IsVertical ? 0 : svalpos;
            var sposy = IsVertical ? svalpos : 0;
            SliderButton.SetDesignPosition(sposx, sposy);
        }
        public void SetValue(float v)
        {
            if (Value == v) return;
            Value = v;
            LabelUpdate = true;
            UpdateSliderPosition();
            RaiseValueChanged();
        }
        private void RaiseValueChanged()
        {
            if (OnValueChanged != null)
            {
                OnValueChanged(Value);
            }
        }

        private float GetTrackLength()
        {
            var tracksize = SliderTrack.Size;
            var tracklen = IsVertical ? tracksize.Y - SliderSize : tracksize.X - SliderSize;
            return Math.Max(1, tracklen);
        }
        private float EnsureValueMultiple(float v)
        {
            //make sure the value is a multiple of the small increment.
            if (v <= Minimum) return Minimum;
            if (v >= Maximum) return Maximum;
            var vrel = v - Minimum;
            var vrem = vrel % SmallIncrement;
            return v - vrem;
        }

        public override void RenderThreadSync()
        {
            if (SliderButton.Dragging && SliderButton.Position != SliderButton.DragPosition)
            {
                var spos = SliderButton.DragPosition;
                var svalpos = IsVertical ? spos.Y : spos.X;
                var tracklen = GetTrackLength();
                var valnor = FloatUtil.Saturate(svalpos / tracklen);
                var val = EnsureValueMultiple(Minimum + valnor * (Maximum - Minimum));
                if (val != Value)
                {
                    Value = val;
                    LabelUpdate = true;
                    RaiseValueChanged();
                }
            }
            if (LabelUpdate)
            {
                UpdateValueLabel();
                LabelUpdate = false;
            }
            base.RenderThreadSync();
        }

        protected override void AnchorChildren()
        {
            base.AnchorChildren();
            UpdateSliderPosition();
        }

        private void DownButton_OnClick(UIControl control, int button)
        {
            SetValue(Math.Max(Minimum, Value - SmallIncrement));
        }
        private void UpButton_OnClick(UIControl control, int button)
        {
            SetValue(Math.Min(Maximum, Value + SmallIncrement));
        }
        private void SliderTrack_OnClick(UIControl control, int button)
        {
            var mp = SliderTrack.CanvasToClient(new Vector3(Canvas.MousePosition, 0));
            var tracklen = GetTrackLength();
            var svalpos = tracklen * FloatUtil.Saturate((Value - Minimum) / (Maximum - Minimum));
            var scenpos = svalpos + SliderSize * 0.5f;
            var mpos = IsVertical ? mp.Y : mp.X;
            if (mpos > scenpos)
            {
                SetValue(Math.Min(Maximum, Value + LargeIncrement));
            }
            else
            {
                SetValue(Math.Max(Minimum, Value - LargeIncrement));
            }
        }
        private void SliderTrack_OnScroll(UIControl control, float value)
        {
            var incr = value * ScrollIncrement * (ReverseScroll ? -1 : 1);
            var newval = EnsureValueMultiple(Value + incr);
            SetValue(newval);
        }


    }
}
