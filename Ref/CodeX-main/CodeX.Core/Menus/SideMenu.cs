using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.Menus
{

    public class SideMenu : UIControl
    {
        public SideMenuButtons Buttons;

        public SideMenu()
        {
            SetDesignSize(250, 1080);
            SetDesignPosition(0, 0);
            Anchor = UIAnchor.Left | UIAnchor.Top | UIAnchor.Bottom;

            Buttons = new SideMenuButtons();
            Buttons.SetDesignPosition(20, 50);
            Buttons.SetDesignSize(220, 1000);
            Buttons.Anchor = UIAnchor.All;
            Add(Buttons);
        }
    }

    public class SideMenuButtons : UIScrollbox
    {
        public delegate void SideMenuClickEventHandler(UIControl control, object option);
        public event SideMenuClickEventHandler OnSideMenuClick;
        public Stack<object[]> OptionsStack = new();

        public SideMenuButtons()
        {
            //DrawBacking = true;
            //BackColour = new ColourF(0, 0, 0, 0.8f);
            //GradColourX = new ColourF(0, 0, 0, -0.6f);
            //CanFocus = true;
            CanFocus = false;
        }

        public void ShowMenu(object[] options, bool submenu, bool usestack = true)
        {
            ContentArea.ClearChildren();
            if (submenu)
            {
                AddButton("Back", null);
            }
            else if (usestack)
            {
                OptionsStack.Clear();
            }
            if (options != null)
            {
                foreach (var option in options)
                {
                    AddButton(option?.ToString(), option);
                }
            }
            if (usestack)
            {
                OptionsStack.Push(options);
            }
            AnchorChildren();
        }
        public void GoBack()
        {
            if (OptionsStack.Count == 0)
            {
                ShowMenu(null, false, false);
                return;
            }
            OptionsStack.Pop();
            if (OptionsStack.Count == 0)
            {
                ShowMenu(null, false, false);
                return;
            }
            var options = OptionsStack.Peek();
            var submenu = OptionsStack.Count > 1;
            ShowMenu(options, submenu, false);
        }

        private void AddButton(string text, object option)
        {
            var index = ContentArea.Children?.Count ?? 0;
            var offset = index * 32.0f;
            var button = new SideMenuButton(text, offset, option);
            button.OnClick += (ctrl, mb) => { Button_OnClick(ctrl, option); };
            ContentArea.Add(button);
        }

        private void Button_OnClick(UIControl control, object option)
        {
            if (option == null)
            {
                GoBack();
            }
            if (OnSideMenuClick != null)
            {
                OnSideMenuClick(control, option);
            }
        }
    }

    public class SideMenuButton : UIButton
    {
        public SideMenuButton(string text, float offset, object option) : base(text)
        {
            SetDesignPosition(0, offset);
            SetDesignSize(200, 30);
            TextAlign = UITextAlign.Left;
            TextOffset = new Vector2(10, 5);
            TextShadow = true;
            TextShadowOffset = new Vector2(11, 6);
            TextShadowColour = new ColourF(0, 0, 0, 0.2f);
            Tag = option;
        }
    }


    public class SideMenuDropdown : SideMenuButton
    {
        public UIControl Arrow;
        public UIControl Popup;
        public UIScrollbox PopupScrollbox;
        public UITextEdit PopupTextbox;
        public UIListbox PopupListbox;
        public Vector2 PopupPadding = new Vector2(10);
        public UIPopupShowHideAnim PopupAnim;
        public List<object> Items = new();
        public List<UIListboxItem> ListboxItems = new();
        public List<UIListboxItem> FilteredItems = new();
        public string FieldNameText;//optional text to prepend to displayed option
        public bool IsList;
        public bool TextTyped;
        public object SelectedItem;
        public string SelectedText => SelectedItem?.ToString() ?? "";
        public string SelectedFieldText => string.IsNullOrEmpty(FieldNameText) ? SelectedText : $"{FieldNameText}: {SelectedText}";
        public event UIControlEventHandler OnSelectedItemChanged;

        public SideMenuDropdown(float voffset, bool isList = true) : base("", voffset, null)
        {
            IsList = isList;
            TextRightPadding = new Vector2(16, 0);
            CaptureKeyStrokes = true;
            CanScroll = true;

            Arrow = new UIControl();
            Arrow.Texture = UIIcons.DropdownArrow.Down;
            Arrow.TextureMode = UITextureMode.DistanceField;
            Arrow.DrawBacking = true;
            Arrow.BackColour = new ColourF(0, 0, 0, 1);
            Arrow.SetDesignSize(14, 14);
            Arrow.SetDesignPosition(183, 7);
            Add(Arrow);

            Popup = new UIControl();
            Popup.SortOrder = 1000000000;
            Popup.ClipChildren = true;
            Popup.DrawBacking = true;
            Popup.CanFocus = true;
            Popup.BackColour = new ColourF(0.1f, 0.1f, 0.1f, 1.0f);
            Popup.GradColourX = new ColourF(0.1f, 0.1f, 0.1f, 0.0f);
            Popup.GradColourY = new ColourF(0, 0, 0, -0.3f);
            Popup.SetDesignSize(220, 30);

            if (IsList)
            {
                PopupTextbox = new UITextEdit();
                PopupTextbox.SetDesignSize(200, 20);
                PopupTextbox.SetDesignPosition(PopupPadding.X, PopupPadding.Y);
                PopupTextbox.OnClick += PopupTextbox_OnClick;
                PopupTextbox.OnTextChanged += PopupTextbox_OnTextChanged;
                Popup.Add(PopupTextbox);

                PopupListbox = new UIListbox(true, false);
                PopupListbox.BackColour = new ColourF(0, 0, 0, 0.6f);
                PopupListbox.SetScrollIncrements(60);
                PopupListbox.SetDesignSize(200, 30);
                PopupListbox.OnSelectedItemChanged += PopupListbox_OnSelectedItemChanged;
                Popup.Add(PopupListbox);
            }
            else
            {
                PopupScrollbox = new UIScrollbox();
                Popup.Add(PopupScrollbox);
            }

            PopupAnim = new UIPopupShowHideAnim(this, Popup);
            AddAnims(PopupAnim);
        }

        public void AddPopupControl(UIControl c)
        {
            PopupScrollbox?.ContentArea?.Add(c);
            PopupScrollbox?.ContentArea?.ResizeToFitChildren();
            PopupScrollbox?.UpdateScrollBars();
            PopupScrollbox?.UpdateContentPosition();
        }

        public void ClearItems(bool raiseEvent = true)
        {
            SelectItem(null, raiseEvent);
            Items.Clear();
            BuildPopup();
        }
        public void AddItem(object obj, bool select = false)
        {
            Items.Add(obj);
            BuildPopup();
            if (select) SelectItem(obj);
        }
        public void AddItems(params object[] items)
        {
            if (items == null) return;
            if (items.Length == 0) return;
            if ((items.Length == 1) && (items[0] == null)) return;
            //if (Items.Count == 0) SelectItem(items[0]);
            Items.AddRange(items);
            BuildPopup();
        }
        public void SelectItem(object obj, bool raiseEvent = true)
        {
            var changed = (SelectedItem != obj);
            SelectedItem = obj;
            SetText(SelectedFieldText);
            if (TextTyped == false)
            {
                PopupTextbox?.SetText(SelectedText, true, false, false);
            }
            PopupListbox?.SelectItemByValue(SelectedItem, false);
            if (raiseEvent && changed && (OnSelectedItemChanged != null))
            {
                OnSelectedItemChanged(this);
            }
        }

        private void PopupTextbox_OnClick(UIControl control, int button)
        {
            if ((PopupTextbox.SelectionStart == PopupTextbox.SelectionEnd) && (PopupTextbox.CaretPos >= PopupTextbox.Text.Length))
            {
                PopupTextbox.SelectAll();
            }
        }
        private void PopupTextbox_OnTextChanged(UIControl control)
        {
            var term = PopupTextbox.Text;
            TextTyped = !string.IsNullOrEmpty(term);
            FilteredItems.Clear();
            foreach (var item in ListboxItems)
            {
                item.Selected = (SelectedItem == item.Value);
                if (string.IsNullOrEmpty(term))
                {
                    FilteredItems.Add(item);
                }
                else
                {
                    var txt = item?.Text?.Text;
                    if (string.IsNullOrEmpty(txt)) continue;
                    if (txt.Contains(term, StringComparison.InvariantCultureIgnoreCase))
                    {
                        FilteredItems.Add(item);
                    }
                }
            }
            PopupListbox.ClearItems();
            PopupListbox.AddItems(FilteredItems);
            PopupListbox.SelectItemByValue(SelectedItem, false);
        }
        private void PopupListbox_OnSelectedItemChanged(UIControl control)
        {
            var val = PopupListbox.SelectedValue;
            if (val == null) return;
            SelectItem(val);
            HidePopup();
            Focus();
        }


        public void BuildPopup()
        {
            if (IsList)
            {
                ListboxItems.Clear();
                foreach(var obj in Items)
                {
                    var item = obj as UIListboxItem;
                    if (item == null)
                    {
                        item = new UIListboxItem(obj);
                    }
                    ListboxItems.Add(item);
                }

                PopupListbox.ClearItems();
                PopupListbox.AddItems(ListboxItems);
                PopupListbox.SelectItemByValue(SelectedItem, false);
            }
        }
        public void ShowPopup()
        {
            if (Popup.Parent != null) return;//already visible!
            var c = ClientToCanvas(Vector3.Zero);
            var x = c.X - PopupPadding.X;
            var p = new Vector3(x, 0, 0);
            var h = Canvas.Control.Size.Y;
            var w = Math.Max(Size.X + (PopupPadding.X * 2.0f), 150);
            Popup.Alpha = 0;//start the animation off with the box invisible
            Popup.SetDesignSize(w, h);
            Popup.SetDesignPosition(p);
            PopupAnim.PopupVisible = true;

            var th = h - (PopupPadding.Y * 2.0f);//total available height
            var tp = c.Y + (Size.Y * 0.5f);//target position for center of content (without padding)
            float getContentPosition(float contentHeight)
            {
                var cp = tp - (contentHeight * 0.5f);//final content position (without padding)
                if ((cp + contentHeight) > th) cp = th - contentHeight;
                if (cp < 0) cp = 0;
                return cp;
            }

            if (IsList)
            {
                var tbh = 30.0f;//textbox height
                var ch = Items.Count * PopupListbox.ItemSize.Y;//items content total height
                var fh = Math.Min(ch + tbh, th);//final textbox + listbox height
                var bp = getContentPosition(fh);
                PopupTextbox.SetDesignPosition(PopupPadding.X, PopupPadding.Y + bp);
                PopupListbox.SetDesignSize(Size.X, fh - tbh);
                PopupListbox.SetDesignPosition(PopupPadding.X, PopupPadding.Y + bp + tbh);
                PopupListbox.ScrollIntoView(PopupListbox.SelectedItem);
                PopupListbox.SelectItemByValue(SelectedItem, false);
                if (string.IsNullOrEmpty(PopupTextbox.Text))
                {
                    PopupTextbox.SetText(SelectedText, true, false, false);
                }
            }
            else
            {
                var ch = PopupScrollbox.ContentArea.Size.Y;
                var fh = Math.Min(ch, th);
                var bp = getContentPosition(fh);
                PopupScrollbox.SetDesignPosition(PopupPadding.X, PopupPadding.Y + bp);
                PopupScrollbox.SetDesignSize(Size.X, fh);
            }

            Canvas?.Control.Add(Popup);
            Popup.Focus();//PopupTextbox.Focus();
        }
        public void HidePopup()
        {
            PopupAnim.PopupVisible = false;//this triggers the animation to finally hide the popup
        }

        public override void RenderThreadSync()
        {
            base.RenderThreadSync();
            if ((Focused == false) && (Popup.Parent != null) && (Popup.Focused == false))
            {
                HidePopup();
            }
        }


        public override void Click(int button)
        {
            ShowPopup();
            base.Click(button);
        }
        public override void Scroll(float value)
        {
            base.Scroll(value);
            if (PopupAnim.PopupVisible) return;
            if (PopupListbox == null) return;
            var dir = (value > 0) ? -1 : 1;
            PopupListbox.SelectNextItem(dir);
        }
        public override void KeyStroke(in InputKeyStroke key)
        {
            base.KeyStroke(key);
            if (key.Pressed == false) return;
            if (key.Key == InputKeys.Up) PopupListbox.SelectNextItem(-1);
            if (key.Key == InputKeys.Down) PopupListbox.SelectNextItem(1);
        }





    }

}
