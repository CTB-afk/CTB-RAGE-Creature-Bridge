using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.UI
{
    public class UITextEdit : UIControl
    {
        public UIFont Font = UIFont.SmallFont;
        public string Text = string.Empty;
        public bool Multiline;
        public bool TextWrap;//only set to true if Multiline
        public int SelectionStart;//index of first highlighted char
        public int SelectionEnd;//index of char after last hightlighted char
        public int DragStartChar;//char index of drag start position
        public int DragCurrentChar;//char index of currently dragged position
        public int CaretPos;//index of char following the caret
        public UIControl Caret = new UIControl();
        public UIControl Selection = new UIControl();
        public Stack<UIControl> SelectionHighlightCache = new();
        public Vector2 TextOffset = new Vector2(3, 1);
        public UITextAlign TextAlign = UITextAlign.Left;
        public UIText TextControl = new UIText();
        public UIChar[] TextBuffer;
        public UICharLayoutInfo[] TextInfoBuffer;
        public UITextLineInfo[] TextLineInfos;
        public float LineHeight;
        public int LineCount;
        public int CharCount;//total number of drawn glyphs
        public float FocusTimer;
        public StringBuilder TextBuilder = new();
        public UIScrollbox ScrollBox;//only used for multiline mode
        public UIControl ScrollArea;//only used for single line mode
        public LinkedList<UndoStep> UndoList;
        public LinkedList<UndoStep> RedoList;
        public int UndoCountMax = 10;//TODO: make this a setting?
        public bool BackspaceIgnoreSelection = false;//special handler for auto-filled textboxes (eg dropdown)
        public bool NumbersOnly = false;
        public bool NumberIntsOnly = false;
        public UIHoverAnimColour HoverAnimColour;
        public UIFocusAnimColour FocusAnimColour;
        public event UIControlEventHandler OnTextChanged;

        public static Setting SelectionColourSetting = Settings.Register("UI.TextSelectionColour", SettingType.Vector4, new Vector4(0, 0.45f, 1, 0.9f));

        public UITextEdit(bool multiline = false, bool animate = true)
        {
            SetDesignSize(300, multiline ? 90 : 20);
            Multiline = multiline;
            TextWrap = multiline;
            DrawBacking = true;
            CanFocus = true;
            MouseCursor = InputMouseCursor.IBeam;
            LineHeight = Font.TextMetrics.tmHeight;
            ClipChildren = true;
            CaptureKeyStrokes = true;

            var content = (UIControl)this;
            if (multiline)
            {
                CanScroll = true;
                ScrollBox = new UIScrollbox(true, false);
                ScrollBox.ContentAutoResize = false;
                ScrollBox.CanFocus = false;
                ScrollBox.ContentPadding = Vector2.Zero;
                Add(ScrollBox);
                content = ScrollBox.ContentArea;
            }
            else
            {
                ScrollArea = new UIControl();
                Add(ScrollArea);
                content = ScrollArea;
            }

            Selection.SetDesignPosition(0, 0);
            Selection.SetDesignSize(0, 0);
            content.Add(Selection);

            TextControl.SetDesignPosition(0, 0);
            TextControl.SetDesignSize(DesignSize);
            TextControl.Anchor = UIAnchor.All;
            TextControl.TextOffset = TextOffset;
            TextControl.TextAlign = TextAlign;
            TextControl.TextWrap = TextWrap;
            TextControl.TextOverflow = true;
            content.Add(TextControl);

            Caret.DrawBacking = true;
            Caret.BackColour = ColourF.Black;
            Caret.SetDesignPosition(3, 1);
            Caret.SetDesignSize(1, LineHeight);
            content.Add(Caret);
            SetSelection(0);

            if (animate)
            {
                HoverAnimColour = new UIHoverAnimColour(this);
                HoverAnimColour.OffColour = new ColourF(1, 1, 1, 0.2f);
                HoverAnimColour.OnColour = new ColourF(1, 1, 1, 0.25f);
                FocusAnimColour = new UIFocusAnimColour(this);
                FocusAnimColour.OnColour = new ColourF(0, 0, 0, 0.15f);
                FocusAnimColour.Additive = true;
                SetAnims(HoverAnimColour, FocusAnimColour);
            }
        }

        public void SetTextWrap(bool wrap)
        {
            //TODO: handle horizontal scrollbar for multiline textbox!
            wrap = Multiline && wrap;
            if (TextWrap == wrap) return;
            TextWrap = wrap;
            TextControl.TextWrap = wrap;
            TextControl.TextUpdate = true;
            UpdateTextBuffer();
            SetSelection(0);
        }
        public void SetText(string text, bool setsel = true, bool canundo = true, bool raiseevent = true)
        {
            if (Text == text) return;
            if (canundo) AddUndoStep();
            Text = text;
            TextControl.SetText(text);
            UpdateTextBuffer();
            if (setsel) SetSelection(0);
            UpdateScrollArea();
            if (raiseevent && (OnTextChanged != null)) OnTextChanged(this);
        }
        public void SetFont(UIFont font)
        {
            if (Font == font) return;
            Font = font;
            TextControl.SetFont(font);
            UpdateTextBuffer();
            SetSelection(SelectionStart, SelectionEnd);
        }

        public override void Click(int button)
        {
            base.Click(button);
        }
        public override void Scroll(float value)
        {
            base.Scroll(value);
            ScrollBox?.Scroll(value);
        }
        public override void DragBegin()
        {
            var i = GetMousedCharacterIndex();
            SetSelection(i);
            DragStartChar = i;
            DragCurrentChar = i;
            FocusTimer = 0;
            base.DragBegin();
        }
        public override void DragEnd()
        {
            base.DragEnd();
        }
        public override void KeyStroke(in InputKeyStroke key)
        {
            base.KeyStroke(key);
            UndoEnable();
            var del = false;
            if (key.Pressed)
            {
                var shft = (key.Modifier & InputKeys.Shift) != 0;
                var ctrl = (key.Modifier & InputKeys.Control) != 0;
                switch (key.Key)
                {
                    case InputKeys.Home: NavigateCaret(-1, 1, shft, ctrl); return;
                    case InputKeys.End: NavigateCaret(1, 1, shft, ctrl); return;
                    case InputKeys.Left: NavigateCaret(-1, 0, shft, ctrl); return;
                    case InputKeys.Right: NavigateCaret(1, 0, shft, ctrl); return;
                    case InputKeys.Up: NavigateCaret(0, -1, shft, ctrl); return;
                    case InputKeys.Down: NavigateCaret(0, 1, shft, ctrl); return;
                    case InputKeys.PageUp: NavigateCaret(0, -1, shft, ctrl); return;//TODO: properly handle this
                    case InputKeys.PageDown: NavigateCaret(0, 1, shft, ctrl); return;//TODO: properly handle this
                    case InputKeys.Delete: del = true; break;
                }
                if (ctrl)
                {
                    switch (key.Key)
                    {
                        case InputKeys.A: SelectAll(); return;
                        case InputKeys.X: Cut(); return;
                        case InputKeys.C: Copy(); return;
                        case InputKeys.V: Paste(); return;
                        case InputKeys.Z: Undo(); return;
                        case InputKeys.Y: Redo(); return;
                        case InputKeys.D: DuplicateLine(); return;
                        case InputKeys.L: DeleteLine(); return;
                        case InputKeys.Back: DeleteWord(-1); return;
                        case InputKeys.Delete: DeleteWord(1); return;
                    }
                }
            }
            var c = key.Char;
            var bsp = (c == '\b');
            var ret = (c == '\r');
            var tab = (c == '\t');
            var con = char.IsControl(c);
            var ok = (del || bsp || ret || tab || (con == false));
            if (NumbersOnly)
            {
                var numok = IsNumericInputOk(c, out var dec);
                ok = (del || bsp || numok);
            }
            if (ok)
            {
                if (ret && (Multiline == false)) return;//dont add a new line for single line textbox!
                if (ret) c = '\n';
                var slen = SelectionEnd - SelectionStart;
                var movl = bsp && ((slen == 0) || BackspaceIgnoreSelection) ? -1 : 0;
                var movr = del && (slen == 0) ? 1 : 0;
                var nspos = SelectionStart + (bsp ? movl : del ? 0 : 1);
                var sslen = SelectionStart + movl;
                var sebeg = SelectionEnd + movr;
                TextBuilder.Clear();
                TextBuilder.Append(Text, 0, Math.Max(0, sslen));
                if ((bsp || del) == false) TextBuilder.Append(c);
                TextBuilder.Append(Text, sebeg, Math.Max(0, Text.Length - sebeg));
                SetText(TextBuilder.ToString(), false, true, false);
                SetSelection(nspos);
                if (OnTextChanged != null) OnTextChanged(this);
            }
        }
        public override void MouseDown(int button, int clicks)
        {
            base.MouseDown(button, clicks);
            if (clicks == 2)//select whole word on double click
            {
                SelectWord(CaretPos);
            }
            if (clicks == 3)//select whole line on triple click
            {
                SelectLine(CaretPos);
            }
            if (clicks == 4)//select all on quad click?
            {
                SelectAll();
            }
        }

        public override void RenderThreadSync()
        {
            if (Dragging)
            {
                var i = GetMousedCharacterIndex();
                if (i != DragCurrentChar)
                {
                    SetSelection(DragStartChar, i);
                    DragCurrentChar = i;
                }
            }
            Selection.Visible = Focused;
            Caret.Visible = Focused && FloatUtil.Frac(FocusTimer) < 0.5f;
            if (Focused) FocusTimer += Canvas.ElapsedTime;
            base.RenderThreadSync();
        }

        protected override void AnchorChildren()
        {
            if (Multiline)
            {
                UpdateScrollArea();
            }
            else
            {
                TextControl.DesignSize = Size;//make sure the text control always fills the area. TODO: use dock:fill?
            }
            base.AnchorChildren();
            UpdateTextBuffer();//need to recalculate everything due to resize...
            SetSelection(SelectionStart, SelectionEnd);
        }

        private void UpdateScrollArea()
        {
            if (Multiline == false) return;
            var ts = new Vector2(Size.X, LineCount * LineHeight + TextOffset.Y + 2);//add some extra breathing room at the end
            var ts3 = new Vector3(ts, 0);
            TextControl.SetDesignSize(ts3);
            ScrollBox.ContentArea.SetDesignSize(ts3);
            ScrollBox.SetDesignSize(Size);
            ScrollBox.UpdateScrollBars();
        }

        private void UpdateTextBuffer()
        {
            var tl = Text?.Length ?? 0;
            if (TextBuffer != null)
            {
                if (tl > TextBuffer.Length)
                {
                    TextBuffer = new UIChar[tl * 2];
                    TextInfoBuffer = new UICharLayoutInfo[tl * 2];
                }
            }
            else
            {
                TextBuffer = new UIChar[tl + 1];
                TextInfoBuffer = new UICharLayoutInfo[tl + 1];
            }
            if (Font == null) return;
            var wrap = TextWrap;
            var overflow = true;
            var ellipsis = false;
            var r = Font.LayoutChars(Text, TextBuffer, TextAlign, Size.XY() - TextOffset, wrap, overflow, ellipsis, TextInfoBuffer);
            LineCount = Math.Max(1, r.LineCount);
            CharCount = r.CharCount;
            if (TextLineInfos != null)
            {
                if (LineCount > TextLineInfos.Length)
                {
                    TextLineInfos = new UITextLineInfo[LineCount * 2];
                }
            }
            else
            {
                TextLineInfos = new UITextLineInfo[LineCount];
            }
            for (int i = 0; i < LineCount; i++)
            {
                TextLineInfos[i] = new UITextLineInfo();
            }
            var curline = 0;
            var lci = 0;
            for (int i = 0; i < tl; i++)
            {
                ref var ci = ref TextInfoBuffer[i];
                if (ci.LineIndex > curline)
                {
                    if (i == 0) continue;//shouldn't really happen
                    ref var pci = ref TextInfoBuffer[lci];
                    ref var li = ref TextLineInfos[curline];
                    li.EndIndex = i;
                    li.Width = pci.OffsetX + pci.CellIncrement;
                    curline = ci.LineIndex;
                    ref var nli = ref TextLineInfos[curline];
                    nli.StartIndex = i;
                }
                lci = i;
            }
            ref var lli = ref TextLineInfos[curline];
            ref var lpci = ref TextInfoBuffer[lci];
            lli.Width = lpci.OffsetX + lpci.CellIncrement;
            lli.EndIndex = lci + 1;
            for (int i = curline + 1; i < LineCount; i++)
            {
                ref var li = ref TextLineInfos[i];
                li.StartIndex = lci + 1;
                li.EndIndex = lci + 2;
                li.Width = 0;
                lci++;
            }
        }



        public int GetCharacterLine(int i)
        {
            if (i <= 0) return 0;
            if (i >= Text.Length) i = Text.Length - 1;
            ref var ti = ref TextInfoBuffer[i];
            return ti.LineIndex;
        }
        public Vector2 GetCharacterPos(int i)
        {
            if (i <= 0) return Vector2.Zero;
            if (i >= Text.Length)
            {
                var li = LineCount - 1;
                ref var l = ref TextLineInfos[li];
                return new Vector2(l.Width, li * LineHeight);
            }
            else
            {
                ref var ti = ref TextInfoBuffer[i];
                return new Vector2(ti.OffsetX, ti.LineIndex * LineHeight);
            }
        }

        public int GetCharacterIndex(Vector2 p)
        {
            if (TextBuffer == null) return 0;
            var lidx = Math.Max(0, Math.Min(LineCount - 1, (int)(p.Y / LineHeight)));
            ref var li = ref TextLineInfos[lidx];
            for (int i = li.StartIndex; i < li.EndIndex; i++)
            {
                ref var ci = ref TextInfoBuffer[i];
                if (ci.OffsetX + ci.CellIncrement * 0.5f > p.X)
                {
                    return i;
                }
            }
            //there's still an annoying bug here - when last char is a newline
            var endchar = li.EndIndex == Text.Length;
            return li.EndIndex - (endchar ? 0 : 1);
        }
        public int GetMousedCharacterIndex()
        {
            var mp = new Vector3(Canvas.MousePosition, 0);
            var cp = TextControl.CanvasToClient(mp).XY() - TextOffset;
            return GetCharacterIndex(cp);
        }


        public void SelectWord(int pos)
        {
            var ss = FindWordBreak(pos, -1);
            var se = FindWordBreak(pos, 1);
            SetSelection(ss, se);
        }
        public void SelectLine(int pos)
        {
            var ss = GetLineStart(pos);
            var se = GetLineEnd(pos);
            SetSelection(ss, se);
        }
        public void SelectAll()
        {
            SetSelection(0, Text.Length + 1);
        }

        public void Cut()
        {
            var sel = GetSelection();
            Clipboard.SetText(sel);
            ReplaceSelection("");
        }
        public void Copy()
        {
            var sel = GetSelection();
            Clipboard.SetText(sel);
        }
        public void Paste()
        {
            var str = Clipboard.GetText();
            if (string.IsNullOrEmpty(str) == false)
            {
                ReplaceSelection(str);
            }
        }

        public void UndoEnable()
        {
            if (UndoList != null) return;
            UndoList = new LinkedList<UndoStep>();
            RedoList = new LinkedList<UndoStep>();
        }
        public void Undo()
        {
            if (UndoList == null) return;
            if (UndoList.Count == 0) return;
            var step = UndoList.Last.Value;
            UndoList.RemoveLast();
            RedoList.AddLast(CreateUndoStep());
            SetText(step.Text, false, false);
            SetSelection(step.SelectionStart, step.SelectionEnd);
            SetCaretPos(step.CaretPos);
        }
        public void Redo()
        {
            if (RedoList == null) return;
            if (RedoList.Count == 0) return;
            var step = RedoList.Last.Value;
            RedoList.RemoveLast();
            UndoList.AddLast(CreateUndoStep());
            SetText(step.Text, false, false);
            SetSelection(step.SelectionStart, step.SelectionEnd);
            SetCaretPos(step.CaretPos);
        }
        private void AddUndoStep()
        {
            if (UndoList == null) return;
            while (UndoList.Count >= UndoCountMax)
            {
                UndoList.RemoveFirst();
            }
            UndoList.AddLast(CreateUndoStep());
            RedoList.Clear();
        }
        private UndoStep CreateUndoStep()
        {
            return new UndoStep()
            {
                Text = Text,
                SelectionStart = SelectionStart,
                SelectionEnd = SelectionEnd,
                CaretPos = CaretPos
            };
        }

        public void DuplicateLine()
        {
            if (Multiline == false) return;
            SelectionStart = GetLineStart(CaretPos);
            SelectionEnd = GetLineEnd(CaretPos) + 1;
            var str = GetSelection();
            SelectionStart = SelectionEnd;
            ReplaceSelection(str);
            SetCaretPos(SelectionEnd - 1);
        }
        public void DeleteLine()
        {
            if (Multiline == false) return;
            SelectionStart = GetLineStart(CaretPos);
            SelectionEnd = GetLineEnd(CaretPos) + 1;
            ReplaceSelection("");
        }
        public void DeleteWord(int dir)
        {
            var ss = CaretPos;
            var se = FindWordBreak(CaretPos, dir);
            SelectionStart = Math.Min(ss, se);
            SelectionEnd = Math.Max(ss, se);
            ReplaceSelection("");
        }

        public string GetSelection()
        {
            if (Text == null) return "";
            var lc = Text.Length - 1;
            var ss = Math.Max(0, Math.Min(lc, SelectionStart));
            var sl = Math.Max(0, Math.Min(lc - ss + 1, SelectionEnd - SelectionStart));
            if (sl <= 0) return "";
            return Text.Substring(ss, sl);
        }
        public void ReplaceSelection(string str)
        {
            if (Multiline == false) str = str.Replace("\n", "").Replace("\r", "");
            var nspos = SelectionStart + (str?.Length ?? 0);
            var sslen = SelectionStart;
            var sebeg = SelectionEnd;
            TextBuilder.Clear();
            TextBuilder.Append(Text, 0, Math.Min(Text.Length, Math.Max(0, sslen)));
            if (string.IsNullOrEmpty(str) == false)
            {
                if (NumbersOnly)
                {
                    var exdec = false;
                    for (int i = 0; i < str.Length; i++)
                    {
                        var c = str[i];
                        var ok = IsNumericInputOk(c, out var dec);
                        if (ok == false) continue;
                        if (dec)
                        {
                            if (exdec) continue;
                            exdec = true;
                        }
                        TextBuilder.Append(c);
                    }
                }
                else
                {
                    TextBuilder.Append(str);
                }
            }
            TextBuilder.Append(Text, sebeg, Math.Max(0, Text.Length - sebeg));
            SetText(TextBuilder.ToString(), false);
            SetSelection(nspos);
        }

        public void NavigateCaret(int x, int y, bool addsel, bool fulwrd)
        {
            var ss = CaretPos == SelectionStart ? SelectionEnd : SelectionStart;
            var np = CaretPos;
            if (x != 0)
            {
                if (y != 0)//home/end
                {
                    if (fulwrd) //go to beginning/end of text when fulwrd==true
                    {
                        np = (x < 0) ? 0 : Text.Length + 1;
                    }
                    else
                    {
                        np = (x > 0) ? GetLineEnd(CaretPos) : GetLineStart(CaretPos);
                    }
                }
                else//left/right arrow
                {
                    if (fulwrd)//scan ahead/back to find the next whitespace in the given direction
                    {
                        np = FindWordBreak(CaretPos, x);
                    }
                    else //just move one char forward/back
                    {
                        np = CaretPos + x;
                    }
                }
            }
            else if (y != 0)//up/down arrow
            {
                var cpos = GetCharacterPos(CaretPos);
                var npos = cpos + new Vector2(0, y * LineHeight);
                np = GetCharacterIndex(npos);
            }
            if (np != CaretPos)
            {
                SetSelection(addsel ? ss : np, np);
            }
        }

        public void SetSelection(int pos)
        {
            SetSelection(pos, pos);
        }
        public void SetSelection(int start, int end)//caret position is always moved to end (end can be before start)
        {
            if (Font == null) return;
            if (Text == null) return;
            if (TextBuffer == null) return;
            if (TextInfoBuffer == null) return;
            if (TextLineInfos == null) return;
            var swap = end < start;
            if (swap) BufferUtil.Swap(ref start, ref end);
            var cc = Text.Length;
            start = Math.Max(0, Math.Min(start, cc));
            end = Math.Max(Math.Max(0, Math.Min(end, cc)), start);
            SelectionStart = start;
            SelectionEnd = end;
            SetCaretPos(swap ? start : end);
            UpdateSelectionHighlight();
        }
        public void SetCaretPos(int i)
        {
            var se = GetCharacterPos(i);
            var cp = se + TextOffset;
            var cs = new Vector2(1, LineHeight);
            Caret.SetDesignPosition(cp.X, cp.Y);
            Caret.SetDesignSize(cs.X, cs.Y);
            CaretPos = i;
            FocusTimer = 0;
            EnsureCaretInView();
        }

        private void EnsureCaretInView()
        {
            var cp = Caret.Position.XY();
            var cs = Caret.Size.XY();
            if (Multiline)
            {
                var pady = new Vector2(0, 2);
                ScrollBox?.ScrollIntoView(cp - pady, cp + cs + pady);
            }
            else if (ScrollArea != null)
            {
                var sx = ScrollArea.Position.X;
                var sp = cp.X + sx;
                var spr = sp - Size.X + TextOffset.X;
                var spl = sp - TextOffset.X;
                var spx = (spr > 0) ? spr : (spl < 0) ? spl : 0;
                ScrollArea.Position.X = Math.Min(0, sx - spx);
            }
        }


        private void UpdateSelectionHighlight()
        {
            if (SelectionStart == SelectionEnd)
            {
                if (Selection.Children != null && Selection.Children.Count > 0)
                {
                    for (int i = 0; i < Selection.Children.Count; i++)
                    {
                        SelectionHighlightCache.Push(Selection.Children[i]);
                    }
                    Selection.ClearChildren();
                }
                return;
            }
            var cps = GetCharacterPos(SelectionStart);
            var cpe = GetCharacterPos(SelectionEnd);
            var cls = GetCharacterLine(SelectionStart);
            var cle = GetCharacterLine(SelectionEnd);
            var linecount = 1 + Math.Max(0, cle - cls);
            var sc = Selection.Children;
            var scc = sc != null ? sc.Count : 0;
            while (scc < linecount)
            {
                if (SelectionHighlightCache.TryPop(out var c) == false) c = new UIControl();
                c.DrawBacking = true;
                c.BackColour = new ColourF(SelectionColourSetting.GetVector4());
                Selection.Add(c);
                scc = Selection.Children.Count;
            }
            while (scc > linecount)
            {
                var c = Selection.Children.LastOrDefault();
                SelectionHighlightCache.Push(c);
                Selection.Remove(c);
                scc = Selection.Children.Count;
            }
            var ll = linecount - 1;
            for (int i = 0; i < linecount; i++)
            {
                var c = Selection.Children[i];
                var li = i + cls;
                var lw = TextLineInfos[li].Width;
                var y = LineHeight * li + TextOffset.Y;
                var x0 = (i == 0 ? cps.X : 0) + TextOffset.X;
                var x1 = (i == ll ? cpe.X : lw) + TextOffset.X;
                var w = Math.Max(2, x1 - x0);
                c.SetDesignPosition(x0, y);
                c.SetDesignSize(w, LineHeight);
            }

        }


        private bool IsNumericInputOk(char c, out bool dec)
        {
            var num = char.IsNumber(c);
            dec = (c == '.');//TODO: handle other number styles?
            if (num) return true;
            if (dec)
            {
                if (NumberIntsOnly) return false;
                if (string.IsNullOrEmpty(Text)) return true;
                for (int i = 0; i < Text.Length; i++)
                {
                    if ((i >= SelectionStart) && (i < SelectionEnd)) continue;
                    var tc = Text[i];
                    if (tc == '.')
                    {
                        return false;//already an existing dot...
                    }
                }
                return true;//no existing dot, a dot here might be ok
            }
            return false;
        }

        private int FindWordBreak(int pos, int dir)
        {
            var inc = (dir > 0) ? 1 : -1;
            var p = pos - ((dir > 0) ? 1 : 0);
            var n = 0;
            while (true)
            {
                p += inc;
                if (p < 0) { p = 0; break; }
                if (p >= Text.Length) { p = Text.Length; break; }
                if (char.IsWhiteSpace(Text[p]))
                {
                    if ((dir > 0) != (n > 0)) p++;//if going forward and first char, or going back and not first char
                    break;
                }
                n++;
            }
            return p;
        }
        private int GetLineStart(int pos)
        {
            var li = GetCharacterLine(pos);
            return TextLineInfos[li].StartIndex;
        }
        private int GetLineEnd(int pos)
        {
            var li = GetCharacterLine(pos);
            var endoff = (li == LineCount - 1) ? 0 : 1;//this shouldn't be necessary..
            return TextLineInfos[li].EndIndex - endoff;
        }

        public struct UITextLineInfo
        {
            public float Width;//total width of this line when laid out
            public int StartIndex;//index of first char of this line
            public int EndIndex;//non-inclusive (ie index of first char of next line)
            public override string ToString()
            {
                return $"{StartIndex} : {EndIndex} : {Width}";
            }
        }
        public struct UndoStep
        {
            public string Text;
            public int SelectionStart;
            public int SelectionEnd;
            public int CaretPos;
        }
    }
}
