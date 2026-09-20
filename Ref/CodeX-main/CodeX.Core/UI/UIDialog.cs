using CodeX.Core.Numerics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.UI
{
    public class UIDialog : UIControl
    {
        public UIDialogResult Result = UIDialogResult.Cancel;
        protected UIControl MainBacking;
        protected UIControl ContentBacking;
        protected UIText TitleText;
        protected UIText MessageText;
        protected UIButton OkButton;
        protected UIButton CancelButton;
        protected UIButton YesButton;
        protected UIButton NoButton;
        protected Action<UIDialog> Callback;
        protected float BorderWidth = 3;//thickness of the outer border
        protected float TitleHeight = 20;//height of the title bar
        protected float ButtonWidth = 100;
        protected float ButtonHeight = 25;
        protected float ButtonSpace = 10;
        protected float MinWidth = 300;
        protected float MinHeight = 150;

        protected UIDialog(Action<UIDialog> callback)
        {
            Callback = callback;
            Anchor = UIAnchor.All;
            CanFocus = true;
            CanScroll = true;
            DrawBacking = true;
            BackColour = new ColourF(0, 0, 0, 0.8f);
            SortOrder = 100000000;
            SetDesignSize(1920, 1080);
            SetDesignPosition(0, 0);
        }
        protected UIDialog(UICanvas canvas, string title, string message, UIDialogButtons buttons, Action<UIDialog> callback) : this(callback)
        {
            if (buttons == UIDialogButtons.YesNoCancel)
            {
                MinWidth = 350;
            }

            var bw2 = BorderWidth * 2;
            var canvasSize = canvas.Control.Size;
            var maxTextSize = new Vector2(canvasSize.X * 0.5f, canvasSize.Y * 0.75f);
            var textSize = UIFont.SmallFont.MeasureText(message, UITextAlign.Left, maxTextSize, true, true, true);
            var targetSize = textSize + new Vector2(bw2 + ButtonSpace, bw2 + TitleHeight + ButtonHeight + 20);
            var width = Math.Max(MinWidth, targetSize.X);
            var height = Math.Max(MinHeight, targetSize.Y);
            var textx = 5 + Math.Max(0, (MinWidth - targetSize.X) * 0.5f);
            var texty = 5 + Math.Max(0, (MinHeight - targetSize.Y) * 0.5f);
            var textPos = new Vector2(textx, texty);
            
            InitTitleHeight(title);
            InitBacking(width, height);
            InitTitle(title);
            InitMessage(message, textPos, textSize);
            InitButtons(buttons);

        }
        protected UIDialog(string title, UIControl control, UIDialogButtons buttons, Action<UIDialog> callback) : this(callback)
        {
            InitTitleHeight(title);
            var csize = control.DesignSize.XY();
            var bw2 = BorderWidth * 2;
            var width = csize.X + bw2;
            var height = csize.Y + bw2 + TitleHeight;
            InitBacking(width, height);
            InitTitle(title);
            InitButtons(buttons);
            ContentBacking.Add(control);
        }

        protected override void AnchorChildren()
        {
            //keep the main backing window in the center of the screen
            if (MainBacking == null) return;
            var csize = Size.XY();
            var wsize = MainBacking.DesignSize.XY();
            var pos = new Vector3((csize * 0.5f) - (wsize * 0.5f), MainBacking.Position.Z);
            MainBacking.SetPosition(pos);
        }

        protected void InitBacking(float width, float height)
        {
            var bw2 = BorderWidth * 2;
            var posx = (1920 * 0.5f) - (width * 0.5f);
            var posy = (1080 * 0.5f) - (height * 0.5f);

            MainBacking = new UIControl();
            MainBacking.DrawBacking = true;
            MainBacking.BackColour = new ColourF(UIWindow.WindowColourSetting.GetVector4());
            MainBacking.SetDesignSize(width, height);
            MainBacking.SetDesignPosition(posx, posy);
            Add(MainBacking);

            ContentBacking = new UIControl();
            ContentBacking.DrawBacking = true;
            ContentBacking.BackColour = new ColourF(0.0f, 0.0f, 0.0f, 0.75f);
            ContentBacking.SetDesignSize(width - bw2, height - bw2 - TitleHeight);
            ContentBacking.SetDesignPosition(BorderWidth, BorderWidth + TitleHeight);
            MainBacking.Add(ContentBacking);

        }
        protected void InitTitleHeight(string title)
        {
            if (string.IsNullOrEmpty(title))
            {
                TitleHeight = 0;
            }
        }
        protected void InitTitle(string title)
        {
            if (string.IsNullOrEmpty(title)) return;

            var bw2 = BorderWidth * 2;
            var width = MainBacking.DesignSize.X;

            TitleText = new UIText(title);
            TitleText.SetDesignPosition(BorderWidth, 2);
            TitleText.SetDesignSize(width - bw2, TitleHeight);
            TitleText.ForeColour = ColourF.Black;
            TitleText.ClipChildren = true;
            TitleText.TextAlign = UITextAlign.Left;
            TitleText.TextThresholds = new Vector2(0.3f, 0.7f);
            TitleText.Text = title;
            TitleText.Font = UIFont.SmallFont;
            TitleText.Anchor = UIAnchor.Top | UIAnchor.Left | UIAnchor.Right;
            MainBacking.Add(TitleText);
        }
        protected void InitMessage(string message, in Vector2 textPos, in Vector2 textSize)
        {
            if (string.IsNullOrEmpty(message)) return;

            MessageText = new UIText(message);
            MessageText.TextWrap = true;
            MessageText.TextAutoEllipsis = true;
            MessageText.SetText(message);
            MessageText.SetDesignPosition(textPos.X, textPos.Y);
            MessageText.SetDesignSize(textSize.X, textSize.Y);
            ContentBacking.Add(MessageText);
        }
        protected void InitButtons(UIDialogButtons buttons)
        {
            var width = MainBacking.DesignSize.X;
            var height = MainBacking.DesignSize.Y;
            var buttonx = width - ButtonWidth - ButtonSpace - BorderWidth;
            var buttony = height - ButtonHeight - ButtonSpace - TitleHeight - BorderWidth;

            if ((buttons == UIDialogButtons.OkCancel) || (buttons == UIDialogButtons.YesNoCancel))
            {
                CancelButton = new UIButton("Cancel");
                CancelButton.SetDesignSize(ButtonWidth, ButtonHeight);
                CancelButton.SetDesignPosition(buttonx, buttony);
                CancelButton.OnClick += CancelButton_OnClick;
                ContentBacking.Add(CancelButton);
                buttonx -= (ButtonWidth + ButtonSpace);
            }
            if ((buttons == UIDialogButtons.Ok) || (buttons == UIDialogButtons.OkCancel))
            {
                OkButton = new UIButton("OK");
                OkButton.SetDesignSize(ButtonWidth, ButtonHeight);
                OkButton.SetDesignPosition(buttonx, buttony);
                OkButton.OnClick += OkButton_OnClick;
                ContentBacking.Add(OkButton);
                buttonx -= (ButtonWidth + ButtonSpace);
            }
            if ((buttons == UIDialogButtons.YesNo) || (buttons == UIDialogButtons.YesNoCancel))
            {
                NoButton = new UIButton("No");
                NoButton.SetDesignSize(ButtonWidth, ButtonHeight);
                NoButton.SetDesignPosition(buttonx, buttony);
                NoButton.OnClick += NoButton_OnClick;
                ContentBacking.Add(NoButton);
                buttonx -= (ButtonWidth + ButtonSpace);

                YesButton = new UIButton("Yes");
                YesButton.SetDesignSize(ButtonWidth, ButtonHeight);
                YesButton.SetDesignPosition(buttonx, buttony);
                YesButton.OnClick += YesButton_OnClick;
                ContentBacking.Add(YesButton);
                buttonx -= (ButtonWidth + ButtonSpace);
            }
        }

        protected void CloseDialog(UIDialogResult result)
        {
            Result = result;
            Canvas?.RemoveLater(this);
            if (Callback != null)
            {
                Callback(this);
            }
        }

        private void CancelButton_OnClick(UIControl control, int button)
        {
            CloseDialog(UIDialogResult.Cancel);
        }
        private void OkButton_OnClick(UIControl control, int button)
        {
            CloseDialog(UIDialogResult.Ok);
        }
        private void NoButton_OnClick(UIControl control, int button)
        {
            CloseDialog(UIDialogResult.No);
        }
        private void YesButton_OnClick(UIControl control, int button)
        {
            CloseDialog(UIDialogResult.Yes);
        }

        protected void FocusDefaultButton()
        {
            (CancelButton ?? NoButton ?? OkButton)?.Focus();
        }

        public static void Show(UICanvas canvas, string title, string message, UIDialogButtons buttons, Action<UIDialog> callback)
        {
            var d = new UIDialog(canvas, title, message, buttons, callback);
            canvas.Control.Add(d);
            d.FocusDefaultButton();
        }
        public static void Show(UICanvas canvas, string title, UIControl control, UIDialogButtons buttons, Action<UIDialog> callback)
        {
            var d = new UIDialog(title, control, buttons, callback);
            canvas.Control.Add(d);
            d.FocusDefaultButton();
        }


    }

    public enum UIDialogButtons
    {
        Ok = 0,
        OkCancel = 1,
        YesNo = 2,
        YesNoCancel = 3,
    }
    public enum UIDialogResult
    {
        Ok = 0,
        Cancel = 1,
        Yes = 2,
        No = 3,
    }

}
