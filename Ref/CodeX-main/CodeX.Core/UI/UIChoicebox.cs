using CodeX.Core.Numerics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.UI
{
    public class UIChoicebox : UIControl
    {
        public UIButton LButton;
        public UIButton RButton;
        public UIButton MButton;
        public UIControl LArrow;
        public UIControl RArrow;
        public UIControl Popup;
        public UIListbox PopupListbox;
        public Vector2 PopupPadding = new Vector2(10);
        public UIPopupShowHideAnim PopupAnim;
        public List<object> Items = new();
        public List<UIListboxItem> ListboxItems = new();
        public object SelectedItem;
        public string SelectedText => SelectedItem?.ToString() ?? "";
        public event UIControlEventHandler OnSelectedItemChanged;

        public UIChoicebox()
        {
            LArrow = new UIControl();
            LArrow.Texture = UIIcons.DropdownArrow.Left;
            LArrow.TextureMode = UITextureMode.DistanceField;
            LArrow.DrawBacking = true;
            LArrow.BackColour = new ColourF(0, 0, 0, 1);
            LArrow.SetDesignSize(14, 14);
            LArrow.SetDesignPosition(2, 2);
            LButton = new UIButton("");
            LButton.SetDesignSize(20, 20);
            LButton.SetDesignPosition(0, 0);
            LButton.Add(LArrow);
            LButton.ClickAnimOffset.OffsetControl = LArrow;
            LButton.OnClick += LButton_OnClick;
            Add(LButton);

            RArrow = new UIControl();
            RArrow.Texture = UIIcons.DropdownArrow.Right;
            RArrow.TextureMode = UITextureMode.DistanceField;
            RArrow.DrawBacking = true;
            RArrow.BackColour = new ColourF(0, 0, 0, 1);
            RArrow.SetDesignSize(14, 14);
            RArrow.SetDesignPosition(2, 2);
            RButton = new UIButton("");
            RButton.SetDesignSize(20, 20);
            RButton.SetDesignPosition(180, 0);
            RButton.Add(RArrow);
            RButton.ClickAnimOffset.OffsetControl = RArrow;
            RButton.OnClick += RButton_OnClick;
            Add(RButton);

            MButton = new UIButton("");
            MButton.SetDesignSize(160, 20);
            MButton.SetDesignPosition(20, 0);
            MButton.TextAlign = UITextAlign.Center;
            MButton.TextOffset = new Vector2(0, 1);
            MButton.ClipChildren = true;
            MButton.CanScroll = true;
            MButton.CaptureKeyStrokes = true;
            MButton.OnClick += MButton_OnClick;
            Add(MButton);


            SetDesignSize(200, 20);


            Popup = new UIControl();
            Popup.SortOrder = 1000000000;
            Popup.ClipChildren = true;
            Popup.DrawBacking = true;
            Popup.CanFocus = true;
            Popup.BackColour = new ColourF(0.1f, 0.1f, 0.1f, 1.0f);
            Popup.GradColourX = new ColourF(0.1f, 0.1f, 0.1f, 0.0f);
            Popup.GradColourY = new ColourF(0, 0, 0, -0.3f);
            Popup.SetDesignSize(220, 30);

            PopupListbox = new UIListbox(true, false);
            PopupListbox.BackColour = new ColourF(0, 0, 0, 0.6f);
            PopupListbox.SetScrollIncrements(60);
            PopupListbox.SetDesignSize(200, 30);
            PopupListbox.SelectNextWrapping = true;
            PopupListbox.OnSelectedItemChanged += PopupListbox_OnSelectedItemChanged;
            Popup.Add(PopupListbox);

            PopupAnim = new UIPopupShowHideAnim(this, Popup);
            SetAnims(PopupAnim);
        }

        public void LayoutControls()
        {
            var ds = Size.XY();
            LButton.SetDesignSize(20, ds.Y);
            RButton.SetDesignSize(20, ds.Y);
            MButton.SetDesignSize(ds.X - 40, ds.Y);
            RButton.SetDesignPosition(ds.X - 20, 0);
        }
        protected override void AnchorChildren()
        {
            LayoutControls();
            base.AnchorChildren();
        }

        public override void Unload()
        {
            if (Popup?.Canvas != null)
            {
                Canvas?.RemoveLater(Popup);
            }
            base.Unload();
        }

        public void ClearItems()
        {
            SelectItem(null);
            Items.Clear();
            BuildPopup();
        }
        public void AddItem(object obj, bool select = false)
        {
            Items.Add(obj);
            BuildPopup();
            if (select) SelectItem(obj);
        }
        public void AddItems(params object[] arr)
        {
            if (arr == null) return;
            if (arr.Length == 0) return;
            if ((arr.Length == 1) && (arr[0] == null)) return;
            Items.AddRange(arr);
            BuildPopup();
            //if (SelectedItem == null) SelectItem(arr[0]);
        }
        public void RemoveItem(object obj)
        {
            Items.Remove(obj);
            BuildPopup();
        }

        public void SelectItem(object obj)
        {
            var changed = (SelectedItem != obj);
            SelectedItem = obj;
            MButton.SetText(SelectedText);
            PopupListbox.SelectItemByValue(SelectedItem, false);
            if (changed && (OnSelectedItemChanged != null))
            {
                OnSelectedItemChanged(this);
            }
        }


        public void BuildPopup()
        {
            ListboxItems.Clear();
            foreach (var obj in Items)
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
            var tbh = 0f;// 30.0f;//textbox height
            var ch = Items.Count * PopupListbox.ItemSize.Y;//items content total height
            var fh = Math.Min(ch + tbh, th);//final textbox + listbox height
            var bp = getContentPosition(fh);
            //PopupTextbox.SetDesignPosition(PopupPadding.X, PopupPadding.Y + bp);//TODO: reinstate Textbox?
            PopupListbox.SetDesignSize(Size.X, fh - tbh);
            PopupListbox.SetDesignPosition(PopupPadding.X, PopupPadding.Y + bp + tbh);
            PopupListbox.ScrollIntoView(PopupListbox.SelectedItem);
            PopupListbox.SelectItemByValue(SelectedItem, false);

            Canvas?.Control.Add(Popup);
            Popup.Focus();//PopupTextbox.Focus();
        }
        public void HidePopup()
        {
            PopupAnim.PopupVisible = false;//this triggers the animation to finally hide the popup
        }

        private void LButton_OnClick(UIControl control, int button)
        {
            if (PopupAnim.PopupVisible) return;
            if (PopupListbox == null) return;
            PopupListbox.SelectNextItem(-1);
        }
        private void RButton_OnClick(UIControl control, int button)
        {
            if (PopupAnim.PopupVisible) return;
            if (PopupListbox == null) return;
            PopupListbox.SelectNextItem(1);
        }
        private void MButton_OnClick(UIControl control, int button)
        {
            ShowPopup();
        }
        private void PopupListbox_OnSelectedItemChanged(UIControl control)
        {
            var val = PopupListbox.SelectedValue;
            if (val == null) return;
            SelectItem(val);
            HidePopup();
            Focus();
        }

        public override void RenderThreadSync()
        {
            base.RenderThreadSync();
            if ((Focused == false) && (Popup.Parent != null) && (Popup.Focused == false))
            {
                HidePopup();
            }
        }

    }
}
