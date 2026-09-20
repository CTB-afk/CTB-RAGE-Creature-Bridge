using CodeX.Core.Numerics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.UI
{
    public class UIButton : UIText
    {
        public UIClickAnimColour ClickAnimColour;
        public UIClickAnimOffset ClickAnimOffset;
        public UIHoverAnimColour HoverAnimColour;
        public UIFocusAnimColour FocusAnimColour;

        public UIButton(string text, bool animate = true)
        {
            SetDesignSize(80, 25);
            DrawBacking = true;
            BackColour = new ColourF(0.5f, 0.5f, 0.5f, 0.75f);
            ForeColour = ColourF.White;
            TextAlign = UITextAlign.Center;
            TextAutoEllipsis = true;
            TextOffset = new Vector2(0, 3);
            Text = text;
            Font = UIFont.SmallFont;
            CanFocus = true;

            if (animate)
            {
                ClickAnimColour = new UIClickAnimColour(this);
                ClickAnimColour.OffColour = new ColourF(0.5f, 0.5f, 0.5f, 0.75f);
                ClickAnimColour.OnColour = new ColourF(0.5f, 0.5f, 0.5f, 1.0f);
                ClickAnimOffset = new UIClickAnimOffset(this);
                HoverAnimColour = new UIHoverAnimColour(this);
                HoverAnimColour.Additive = true;
                FocusAnimColour = new UIFocusAnimColour(this);
                FocusAnimColour.Additive = true;
                SetAnims(ClickAnimColour, ClickAnimOffset, HoverAnimColour, FocusAnimColour);//order is important
            }
        }


        public void SetButtonColour(in ColourF colour)
        {
            BackColour = colour;
            if (ClickAnimColour != null)
            {
                ClickAnimColour.OffColour = colour;
                ClickAnimColour.OnColour = new ColourF(colour.ToVector3(), 1.0f);
            }
        }

    }
}
