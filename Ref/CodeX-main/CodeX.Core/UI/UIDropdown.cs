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
    public class UIDropdown : UIControl
    {
        public UIButton Button;
        public UIControl Arrow;
        public UIListbox Listbox;
        public UITextEdit Textbox;
        public List<object> Items = new();
        public float DropdownMinWidth = 100;
        public float DropdownMaxHeight = 200;
        public bool DropdownVisible;
        public bool AutoFillTextbox = true;
        public object SelectedItem;
        public string SelectedText => SelectedItem?.ToString() ?? "";
        public event UIControlEventHandler OnSelectedItemChanged;

        public UIDropdown(bool typable = false)
        {

            Button = new UIButton("");
            Button.TextAlign = UITextAlign.Left;
            Button.TextOffset = new Vector2(3, 1);
            Button.ClipChildren = true;
            Button.CanScroll = true;
            Button.CaptureKeyStrokes = true;
            Button.OnClick += Button_OnClick;
            Button.OnScroll += Button_OnScroll;
            Button.OnKeyStroke += Button_OnKeyStroke;
            Add(Button);

            Arrow = new UIControl();
            Arrow.Texture = UIIcons.DropdownArrow.Down;
            Arrow.TextureMode = UITextureMode.DistanceField;
            Arrow.DrawBacking = true;
            Arrow.BackColour = new ColourF(0, 0, 0, 1);
            Button.Add(Arrow);

            if (typable)
            {
                Textbox = new UITextEdit();
                Textbox.SetText("");
                Textbox.HoverAnimColour.OffColour = new ColourF(0, 0, 0, 0.0f);
                Textbox.HoverAnimColour.OnColour = new ColourF(0, 0, 0, 0.1f);
                Textbox.CanScroll = true;
                Textbox.OnClick += Textbox_OnClick;
                Textbox.OnScroll += Textbox_OnScroll;
                Textbox.OnKeyStroke += Textbox_OnKeyStroke;
                Textbox.OnTextChanged += Textbox_OnTextChanged;
                Textbox.BackspaceIgnoreSelection = true;
                Button.Add(Textbox);
            }

            SetDesignSize(200, 20);

            Listbox = new UIListbox(true, false);
            Listbox.SortOrder = 1000000000;
            Listbox.BackColour = new ColourF(0, 0, 0, 0.9f);
            Listbox.SetDesignSize(150, 20);
            Listbox.OnSelectedItemChanged += Listbox_OnSelectedItemChanged;
            Listbox.OnMouseDown += Listbox_OnMouseDown;

            SetAnims(new DropdownShowHideAnim(this));
        }

        public void LayoutControls()
        {
            var ds = Size.XY();
            Button.SetDesignSize(ds.X, ds.Y);
            Button.SetDesignPosition(0, 0);
            Arrow.SetDesignSize(14, 14);
            Arrow.SetDesignPosition(ds.X - 17, 2);
            if (Textbox != null)
            {
                Textbox.SetDesignSize(ds.X - 20, ds.Y);
                Textbox.SetDesignPosition(0, 0);
            }
        }
        protected override void AnchorChildren()
        {
            LayoutControls();
            base.AnchorChildren();
        }

        public override void Unload()
        {
            if (Listbox?.Canvas != null)
            {
                Canvas?.RemoveLater(Listbox);
            }
            base.Unload();
        }

        public void ClearItems()
        {
            SelectItem(null);
            Items.Clear();
            BuildDropdown();
        }
        public void AddItem(object obj, bool select = false)
        {
            Items.Add(obj);
            BuildDropdown();
            if (select) SelectItem(obj);
        }
        public void AddItems(params object[] arr)
        {
            if (arr == null) return;
            if (arr.Length == 0) return;
            if ((arr.Length == 1) && (arr[0] == null)) return;
            //if (Items.Count == 0) SelectItem(arr[0]);
            Items.AddRange(arr);
            BuildDropdown();
        }
        public void RemoveItem(object obj)
        {
            Items.Remove(obj);
            BuildDropdown();
        }

        public void SelectItem(object obj)
        {
            var changed = (SelectedItem != obj);
            SelectedItem = obj;
            if (Textbox != null)
            {
                Textbox.SetText(SelectedText, true, false, false);
            }
            else
            {
                Button.SetText(SelectedText);
            }
            Listbox.SelectItemByValue(SelectedItem, false);
            if (changed && (OnSelectedItemChanged != null))
            {
                OnSelectedItemChanged(this);
            }
        }

        public bool ContainsItem(object obj)
        {
            return Listbox.FindItem(obj) != null;
        }

        private void Button_OnClick(UIControl control, int button)
        {
            if (Listbox.Parent != null)
            {
                HideDropdown();
            }
            else
            {
                ShowDropdown();
            }
        }
        private void Button_OnScroll(UIControl control, float value)
        {
            if (DropdownVisible) return;
            if (Button.Focused == false) return;
            var dir = (value > 0) ? -1 : 1;
            Listbox.SelectNextItem(dir);
        }
        private void Button_OnKeyStroke(UIControl control, in InputKeyStroke key)
        {
            if (key.Pressed == false) return;
            if (key.Key == InputKeys.Up) Listbox.SelectNextItem(-1);
            if (key.Key == InputKeys.Down) Listbox.SelectNextItem(1);
        }
        private void Listbox_OnSelectedItemChanged(UIControl control)
        {
            SelectItem(Listbox.SelectedValue);
            HideDropdown();
            if ((Textbox == null) || (Textbox.Focused == false))
            {
                Button.Focus();
            }
        }
        private void Listbox_OnMouseDown(UIControl control, int button, int clicks)
        {
            //this occurs when blank area on listbox was clicked - when no items are in the list
            //also happens in some other edge cases (ugh!)
            SelectItem(Listbox.SelectedValue);
            HideDropdown();
            Button.Focus();
        }


        private void Textbox_OnClick(UIControl control, int button)
        {
            if ((Textbox.SelectionStart == Textbox.SelectionEnd) && (Textbox.CaretPos >= Textbox.Text.Length))
            {
                Textbox.SelectAll();
            }
        }
        private void Textbox_OnScroll(UIControl control, float value)
        {
            if (DropdownVisible) return;
            if (Textbox.Focused == false) return;
            var dir = (value > 0) ? -1 : 1;
            Listbox.SelectNextItem(dir);
        }
        private void Textbox_OnKeyStroke(UIControl control, in InputKeyStroke key)
        {
            if (key.Pressed == false) return;
            if (key.Key == InputKeys.Up) Listbox.SelectNextItem(-1);
            if (key.Key == InputKeys.Down) Listbox.SelectNextItem(1);
        }
        private void Textbox_OnTextChanged(UIControl control)
        {
            //try to fill in a match in the textbox
            if (AutoFillTextbox == false) return;
            var text = Textbox.Text;
            var match = Listbox?.FindItem(text, 0);
            if (match != null)
            {
                var mt = match.Text?.Text ?? match.Value?.ToString() ?? text;
                var cp = Textbox.CaretPos;
                var se = mt.Length;
                Textbox.SetText(mt, false, false, false);
                Textbox.SetSelection(se, cp);
                if (match.Value != SelectedItem)
                {
                    Listbox.SelectItem(match, false);
                    Listbox.ScrollIntoView(match);
                    SelectedItem = match.Value;
                    if (OnSelectedItemChanged != null)
                    {
                        OnSelectedItemChanged(this);
                    }
                }
            }
            else
            {
                if (text != SelectedText)
                {
                    SelectedItem = text;
                    if (OnSelectedItemChanged != null)
                    {
                        OnSelectedItemChanged(this);
                    }
                }
            }
        }

        public void SetSelectedText(string text)
        {
            Textbox?.SetText(text, true, false);
        }


        public void BuildDropdown()
        {
            Listbox.ClearItems();
            Listbox.AddItems(Items);
            Listbox.SelectItemByValue(SelectedItem, false);
        }
        public void ShowDropdown()
        {
            if (Listbox.Parent != null) return;//already visible!
            DropdownVisible = true;
            var p = ClientToCanvas(new Vector3(0, Size.Y, 0));
            var s = Listbox.ItemSize;
            var h = Math.Min(Math.Max(1, Items.Count) * s.Y, DropdownMaxHeight);
            var w = Math.Max(Size.X, DropdownMinWidth);
            var cs = Canvas.Control.Size;
            var px = Math.Min(Math.Max(p.X, 0), cs.X - w);
            var py = Math.Min(Math.Max(p.Y, 0), cs.Y - h);
            p = new Vector3(px, py, p.Z);
            Listbox.Alpha = 0;//start the animation off with the box invisible
            Listbox.SetDesignSize(w, h);
            Listbox.SetDesignPosition(p);

            //Listbox.ContentTargetPos = Vector2.Zero;
            Listbox.ScrollIntoView(Listbox.SelectedItem);//this isn't perfect, above and below lines are kind of hacks
            //Listbox.UpdateContentPosition();

            Canvas?.Control.Add(Listbox);
            Listbox.Focus();
        }
        public void HideDropdown()
        {
            DropdownVisible = false;//this triggers the animation to finally hide the dropdown
        }


        public override void RenderThreadSync()
        {
            base.RenderThreadSync();
            if ((Focused == false) && (Listbox.Parent != null) && (Listbox.Focused == false))
            {
                HideDropdown();
            }
        }


        public class DropdownShowHideAnim : UIAnim
        {
            public UIDropdown Dropdown;
            public bool WasVisible;
            public bool Showing;
            public bool Hiding;
            public float ShowSpeed = 8;
            public float HideSpeed = 4;
            public float ShowValue;//value to control the scrolling out behaviour
            public float HideValue;//value to control the hiding behaviour

            public DropdownShowHideAnim(UIDropdown dropdown) : base(dropdown, 0)
            {
                Dropdown = dropdown;
            }
            
            public override void Update()
            {
                var elapsed = Control.Canvas.ElapsedTime;
                var listbox = Dropdown.Listbox;
                var visible = Dropdown.DropdownVisible;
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
                    var ls = listbox.DesignSize;
                    ls.Y = ls.Y * ShowValue;
                    listbox.Size = ls;
                }
                else
                {
                    //listbox.Size = Vector3.Zero; //this caused some glitches with scrolling
                }
                if (Hiding)
                {
                    HideValue += HideSpeed * elapsed;
                    listbox.Alpha = FloatUtil.Saturate(1.0f - HideValue);
                    if (HideValue >= 1)
                    {
                        Hiding = false;
                        HideValue = 1;
                        ShowValue = 0;
                        Control.Canvas?.RemoveLater(listbox);
                    }
                }
                else
                {
                    listbox.Alpha = 1;
                }
                if (listbox.Parent == null)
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
}
