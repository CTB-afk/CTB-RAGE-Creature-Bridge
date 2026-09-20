using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.UI
{
    public class UIDebug : UIControl
    {
        public static bool DebugEnabled => false;

        public UIDebug()
        {
            SetDesignSize(1920, 1080);
            Anchor = UIAnchor.All;
        }
        public override void Load()
        {
            base.Load();
            //UI testing stuff goes here. Created in UIScene constructor


            var win = new UIWindow("CodeX by dexyfex");
            var winc = win.ContentArea;
            win.SetDesignPosition(20, 20);
            //win.SetDesignPosition(1450, 20);
            //win.Anchor = UIAnchor.Top | UIAnchor.Right;
            Add(win);
            var txt1 = new UIText();
            txt1.SetDesignSize(390, 150);
            txt1.SetDesignPosition(3, 3);
            txt1.Anchor = UIAnchor.Top | UIAnchor.Left | UIAnchor.Right;
            txt1.Text = "Started in April 2022, CodeX is the spiritual successor to CodeWalker, map viewer and editor for Grand Theft Auto 5.\n\nCodeX is designed as a more general purpose game modding engine with support for multiple games, featuring PBR rendering and BepuPhysics2. Many improvements have been made over CodeWalker.";
            txt1.TextWrap = true;
            txt1.TextAlign = UITextAlign.Center;
            txt1.TextAutoEllipsis = true;
            winc.Add(txt1);
            var but1 = new UIButton("Test me");
            but1.SetDesignPosition(20, 150);
            winc.Add(but1);
            var but2 = new UIButton("Test me2");
            but2.SetDesignPosition(110, 150);
            but2.CanDrag = true;
            but2.BringToFrontOnFocus = true;
            winc.Add(but2);
            var but3 = new UIButton("This button's text is too long.");
            but3.Anchor = UIAnchor.Top | UIAnchor.Right;
            but3.SetDesignPosition(200, 150);
            winc.Add(but3);
            but3.Focus();
            var sl1 = new UISlider();
            sl1.Anchor = UIAnchor.Top | UIAnchor.Left | UIAnchor.Right;
            sl1.SetDesignPosition(20, 200);
            winc.Add(sl1);
            var sl2 = new UISlider();
            sl2.SetDesignPosition(20, 230);
            winc.Add(sl2);
            var cb1 = new UICheckbox("Checkbox me later");
            cb1.SetDesignPosition(20, 260);
            winc.Add(cb1);
            var te1 = new UITextEdit();
            te1.Anchor = UIAnchor.Top | UIAnchor.Left | UIAnchor.Right;
            te1.SetDesignSize(354, 20);
            te1.SetDesignPosition(20, 290);
            te1.SetText("Text editing test");
            winc.Add(te1);
            var te2 = new UITextEdit(true);
            te2.Anchor = UIAnchor.All;
            te2.SetDesignSize(354, 90);
            te2.SetDesignPosition(20, 320);
            te2.SetText("Text area test\nHello I can type here now! 1/10 The UI is maybe usable, can do something");
            winc.Add(te2);

            var win2 = new UIWindow("Test Window #2", 250, 200);
            win2.SetDesignPosition(440, 20);
            Add(win2);
            var win2sb = new UIScrollbox(true, true);
            win2.ContentArea.Add(win2sb);
            var txt2 = new UIText("This second window is just for another test, because one window isn't enough.\nNeed a lot more text here to test this properly, because a scrollbox is here!");
            txt2.SetDesignSize(200, 120);
            txt2.SetDesignPosition(3, 3);
            txt2.Anchor = UIAnchor.Top | UIAnchor.Left;
            txt2.TextWrap = true;
            txt2.TextAutoEllipsis = true;
            win2sb.ContentArea.Add(txt2);
            var sl3 = new UISlider(false, false, false);
            sl3.SetDesignPosition(10, 130);
            sl3.SetSliderSize(10, 200, 80);
            win2sb.ContentArea.Add(sl3);
            var but4 = new UIButton("Button4");
            but4.SetDesignPosition(20, 160);
            win2sb.ContentArea.Add(but4);
            var te3 = new UITextEdit();
            te3.SetDesignPosition(10, 200);
            te3.SetText("There's a textbox hiding here!");
            win2sb.ContentArea.Add(te3);
            win2sb.SetDesignPosition(0, 0);
            win2sb.SetDesignSize(win2.ContentArea.Size);
            win2sb.Anchor = UIAnchor.All;

            var win3 = new UIWindow("Test Window #3", 250, 230);
            win3.MaximumSize = new Vector3(500, 500, 0);
            win3.SetDesignPosition(440, 240);
            Add(win3);
            var txt3 = new UIText("This third window is just for yet another test, because two windows still isn't enough. Also it can't be maximised by double-clicking.");
            txt3.SetDesignSize(240, 55);
            txt3.SetDesignPosition(3, 3);
            txt3.Anchor = UIAnchor.Top | UIAnchor.Left | UIAnchor.Right;
            txt3.TextWrap = true;
            txt3.TextAutoEllipsis = true;
            win3.ContentArea.Add(txt3);
            var lb1 = new UIListbox();
            lb1.Anchor = UIAnchor.All;
            lb1.SetDesignSize(240, 140);
            lb1.SetDesignPosition(2, 60);
            lb1.AddItem("This is a list box item.");
            lb1.AddItem("Another item is here! But it's longer.");
            lb1.AddItem("Items can be too big, like this one. Will it be clipped or will there be a scroll bar?");
            lb1.AddItem("Test");
            lb1.AddItem("Test 2");
            lb1.AddItem("Test 3");
            lb1.AddItem("More Test");
            lb1.AddItem("Keep testing forever");
            lb1.AddItem("How many more items?");
            lb1.AddItem("Keep going");
            win3.ContentArea.Add(lb1);

            var win4 = new UIWindow("Test Window #4", 350, 450, true, false);
            win4.SetDesignPosition(710, 20);
            Add(win4);
            var dl1 = new UIText("Choose something:", true);
            dl1.SetDesignPosition(10, 11);
            win4.ContentArea.Add(dl1);
            var dd1 = new UIDropdown();
            dd1.SetDesignSize(200, 20);
            dd1.SetDesignPosition(135, 10);
            dd1.Anchor = UIAnchor.Top | UIAnchor.Left | UIAnchor.Right;
            dd1.AddItems("Test", "Test2", "Test too", "More testing", "Another test here, but better", "Test 4 life", "Debugger that", "Also this", "Scroll", "Scroll1", "Scroll2", "Scroll3", "Scroll4", "Scroll more", "Scroll6", "Scroll7", "End");
            win4.ContentArea.Add(dd1);
            var dl2 = new UIText("Type something:", true);
            dl2.SetDesignPosition(10, 41);
            win4.ContentArea.Add(dl2);
            var dd2 = new UIDropdown(true);
            dd2.SetDesignSize(200, 20);
            dd2.SetDesignPosition(135, 40);
            dd2.Anchor = UIAnchor.Top | UIAnchor.Left | UIAnchor.Right;
            dd2.AddItems("Test", "Test2", "Test too", "More testing", "Another test here, but better", "Test 4 life", "Debugger that", "Also this", "Scroll", "Scroll1", "Scroll2", "Scroll3", "Scroll4", "Scroll more", "Scroll6", "Scroll7", "End");
            win4.ContentArea.Add(dd2);
            var fe1 = new UIFieldEdit(UIFieldEditType.Textbox, "Test field");
            fe1.SetDesignSize(344, fe1.DesignSize.Y);
            fe1.SetDesignPosition(0, 80);
            win4.ContentArea.Add(fe1);
            var fe2 = new UIFieldEdit(UIFieldEditType.Checkbox, "Test field 2", "Is this good?");
            fe2.SetDesignSize(344, fe2.DesignSize.Y);
            fe2.SetDesignPosition(0, 110);
            win4.ContentArea.Add(fe2);
            var fe3 = new UIFieldEdit(UIFieldEditType.Dropdown, "Test field 3", "Option 1", "Option 2", "More options are good", "Another thing to choose", "And another");
            fe3.SetDesignSize(344, fe3.DesignSize.Y);
            fe3.SetDesignPosition(0, 140);
            win4.ContentArea.Add(fe3);
            var tt1l = new UIText("Test auto-ellipsis left");
            var tt1c = new UIText("Test auto-ellipsis center");
            var tt1r = new UIText("Test auto-ellipsis right");
            var tt2l = new UIText("Another test for the auto-ellipsis left");
            var tt2c = new UIText("Another test for the auto-ellipsis center");
            var tt2r = new UIText("Another test for the auto-ellipsis right");
            tt1l.Anchor = UIAnchor.Top | UIAnchor.Left | UIAnchor.Right;
            tt1c.Anchor = UIAnchor.Top | UIAnchor.Left | UIAnchor.Right;
            tt1r.Anchor = UIAnchor.Top | UIAnchor.Left | UIAnchor.Right;
            tt2l.Anchor = UIAnchor.Top | UIAnchor.Left | UIAnchor.Right;
            tt2c.Anchor = UIAnchor.Top | UIAnchor.Left | UIAnchor.Right;
            tt2r.Anchor = UIAnchor.Top | UIAnchor.Left | UIAnchor.Right;
            tt1l.TextAlign = UITextAlign.Left;
            tt1c.TextAlign = UITextAlign.Center;
            tt1r.TextAlign = UITextAlign.Right;
            tt2l.TextAlign = UITextAlign.Left;
            tt2c.TextAlign = UITextAlign.Center;
            tt2r.TextAlign = UITextAlign.Right;
            tt1l.TextAutoEllipsis = true;
            tt1c.TextAutoEllipsis = true;
            tt1r.TextAutoEllipsis = true;
            tt2l.TextAutoEllipsis = true;
            tt2c.TextAutoEllipsis = true;
            tt2r.TextAutoEllipsis = true;
            tt1l.SetDesignSize(300, 20);
            tt1c.SetDesignSize(300, 20);
            tt1r.SetDesignSize(300, 20);
            tt2l.SetDesignSize(300, 20);
            tt2c.SetDesignSize(300, 20);
            tt2r.SetDesignSize(300, 20);
            tt1l.SetDesignPosition(10, 180);
            tt1c.SetDesignPosition(10, 200);
            tt1r.SetDesignPosition(10, 220);
            tt2l.SetDesignPosition(10, 240);
            tt2c.SetDesignPosition(10, 260);
            tt2r.SetDesignPosition(10, 280);
            win4.ContentArea.Add(tt1l);
            win4.ContentArea.Add(tt1c);
            win4.ContentArea.Add(tt1r);
            win4.ContentArea.Add(tt2l);
            win4.ContentArea.Add(tt2c);
            win4.ContentArea.Add(tt2r);
            var cl2 = new UIText("Choose something:", true);
            cl2.SetDesignPosition(10, 311);
            win4.ContentArea.Add(cl2);
            var cb2 = new UIChoicebox();
            cb2.SetDesignSize(200, 20);
            cb2.SetDesignPosition(135, 310);
            cb2.Anchor = UIAnchor.Top | UIAnchor.Left | UIAnchor.Right;
            cb2.AddItems("Test", "Test2", "Test too", "More testing", "Another test here, but better", "Test 4 life", "Debugger that", "Also this", "Scroll", "Scroll1", "Scroll2", "Scroll3", "Scroll4", "Scroll more", "Scroll6", "Scroll7", "End");
            win4.ContentArea.Add(cb2);


            //var test2 = new UIControl();
            ////test2.SetDesignSize(4096, 4096);
            ////test2.SetDesignSize(2048, 2048);
            ////test2.SetDesignSize(1500, 1500);
            ////test2.SetDesignSize(1024, 1024);
            //test2.SetDesignSize(512, 512);
            ////test2.SetDesignSize(256, 256);
            //test2.SetDesignPosition(0, 0);
            //test2.DrawBacking = true;
            //test2.BackColour = new ColourF(1.0f, 1.0f, 1.0f, 1.0f);
            //test2.Texture = UIFont.SmallFont.Texture;
            //test2.TextureMode = UITextureMode.DistanceField;
            //Add(test2);
        }

    }
}
