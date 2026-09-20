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
    public class UICheckbox : UIButton
    {
        public bool Checked;
        public UIControl CheckBackground;
        public UIControl CheckMark;

        public UICheckbox(string text) : base(text)
        {
            TextOffset = new Vector2(20, 0);
            TextAlign = UITextAlign.Left;
            TextOverflow = true;
            TextWrap = false;
            TextAutoSize = true;
            TextAutoSizePadding = new Vector2(5, 0);
            AutoSizeForText();
            SetDesignSize(DesignSize.X, 20);

            CheckBackground = new UIControl();
            CheckBackground.DrawBacking = true;
            CheckBackground.SetDesignSize(14, 14);
            CheckBackground.SetDesignPosition(3, 3);
            CheckBackground.SetAnims(new CheckBackgroundAnim(this, CheckBackground));
            Add(CheckBackground);

            CheckMark = new UIControl();
            CheckMark.DrawBacking = true;
            CheckMark.Texture = UIIcons.CheckMark.Default;
            CheckMark.TextureMode = UITextureMode.DistanceField;
            CheckMark.BackColour = new ColourF(0, 0, 0, 1);
            CheckMark.SetDesignSize(14, 14);
            CheckMark.SetDesignPosition(3, 3);
            CheckMark.SetAnims(new CheckMarkAnim(this, CheckMark));
            Add(CheckMark);

            ClickAnimColour.OffColour = new ColourF(0.5f, 0.5f, 0.5f, 0.25f);
            ClickAnimColour.OnColour = new ColourF(0.5f, 0.5f, 0.5f, 0.5f);
        }

        public override void Click(int button)
        {
            Checked = !Checked;
            base.Click(button);
        }

        public class CheckBackgroundAnim : UIAnim
        {
            public UICheckbox Checkbox;
            public ColourF OffColour = new ColourF(1, 1, 1, 0.5f);
            public ColourF OnColour = new ColourF(1, 1, 1, 1);
            public CheckBackgroundAnim(UICheckbox cb, UIControl bg, float speed = 10) : base(bg, speed)
            {
                Checkbox = cb;
            }
            public override void Update()
            {
                UpdateValue(Checkbox.Checked);
                Control.BackColour = ColourF.Lerp(OffColour, OnColour, Value);
            }
        }
        public class CheckMarkAnim : UIAnim
        {
            public UICheckbox Checkbox;
            public CheckMarkAnim(UICheckbox cb, UIControl bg, float speed = 10) : base(bg, speed)
            {
                Checkbox = cb;
            }
            public override void Update()
            {
                UpdateValue(Checkbox.Checked);
                Control.Size.X = Value * Control.DesignSize.X;
                Control.TextureUVOffsetScale.Z = Value;
            }
        }

    }


}
