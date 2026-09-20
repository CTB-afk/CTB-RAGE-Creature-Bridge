using CodeX.Core.Numerics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.UI
{
    public class UINumEdit : UIControl
    {
        public UINumEditStyle Style = UINumEditStyle.Slider;
        public int DecimalPlaces = 2;
        public decimal Increment = 0.01m;
        public decimal SliderMin = 0;
        public decimal SliderMax = 1;
        public decimal Value = 0;
        public UIControl Slider;
        public UIText Text;
        public UITextEdit TextEdit;
        public event UIControlEventHandler OnValueChanged;

        public UINumEdit(UINumEditStyle style = UINumEditStyle.Slider, int decimalPlaces = 2)
        {
            Style = style;
            DecimalPlaces = decimalPlaces;

            if (Style == UINumEditStyle.Slider)
            {
                DrawBacking = true;
                BackColour = new ColourF(0, 0, 0, 0.5f);
                CanFocus = true;
                CanScroll = true;
                NeedsRenderSync = true;
                MouseCursor = Engine.InputMouseCursor.SizeWE;

                Slider = new UIControl();
                Slider.DrawBacking = true;
                Slider.BackColour = new ColourF(0.5f);
                Add(Slider);

                Text = new UIText();
                Text.TextOffset = new Vector2(3, 1);
                UpdateText();
                Add(Text);
            }
            else
            {
                TextEdit = new UITextEdit();
                TextEdit.NumbersOnly = true;
                TextEdit.NumberIntsOnly = (DecimalPlaces == 0);
                TextEdit.OnTextChanged += TextEdit_OnTextChanged;
                UpdateText();
                Add(TextEdit);
            }
        }

        protected override void AnchorChildren()
        {
            //base.AnchorChildren();
            ResizeSlider();
            ResizeText();
        }


        public void ResizeSlider()
        {
            if (Style != UINumEditStyle.Slider) return;
            var rng = SliderMax - SliderMin;
            var rel = Value - SliderMin;
            var per = rel / Math.Max(rng, 1e-15m);
            var sx = Size.X * (float)per;
            Slider.SetDesignSize(sx, Size.Y);
        }
        public void ResizeText()
        {
            Text?.SetDesignSize(Size);
            TextEdit?.SetDesignSize(Size);
        }
        public void UpdateText()
        {
            var fmt = $"G{DecimalPlaces}";
            var str = Value.ToString(fmt, System.Globalization.CultureInfo.InvariantCulture);
            Text?.SetText(str);
            TextEdit?.SetText(str, true, false, false);
        }

        public void SetValue(decimal v, bool updateText = true, bool raiseEvent = true)
        {
            if (Value == v) return;
            Value = v;
            ResizeSlider();
            if (updateText)
            {
                UpdateText();
            }
            if (raiseEvent && (OnValueChanged != null))
            {
                OnValueChanged(this);
            }
        }
        public void SetValue(float v, bool raiseEvent = true)
        {
            SetValue((decimal)v, true, raiseEvent);
        }
        public void SetValue(int v)
        {
            SetValue(v, true, true);
        }

        private void TextEdit_OnTextChanged(UIControl control)
        {
            decimal.TryParse(TextEdit.Text, System.Globalization.CultureInfo.InvariantCulture, out var d);
            SetValue(d, false);
        }

        private void UpdateDrag()
        {
            if (Style == UINumEditStyle.Slider)
            {
                var mp = new Vector3(Canvas.MousePosition, 0);
                var cp = CanvasToClient(mp).XY();
                var rel = FloatUtil.Saturate(cp.X / Math.Max(Size.X, 1));
                var val = SliderMin + ((SliderMax - SliderMin) * (decimal)rel);
                SetValue(val, true);
            }
        }
        public override void DragBegin()
        {
            UpdateDrag();
            base.DragBegin();
        }
        public override void DragEnd()
        {
            UpdateDrag();
            base.DragEnd();
        }
        public override void RenderThreadSync()
        {
            base.RenderThreadSync();
            if (Visible == false) return;
            if (Dragging) UpdateDrag();
        }

        public override void Scroll(float value)
        {
            base.Scroll(value);
            if (Focused == false) return;
            var v = Value;
            if (value > 0)
            {
                v += Increment;
            }
            if (value < 0)
            {
                v -= Increment;
            }
            if (Style == UINumEditStyle.Slider)
            {
                v = Math.Clamp(v, SliderMin, SliderMax);
                SetValue(v);
            }
            else
            {
                SetValue(v);
            }
        }
    }

    public enum UINumEditStyle
    {
        Slider,
        Buttons,
    }

}
