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
    public class UIListbox : UIScrollbox
    {
        public Vector2 ItemSize = new Vector2(40, 20);//uses X for horizontal, Y for vertical, (0=use full width/height)
        public Vector2 ItemSpacing = new Vector2(0, 0);//spacing between items
        public Vector2 ListPadding = new Vector2(0, 0);//added to all sides of content area
        public bool SelectNextWrapping = false;//set to true if SelectNectItem can wrap around from beginning/end
        public UIListboxItem HoveredItem;
        public UIListboxItem SelectedItem;
        public object SelectedValue => SelectedItem?.Value;
        public event UIControlEventHandler OnSelectedItemChanged;
        public UIHoverAnimColour HoverAnimColour;
        public UIFocusAnimColour FocusAnimColour;
        public static ColourF SelectionColour = new ColourF(UITextEdit.SelectionColourSetting.GetVector4());
        public static ColourF HoverColour = new ColourF(0.5f);

        public UIListbox(bool vertical = true, bool animate = true) : base(vertical, !vertical)
        {
            ContentAutoResize = false;
            DrawBacking = true;
            BackColour = new ColourF(0, 0, 0, 0.5f);
            CaptureKeyStrokes = true;

            if (animate)
            {
                //TODO: handle colour animation for hovered items
                HoverAnimColour = new UIHoverAnimColour(this);
                HoverAnimColour.OffColour = new ColourF(0, 0, 0, 0.2f);
                HoverAnimColour.OnColour = new ColourF(0, 0, 0, 0.35f);
                FocusAnimColour = new UIFocusAnimColour(this);
                FocusAnimColour.OnColour = new ColourF(0, 0, 0, 0.15f);
                FocusAnimColour.Additive = true;
                SetAnims(HoverAnimColour, FocusAnimColour);
            }
        }


        public UIListboxItem AddItem(object obj, bool dolayout = true)
        {
            var item = obj as UIListboxItem;
            if (item == null)
            {
                item = new UIListboxItem(obj);
            }
            ContentArea.Add(item);
            if (dolayout) LayoutItems();
            return item;
        }
        public void AddItems(IEnumerable<object> items)
        {
            if (items == null) return;
            foreach (var obj in items)
            {
                var item = obj as UIListboxItem;
                if (item == null)
                {
                    item = new UIListboxItem(obj);
                }
                ContentArea.Add(item);
            }
            LayoutItems();
        }
        public void RemoveItem(UIListboxItem item)
        {
            ContentArea.Remove(item);
            LayoutItems();
        }
        public void ClearItems()
        {
            SelectedItem = null;
            ContentArea.ClearChildren();
            LayoutItems();
        }

        public void LayoutItems()
        {
            var items = ContentArea.Children;
            if (items == null)
            {
                ContentArea.SetDesignSize(0, 0);
                UpdateScrollBars();
                return;
            }
            var pad2 = ListPadding * 2;
            var ic = items.Count;
            var cp = ScrollHorizontal ? new Vector2(pad2.X, 0) : new Vector2(0, pad2.Y);
            var cs = (ic * ItemSize) + ((ic - 1) * ItemSpacing) + cp;
            var sx = ScrollHorizontal ? cs.X : Size.X;
            var sy = ScrollHorizontal ? Size.Y : cs.Y;
            ContentArea.SetDesignSize(sx, sy);
            var p = new Vector3(ListPadding, 0);
            var s = Size.XY() - pad2;
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                item.SetDesignPosition(p);
                if (ScrollHorizontal)
                {
                    item.SetSize(new Vector3(ItemSize.X, s.Y, 0));
                    p.X += ItemSize.X + ItemSpacing.X;
                }
                else
                {
                    item.SetSize(new Vector3(s.X, ItemSize.Y, 0));
                    p.Y += ItemSize.Y + ItemSpacing.Y;
                }
            }
            UpdateScrollBars();
        }

        protected override void AnchorChildren()
        {
            LayoutItems();
            UpdateContentPosition();
        }

        public override void RenderThreadSync()
        {
            base.RenderThreadSync();
            if (Visible == false) return;
            var h = Hovered ? GetHoveredItem() : null;
            HoverItem(h);
            var items = ContentArea.Children;
            if (items == null) return;
            var ic = items.Count;
            if (ic == 0) return;
            var il = Math.Max(0, ic - 1);
            var isp = ItemSize + ItemSpacing;
            var vdiv = Vector2.Max(Vector2.One, isp);
            var pmin = new Vector3(-ListPadding, 0) - ContentArea.Position;
            var pmax = pmin + Size;
            var vmin = pmin.XY() / vdiv;
            var vmax = pmax.XY() / vdiv;
            var imin = Math.Min(Math.Max(0, (int)(ScrollHorizontal ? vmin.X : vmin.Y)), il);
            var imax = Math.Min(Math.Max(0, (int)(ScrollHorizontal ? vmax.X : vmax.Y)), il);
            for (var i = 0; i < imin; i++)
            {
                items[i].Visible = false;//TODO: optimise this!
            }
            for (var i = imin; i <= imax; i++)
            {
                var item = items[i] as UIListboxItem;
                if (item != null)
                {
                    item.Animate();
                    item.Visible = true;
                }
            }
            for (var i = imax + 1; i < ic; i++)
            {
                items[i].Visible = false;//TODO: optimise this!
            }
        }

        public override void DragBegin()
        {
            var item = GetHoveredItem();
            SelectItem(item);
            base.DragBegin();
        }

        public void SelectItemByValue(object val, bool raiseevent = true)
        {
            var item = FindItem(val);
            SelectItem(item, raiseevent);
        }

        public void SelectItem(UIListboxItem item, bool raiseevent = true)
        {
            if (SelectedItem == item) return;
            if (SelectedItem != null)
            {
                SelectedItem.Selected = false;
            }
            if (item != null)
            {
                item.Selected = true;
            }
            SelectedItem = item;
            if (raiseevent)
            {
                if (OnSelectedItemChanged != null) OnSelectedItemChanged(this);
            }
        }

        public void HoverItem(UIListboxItem item)
        {
            if (HoveredItem == item) return;
            if (HoveredItem != null)
            {
                HoveredItem.ItemHovered = false;
            }
            if (item != null)
            {
                item.ItemHovered = true;
            }
            HoveredItem = item;
        }

        public UIListboxItem GetHoveredItem()
        {
            var items = ContentArea.Children;
            if (items == null) return null;
            var mp = new Vector3(Canvas.MousePosition, 0);
            var cp = ContentArea.CanvasToClient(mp).XY() - ListPadding;
            var iv = ItemSize + ItemSpacing;
            var id = (int)(ScrollHorizontal ? (cp.X / iv.X) : (cp.Y / iv.Y));
            if (id < 0) return null;
            if (id >= items.Count) return null;
            var item = items[id] as UIListboxItem;
            return item;
        }

        public UIListboxItem FindItem(object val)
        {
            var items = ContentArea.Children;
            if (items == null) return null;
            if (val is string str)
            {
                foreach (var child in items)
                {
                    if (child is UIListboxItem item)
                    {
                        var istr = item.Value as string;
                        if (istr == str)
                        {
                            return item;
                        }
                    }
                }
            }
            else
            {
                foreach (var child in items)
                {
                    if (child is UIListboxItem item)
                    {
                        if (item.Value == val)
                        {
                            return item;
                        }
                    }
                }
            }
            return null;
        }

        public UIListboxItem FindItem(string text, int startIndex = 0)
        {
            var items = ContentArea.Children;
            if (items == null) return null;
            while (true)
            {
                UIListboxItem match = null;
                for (int i = startIndex; i < items.Count; i++)
                {
                    var lbi = items[i] as UIListboxItem;
                    if (lbi == null) continue;
                    if (lbi.Text?.Text == null) continue;
                    if (lbi.Text.Text.StartsWith(text, StringComparison.InvariantCultureIgnoreCase))
                    {
                        if (match != null)
                        {
                            if (lbi.Text.Text.Length < match.Text.Text.Length) match = lbi;
                        }
                        else
                        {
                            match = lbi;
                        }
                    }
                }
                if (match != null) return match;
                if (startIndex == 0) break;
                startIndex = 0;
            }
            return null;
        }

        public int GetSelectedIndex()
        {
            var items = ContentArea.Children;
            if (items == null) return -1;
            return items.IndexOf(SelectedItem);
        }

        public void SelectNextItem(int dir)
        {
            var items = ContentArea.Children;
            if (items == null) return;
            var ic = items.Count;
            if (ic == 0) return;
            var i = GetSelectedIndex() + dir;
            if (SelectNextWrapping)
            {
                while (i < 0) i += ic;
                while (i >= ic) i -= ic;
            }
            else
            {
                i = Math.Min(Math.Max(0, i), ic - 1);
            }
            var item = items[i] as UIListboxItem;
            SelectItem(item);
            ScrollIntoView(item);
        }

        public override void KeyStroke(in InputKeyStroke key)
        {
            base.KeyStroke(key);
            if (key.Pressed)
            {
                switch (key.Key)
                {
                    case InputKeys.Up: SelectNextItem(-1); return;
                    case InputKeys.Down: SelectNextItem(1); return;
                }
            }

            var c = key.Char;
            if (char.IsControl(c) == false)
            {
                var cstr = c.ToString();
                var selind = GetSelectedIndex();
                var startind = Math.Max(selind + 1, 0);
                var match = FindItem(cstr, startind);
                if (match != null)
                {
                    SelectItem(match);
                    ScrollIntoView(SelectedItem);
                }
            }
        }

    }
    public class UIListboxItem : UIControl
    {
        public object Value;
        public bool Selected;
        public bool ItemHovered;//need to use this instead of Hovered to ensure only one item can be hovered at a time
        public UIText Text;

        public UIListboxItem(object val)
        {
            Value = val;
            if (val is UIControl ctrl)
            {
                SetDesignSize(ctrl.DesignSize);//allow any control to get wrapped in a UIListboxItem
                Add(ctrl);
            }
            else
            {
                var text = val as string;
                if (text == null)
                {
                    text = (val != null) ? val.ToString() : "null";
                }
                Text = new UIText(text);
                Text.TextAutoEllipsis = true;
                Text.SetDesignPosition(2, 0);
                SetDesignSize(100, 20);
                Add(Text);
            }
        }

        protected override void AnchorChildren()
        {
            if (Text != null)
            {
                Text.SetDesignSize(Size - new Vector3(10, 0, 0));
            }
            base.AnchorChildren();
        }

        public void Animate()
        {
            var c = Selected ? UIListbox.SelectionColour : ItemHovered ? UIListbox.HoverColour : new ColourF(0);
            DrawBacking = Selected || ItemHovered;
            BackColour = c;
        }

    }
}
