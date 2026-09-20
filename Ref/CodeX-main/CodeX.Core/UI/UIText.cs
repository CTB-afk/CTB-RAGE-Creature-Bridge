using CodeX.Core.Numerics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.UI
{
    public class UIText : UIControl
    {
        public string Text;
        public bool TextAutoEllipsis;//automatically truncate text with an ellipsis (...)
        public bool TextAutoSize;//automatically resize the control to fit text
        public bool TextUpdate;//signal to the shader to update text chars
        public bool TextWrap;//add new lines as necessary when rendering text
        public bool TextOverflow;//whether to allow text to continue beyond the bottom of the control
        public bool TextShadow;//whether to draw a drop shadow/outline pre-pass
        public float TextShadowBlur = 0.4f;
        public float TextShadowWidth = 0.1f;//make sure blur+width<=0.5
        public UITextAlign TextAlign = UITextAlign.Left;//aka justification
        public Vector2 TextOffset = Vector2.Zero;
        public Vector2 TextShadowOffset = Vector2.One;
        public Vector2 TextThresholds = new Vector2(0.4f, 0.6f);
        public Vector2 TextAutoSizePadding = Vector2.Zero;//added to the size when auto sizing
        public Vector2 TextRightPadding = Vector2.Zero;//subtracted from available area when doing auto-ellipsis
        public ColourF TextShadowColour = new ColourF(0, 0, 0, 1.0f);
        public UIFont Font = UIFont.SmallFont;


        public UIText()
        {
            ForeColour = ColourF.White;
        }
        public UIText(string text, bool autosize = false)
        {
            ForeColour = ColourF.White;
            Text = text;
            TextAutoSize = autosize;
            AutoSizeForText();
        }

        public virtual void SetText(string text)
        {
            if (Text == text) return;
            Text = text;
            TextUpdate = true;
            AutoSizeForText();
        }
        public virtual void SetFont(UIFont font)
        {
            if (Font == font) return;
            Font = font;
            TextUpdate = true;
            AutoSizeForText();
        }

        public void AutoSizeForText()
        {
            if (TextAutoSize == false) return;
            if (Font == null) return;
            var r = Font.MeasureText(Text, TextAlign, DesignSize.XY() - TextOffset, TextWrap, TextOverflow, TextAutoEllipsis);
            var s = r + TextOffset + TextAutoSizePadding;
            SetDesignSize(new Vector3(s, 0));
        }

        protected override void AnchorChildren()
        {
            TextUpdate = true;
            base.AnchorChildren();
        }

    }

    public enum UITextAlign
    {
        Left = 0,
        Right = 1,
        Center = 2,
    }

}
