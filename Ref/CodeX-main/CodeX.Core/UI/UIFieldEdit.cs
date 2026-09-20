using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.UI
{
    public class UIFieldEdit : UIControl
    {
        //a control to help layout field editing controls
        public UIFieldEditType Type;
        public string Name;
        public UIText Text;
        public UITextEdit Textbox;
        public UICheckbox Checkbox;
        public UIDropdown Dropdown;
        public UIFont Font;
        public int TextHeight;
        public int TextAscent;
        public int TextDescent;
        public int TextBaseline;
        public int TargetHeight;
        public int NameWidth = 120;//how much space to leave for the name label
        public int SidePadding = 10;//how much space left of the label and right of the control

        public UIFieldEdit(UIFieldEditType type, string name, params string[] options)
        {
            Type = type;
            Name = name;
            Anchor = UIAnchor.Top | UIAnchor.Left | UIAnchor.Right;
            //DrawBacking = true;//###debug
            //BackColour = new Numerics.ColourF(0.1f, 0.5f, 0.0f, 0.5f);//###debug

            Font = UIFont.SmallFont;
            TextHeight = Font.TextMetrics.tmHeight;
            TextAscent = Font.TextMetrics.tmAscent;
            TextDescent = Font.TextMetrics.tmDescent;
            TextBaseline = TextAscent + 3;
            TargetHeight = TextBaseline + TextDescent + 3;
            SetDesignSize(300, TargetHeight);

            Text = new UIText(name);
            Add(Text);

            var hasopt = ((options != null) && (options.Length > 0));
            switch (Type)
            {
                case UIFieldEditType.Textbox:
                    Textbox = new UITextEdit();
                    Add(Textbox);
                    break;
                case UIFieldEditType.Checkbox:
                    Checkbox = new UICheckbox(hasopt ? options[0] : "Enabled");
                    Add(Checkbox);
                    break;
                case UIFieldEditType.Dropdown:
                    Dropdown = new UIDropdown();
                    if (hasopt) Dropdown.AddItems(options);
                    Add(Dropdown);
                    break;
            }

            LayoutControls();
        }

        public void LayoutControls()
        {
            var w = Size.X;
            var h = Size.Y;
            var cw = w - NameWidth - SidePadding;
            var tb = TextBaseline - TextAscent;
            if (Text != null)
            {
                Text.SetDesignSize(NameWidth, TextHeight);
                Text.SetDesignPosition(SidePadding, tb);
            }
            if (Textbox != null)
            {
                Textbox.SetDesignSize(cw, TextHeight + 3);
                Textbox.SetDesignPosition(NameWidth, tb - 1);
            }
            if (Checkbox != null)
            {
                Checkbox.SetDesignPosition(NameWidth, tb);
            }
            if (Dropdown != null)
            {
                Dropdown.SetDesignSize(cw, TextHeight + 3);
                Dropdown.SetDesignPosition(NameWidth, tb - 1);
            }
        }

        protected override void AnchorChildren()
        {
            LayoutControls();
            base.AnchorChildren();
        }

    }

    public enum UIFieldEditType : int
    {
        Textbox = 0,
        Checkbox = 1,
        Dropdown = 2,
    }

}
