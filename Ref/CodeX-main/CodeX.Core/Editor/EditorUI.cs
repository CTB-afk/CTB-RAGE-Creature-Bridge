using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.Editor
{
    public class EditorUI : UIControl
    {
        public EditorScene Editor;
        public EditorMainPanel MainPanel;
        public EditorSettingsPanel SettingsPanel;
        public EditorSelectionItem HoverItem;
        public UIText HoverNameLabel;


        public bool SettingsPanelVisible
        {
            get => SettingsPanel?.Visible ?? false;
            set
            {
                if (SettingsPanel == null) return;
                SettingsPanel.Visible = value;
                AnchorMainPanel();
                Editor?.RaiseSettingsPanelVisibilityChanged();
            }
        }
        public bool CreatePanelVisible
        {
            get => MainPanel?.CreateSubPanel?.Visible ?? false;
            set
            {
                if(MainPanel == null) return;
                if (MainPanel.CreateSubPanel == null) return;
                MainPanel.CreateSubPanel.Visible = value;
                MainPanel.Flowbox.DoFlowLayout();
                MainPanel.Scrollbox.ResizeForChildren();
                Editor?.RaiseCreatePanelVisibilityChanged();
            }
        }
        public bool DeletePanelVisible
        {
            get => MainPanel?.DeleteSubPanel?.Visible ?? false;
            set
            {
                if (MainPanel == null) return;
                if (MainPanel.DeleteSubPanel == null) return;
                MainPanel.DeleteSubPanel.Visible = value;
                MainPanel.Flowbox.DoFlowLayout();
                MainPanel.Scrollbox.ResizeForChildren();
                Editor?.RaiseDeletePanelVisibilityChanged();
            }
        }


        public EditorUI(EditorScene editor)
        {
            Editor = editor;
            SetDesignSize(1920, 1080);
            Anchor = UIAnchor.All;
            Editor.AddUIControl(this);

            HoverNameLabel = new UIText();
            HoverNameLabel.Visible = false;
            HoverNameLabel.TextAutoSize = true;
            HoverNameLabel.TextShadow = true;
            Add(HoverNameLabel);

            MainPanel = new EditorMainPanel(this);
            Add(MainPanel);

            SettingsPanel = new EditorSettingsPanel(this);
            Add(SettingsPanel);

            AnchorPanels();
        }


        public void EditorUpdate()
        {
            UpdateHoverName();

            MainPanel.EditorUpdate(Editor);
            SettingsPanel.EditorUpdate(Editor);
        }


        private void UpdateHoverName()
        {
            var mode = EditorScene.HoverNameLabelSetting.GetString();
            if ((string.IsNullOrEmpty(mode) == false) && (Editor.MouseRayIntersection.CurrentHitEntity != null))
            {
                var hoverItem = new EditorSelectionItem(Editor.MouseRayIntersection);
                if (HoverItem.IsSameAs(hoverItem) == false)
                {
                    HoverNameLabel.SetText(hoverItem.ToString());
                    HoverNameLabel.Visible = true;
                    HoverItem = hoverItem;
                }
                var lw = HoverNameLabel.Size;
                var mp = Canvas.MousePosition;
                if ((Editor.CurrentInputManager != null) && (Editor.CurrentInputManager.MouseCursorVisible == false))
                {
                    mp = new Vector2(Size.X, Size.Y) * 0.5f;
                }
                var yoff = 30.0f;
                if (mode == "Above") yoff = -yoff;
                HoverNameLabel.SetPosition(new Vector3(mp.X - (lw.X * 0.5f), mp.Y + yoff, 0.1f));
            }
            else if (HoverNameLabel.Visible)
            {
                HoverItem = new EditorSelectionItem();
                HoverNameLabel.Visible = false;
            }
        }


        public void AnchorPanels()
        {
            if (SettingsPanel == null) return;
            SettingsPanel.SetDesignPosition(1920 - SettingsPanel.Size.X, 0);
            AnchorMainPanel();
        }
        public void AnchorMainPanel()
        {
            if (MainPanel == null) return;
            if (SettingsPanel == null) return;
            var spw = SettingsPanel.Visible ? SettingsPanel.Size.X : 0;
            MainPanel.SetDesignPosition(1920 - MainPanel.Size.X - spw, 0);
            AnchorChild(MainPanel);
        }
        protected override void AnchorChild(UIControl c)
        {
            var p = c as EditorPanel;
            if (p == null)
            {
                base.AnchorChild(c);
                return;
            }
            var sdiff = Size - DesignSize;
            var pos = c.DesignPosition;
            var size = c.DesignSize;
            size.X = c.Size.X;//preserve the custom panel width when resizing parent
            pos.X += sdiff.X;//basic right anchoring otherwise
            size.Y += sdiff.Y;//top+bottom anchor
            c.SetPosition(pos);
            c.SetSize(size);
        }
    }

    public class EditorPanel : UIControl
    {
        public EditorUI Owner;
        public EditorScene Editor;
        public UIButton CloseButton;
        public UIScrollbox Scrollbox;
        public UIFlowbox Flowbox;
        public Setting ExpandStates;
        public Setting WidthState;
        public float MinWidth = 200;
        public float MaxWidth = 10000;
        public float ResizeHandleWidth = 5;
        public float ResizeStartWidth;
        public Vector3 ResizeStartPos;
        public bool Resizing;

        public EditorPanel(EditorUI owner)
        {
            Owner = owner;
            Editor = owner.Editor;
            SetDesignSize(250, 1080);
            SetDesignPosition(1670, 0);
            Anchor = UIAnchor.Right | UIAnchor.Top | UIAnchor.Bottom;
            CanFocus = true;
            CanDrag = true;
            NeedsRenderSync = true;
        }

        public void AddCloseButton()
        {
            CloseButton = new UIButton("");
            CloseButton.Texture = UIIcons.CloseButton.Default;
            CloseButton.TextureMode = UITextureMode.DistanceField;
            CloseButton.Anchor = UIAnchor.Top | UIAnchor.Right;
            CloseButton.SetDesignSize(14, 14);
            CloseButton.SetDesignPosition(DesignSize.X - 18, 4);
            CloseButton.ClickAnimColour.OffColour = new ColourF(1, 1, 1, 0.5f);
            CloseButton.ClickAnimColour.OnColour = new ColourF(1, 1, 1, 0.7f);
            CloseButton.HoverAnimColour.OnColour = new ColourF(0, 0, 0, 0.3f);
            CloseButton.FocusAnimColour.OnColour = new ColourF(0, 0, 0, 0.1f);
            Add(CloseButton);
        }
        public void AddScrollbox()
        {
            Scrollbox = new UIScrollbox();
            Scrollbox.SetScrollIncrements(60);
            Scrollbox.SetDesignPosition(ResizeHandleWidth, 20);
            Scrollbox.SetDesignSize(250 - ResizeHandleWidth, 1060);
            Scrollbox.Anchor = UIAnchor.All;
            Add(Scrollbox);

            Flowbox = new UIFlowbox();
            Flowbox.FlowSpacing = new Vector2(0, 5);
            Flowbox.SetDesignSize(Scrollbox.Size.X - 5, 20);
            Scrollbox.ContentArea.Add(Flowbox);
        }

        public void AddSubPanel(EditorSubPanel panel)
        {
            Flowbox.AddFlow(panel);
        }

        public void SaveExpandStates()
        {
            if (ExpandStates == null) return;
            var list = Flowbox?.Children;
            if (list == null) return;
            var sb = new StringBuilder();
            foreach (var ctrl in list)
            {
                var sp = ctrl as EditorSubPanel;
                if (sp == null) continue;
                if (string.IsNullOrEmpty(sp.ID)) continue;
                sb.Append($"{sp.ID}:{sp.Expand};");
            }
            ExpandStates.Set(sb.ToString());
        }
        public void LoadExpandStates(Setting expandStates)
        {
            ExpandStates = expandStates;
            if (ExpandStates == null) return;
            var list = Flowbox?.Children;
            if (list == null) return;
            var sso = StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries;
            var arr = ExpandStates.GetString()?.Split(';', sso);
            if (arr == null) return;
            var dict = new Dictionary<string, bool>();
            foreach (var item in arr)
            {
                var parts = item.Split(':', sso);
                if (parts == null) continue;
                if (parts.Length != 2) continue;
                var id = parts[0];
                bool.TryParse(parts[1], out var expand);
                dict[id] = expand;
            }
            foreach (var ctrl in list)
            {
                var sp = ctrl as EditorSubPanel;
                if (sp == null) continue;
                if (string.IsNullOrEmpty(sp.ID)) continue;
                if (dict.TryGetValue(sp.ID, out var expand))
                {
                    sp.Expand = expand;
                }
            }
            Flowbox.DoFlowLayout();
        }

        public void SaveWidthState()
        {
            if (WidthState == null) return;
            WidthState.Set(Size.X);
        }
        public void LoadWidthState(Setting widthState)
        {
            WidthState = widthState;
            if (WidthState == null) return;
            var w = WidthState.GetFloat();
            SetSize(new Vector3(w, Size.Y, Size.Z));
        }

        public override void DragBegin()
        {
            base.DragBegin();
            Resizing = GetMouseResizeDir() == UIAnchor.Left;
            ResizeStartPos = DragPosition;
            ResizeStartWidth = Size.X;
            DragNoLimit = Resizing;
        }
        public override void DragEnd()
        {
            base.DragEnd();
            Resizing = false;
            DragNoLimit = false;
        }
        public override void RenderThreadSync()
        {
            MouseCursor = InputMouseCursor.Default;
            if (CanDrag)
            {
                if (Resizing)
                {
                    var dp = DragPosition;
                    var ps = Parent != null ? Parent.Size : new Vector3(float.MaxValue);
                    var d = dp - ResizeStartPos;
                    var s = Size;
                    var p = Position;
                    p.X = Math.Max(dp.X, 0);
                    s.X = ResizeStartWidth - d.X - (p.X - dp.X);
                    var os = s;
                    var maxw = MathF.Min(MaxWidth, ps.X - p.X);
                    s.X = MathF.Min(s.X, maxw);
                    s.X = MathF.Max(s.X, MinWidth);
                    var es = s - os;
                    p.X -= es.X;
                    SetSize(s);
                    SetPosition(p);
                    UpdateDesignPosition();//to preserve the custom panel width when resizing parent
                    SaveWidthState();
                    DragPosition = Position;//don't move later when resizing
                }
                if (Resizing || Hovered)
                {
                    var rs = Dragging ? Resizing : GetMouseResizeDir() == UIAnchor.Left;
                    if (rs) MouseCursor = InputMouseCursor.SizeWE;
                }
            }
            base.RenderThreadSync();
        }
        protected override void AnchorChildren()
        {
            base.AnchorChildren();
            if (Scrollbox == null) return;
            Flowbox.SetDesignSize(Scrollbox.Size.X - 5, 20);//flow layout will auto adjust the height later
            Owner.AnchorMainPanel();
        }

        private UIAnchor GetMouseResizeDir()
        {
            var rs = UIAnchor.None;
            var mp = CanvasToClient(new Vector3(Canvas.MousePosition, 0));
            if (mp.X <= ResizeHandleWidth) rs |= UIAnchor.Left;
            return rs;
        }

    }

    public class EditorSubPanel : UIFlowbox
    {
        public EditorPanel Panel;
        public EditorUI Owner;
        public EditorScene Editor;
        public UIButton TitleBar;//for convenience
        public UIControl ExpandArrow;
        public UIButton CloseButton;
        public string TitleText;
        public float TitleHeight = 24;
        public float FieldLineHeight = 20;
        public bool Expand = true;
        public ExpanderAnim ExpandAnim;
        public bool ChildrenVisible = true;

        public EditorSubPanel(EditorPanel panel, string id, string title)
        {
            ID = id;
            Panel = panel;
            Owner = panel.Owner;
            Editor = panel.Editor;
            SetDesignPosition(5, 5);
            SetDesignSize(240, 20);
            Anchor = UIAnchor.Left | UIAnchor.Right;
            DrawBacking = true;
            ClipChildren = true;
            BackColour = new ColourF(0, 0, 0, 0.4f);
            FlowDirection = UIFlowDirection.TopToBottom;

            TitleText = title;
            TitleBar = new UIButton(title);
            TitleBar.SetDesignSize(DesignSize.X, TitleHeight);
            TitleBar.TextOffset = new Vector2(20, 2);
            TitleBar.TextAlign = UITextAlign.Left;
            TitleBar.DrawBacking = true;
            TitleBar.BackColour = new ColourF(0, 0, 0, 0.5f);
            TitleBar.ClickAnimColour.OffColour = new ColourF(0, 0, 0, 0.5f);
            TitleBar.ClickAnimColour.OnColour = new ColourF(0, 0, 0, 0.75f);
            TitleBar.ClickAnimOffset.OnOffset = Vector3.Zero;
            TitleBar.OnClick += TitleBar_OnClick;
            AddFlowBlocker(TitleBar);

            ExpandArrow = new UIControl();
            ExpandArrow.Texture = UIIcons.DropdownArrow.Down;
            ExpandArrow.TextureMode = UITextureMode.DistanceField;
            ExpandArrow.DrawBacking = true;
            ExpandArrow.BackColour = new ColourF(1, 1, 1, 1);
            ExpandArrow.SetDesignSize(14, 14);
            ExpandArrow.SetDesignPosition(3, 3);
            TitleBar.Add(ExpandArrow);

            ExpandAnim = new ExpanderAnim(this);
            SetAnims(ExpandAnim);

        }
        public override void DoFlowLayout()
        {
            TitleBar?.SetSize(new Vector3(Size.X, TitleHeight, 0));//need to manually resize this blocker
            base.DoFlowLayout();
        }

        public UIButton AddCloseButton()
        {
            CloseButton = new UIButton("");
            CloseButton.Texture = UIIcons.CloseButton.Default;
            CloseButton.TextureMode = UITextureMode.DistanceField;
            CloseButton.Anchor = UIAnchor.Top | UIAnchor.Right;
            CloseButton.SetDesignSize(14, 14);
            CloseButton.SetDesignPosition(DesignSize.X - 18, 4);
            CloseButton.ClickAnimColour.OffColour = new ColourF(1, 1, 1, 0.5f);
            CloseButton.ClickAnimColour.OnColour = new ColourF(1, 1, 1, 0.7f);
            CloseButton.HoverAnimColour.OnColour = new ColourF(0, 0, 0, 0.3f);
            CloseButton.FocusAnimColour.OnColour = new ColourF(0, 0, 0, 0.1f);
            TitleBar.Add(CloseButton);
            return CloseButton;
        }


        public UIControl AddFieldLine(string title, params UIControl[] controls)
        {
            //helper function to create a flowbox with fields
            var line = new UIControl();
            line.SetDesignSize(DesignSize.X, FieldLineHeight);
            AddFlow(line);
            if (!string.IsNullOrEmpty(title))
            {
                var name = new UIText(title, true);
                name.SetDesignPosition(0, 1);
                line.Add(name);
            }
            line.Add(controls);
            return line;
        }
        public UIControl AddFieldLine(UIFlowbox groupBox, string title, params UIControl[] controls)
        {
            //helper function to create a flowbox with fields, as a child of a group box
            var line = new UIControl();
            line.SetDesignSize(groupBox.DesignSize.X, FieldLineHeight);
            groupBox.AddFlow(line);
            if (!string.IsNullOrEmpty(title))
            {
                var name = new UIText(title, true);
                name.SetDesignPosition(0, 1);
                line.Add(name);
            }
            line.Add(controls);
            return line;
        }


        public UIFlowbox CreateGroupBox(string title)
        {
            var box = new UIFlowbox();
            box.SetDesignSize(230, 20);
            box.Anchor = UIAnchor.Left | UIAnchor.Right;
            box.DrawBacking = true;
            box.BackColour = new ColourF(0, 0, 0, 0.2f);
            box.FlowDirection = UIFlowDirection.TopToBottom;
            box.FlowSpacing = new Vector2(5, 2);
            if (!string.IsNullOrEmpty(title))
            {
                var t = new UIText(title, true);
                box.AddFlow(t);
            }
            return box;
        }
        public UIButton CreateButton(string text, float x, float width)
        {
            var b = new UIButton(text);
            b.SetDesignSize(width, 20);
            b.SetDesignPosition(x, 0);
            return b;
        }
        public UINumEdit CreateNumEdit(UINumEditStyle style = UINumEditStyle.Slider, int decimalPlaces = 2, float x = 110, float width = 133)
        {
            var ne = new UINumEdit(style, decimalPlaces);
            ne.Anchor = UIAnchor.Left | UIAnchor.Right;
            ne.SetDesignSize(width, 20);
            ne.SetDesignPosition(x, 0);
            return ne;
        }
        public UIChoicebox CreateChoicebox(float width = 133, params string[] items)
        {
            var cb = new UIChoicebox();
            cb.Anchor = UIAnchor.Left | UIAnchor.Right;
            cb.SetDesignSize(width, 20);
            cb.SetDesignPosition(110, 0);
            cb.AddItems(items);
            return cb;
        }
        public UIChoicebox CreateChoicebox(params string[] items)
        {
            var cb = new UIChoicebox();
            cb.Anchor = UIAnchor.Left | UIAnchor.Right;
            cb.SetDesignSize(133, 20);
            cb.SetDesignPosition(110, 0);
            cb.AddItems(items);
            return cb;
        }
        public UIDropdown CreateDropdown(bool typable, params string[] items)
        {
            var dd = new UIDropdown(typable);
            dd.Anchor = UIAnchor.Left | UIAnchor.Right;
            dd.SetDesignSize(133, 20);
            dd.SetDesignPosition(110, 0);
            dd.AddItems(items);
            return dd;
        }
        public UICheckbox CreateCheckbox(string text = "Enabled")
        {
            var cb = new UICheckbox(text);
            cb.SetDesignPosition(110, 2);
            return cb;
        }


        public void SetTitleText(string title)
        {
            TitleText = title;
            TitleBar.SetText(title);
        }

        private void TitleBar_OnClick(UIControl control, int button)
        {
            if (ExpandAnim == null) return;
            Expand = !Expand;
            Panel.SaveExpandStates();
        }
        private void SetChildrenVisible(bool visible)
        {
            if (Children != null)//try improve performance by not rendering collapsed panels' contents
            {
                foreach (var c in Children)
                {
                    if (c == TitleBar) continue;
                    c.Visible = visible;
                }
            }
            ChildrenVisible = visible;
        }

        public class ExpanderAnim : UIAnim
        {
            public EditorSubPanel SubPanel;
            public float RotValue;

            public ExpanderAnim(EditorSubPanel subpanel, float speed = 10) : base(subpanel, speed)
            {
                SubPanel = subpanel;
                Value = 1;
                RotValue = 1;
            }

            public override void Update()
            {
                UpdateValue(SubPanel.Expand);

                var collapsedHeight = SubPanel.TitleHeight;
                var expandedHeight = SubPanel.DesignSize.Y;
                var targetHeight = collapsedHeight + ((expandedHeight - collapsedHeight) * Value);
                if (SubPanel.UseRounding)
                {
                    targetHeight = MathF.Round(targetHeight);
                }
                if (SubPanel.Size.Y != targetHeight)
                {
                    SubPanel.Size.Y = targetHeight;
                    SubPanel.Panel.Flowbox.DoFlowLayout();
                    SubPanel.Panel.Scrollbox.ResizeForChildren();
                }
                if ((Value <= 0) && (SubPanel.ChildrenVisible == true))
                {
                    SubPanel.SetChildrenVisible(false);
                }
                if ((Value > 0) && (SubPanel.ChildrenVisible == false))
                {
                    SubPanel.SetChildrenVisible(true);
                }
                if (Value != RotValue)
                {
                    RotValue = Value;
                    SubPanel.ExpandArrow.SetRotationDeg((1 - Value) * -90, new Vector2(7, 8));                    
                }
            }
        }
    }

    public class EditorSettingsPanel : EditorPanel
    {
        public EditorSettingsMainSubPanel MainSubPanel;
        public EditorSettingsSimulationSubPanel SimulationSubPanel;
        public EditorSettingsRenderSubPanel RenderSubPanel;
        public EditorSettingsWorldSubPanel WorldSubPanel;
        public static Setting SettingsExpandStates = Settings.Register("Editor.SettingsExpandStates", SettingType.String, "");
        public static Setting SettingsWidthState = Settings.Register("Editor.SettingsPanelWidth", SettingType.Float, 250.0f);

        public EditorSettingsPanel(EditorUI owner) : base(owner)
        {
            Visible = false;
            DrawBacking = true;
            BackColour = new ColourF(0, 0, 0, 0.2f);
            GradColourX = new ColourF(0, 0, 0, 0.4f);

            AddScrollbox();
            AddCloseButton();
            CloseButton.OnClick += CloseButton_OnClick;


            MainSubPanel = new EditorSettingsMainSubPanel(this);
            AddSubPanel(MainSubPanel);

            SimulationSubPanel = new EditorSettingsSimulationSubPanel(this);
            AddSubPanel(SimulationSubPanel);

            RenderSubPanel = new EditorSettingsRenderSubPanel(this);
            AddSubPanel(RenderSubPanel);

            WorldSubPanel = new EditorSettingsWorldSubPanel(this);
            AddSubPanel(WorldSubPanel);

            LoadWidthState(SettingsWidthState);
            LoadExpandStates(SettingsExpandStates);
        }

        private void CloseButton_OnClick(UIControl control, int button)
        {
            Owner.SettingsPanelVisible = false;
        }

        public void EditorUpdate(EditorScene editor)
        {
            WorldSubPanel.EditorUpdate(editor);
        }
    }
    public class EditorSettingsMainSubPanel : EditorSubPanel
    {
        public UINumEdit HelpersOpacityNumEdit;
        public UIChoicebox SelectionOutlineChoice;
        public UIButton SelectionOutlineColourButton;
        public UIChoicebox HoverOutlineChoice;
        public UIButton HoverOutlineColourButton;
        public UIChoicebox HoverNamesChoice;
        public UINumEdit SnapAngleNumEdit;

        public EditorSettingsMainSubPanel(EditorPanel panel) : base(panel, "EditorSettings", "Editor Settings")
        {
            HelpersOpacityNumEdit = CreateNumEdit();
            HelpersOpacityNumEdit.SliderMin = 0;
            HelpersOpacityNumEdit.SliderMax = 1;
            HelpersOpacityNumEdit.SetValue(EditorScene.HelperOverlayAlphaSetting.GetFloat());
            HelpersOpacityNumEdit.OnValueChanged += HelpersOpacityNumEdit_OnValueChanged;
            AddFieldLine("Helpers Opacity", HelpersOpacityNumEdit);

            SelectionOutlineChoice = CreateChoicebox(107, "None", "Shape", "Box", "Sphere");
            SelectionOutlineChoice.SelectItem(EditorScene.SelectionOutlineTypeSetting.GetString());
            SelectionOutlineChoice.OnSelectedItemChanged += SelectionOutlineChoice_OnSelectedItemChanged;
            SelectionOutlineColourButton = CreateButton("", 223, 20);
            SelectionOutlineColourButton.Anchor = UIAnchor.Right;
            SelectionOutlineColourButton.SetButtonColour((ColourF)EditorScene.SelectionOutlineColourSetting.GetVector4());
            SelectionOutlineColourButton.OnClick += SelectionOutlineColourButton_OnClick;
            AddFieldLine("Selection Outline", SelectionOutlineChoice, SelectionOutlineColourButton);

            HoverOutlineChoice = CreateChoicebox(107, "None", "Shape", "Box", "Sphere");
            HoverOutlineChoice.SelectItem(EditorScene.HoverOutlineTypeSetting.GetString());
            HoverOutlineChoice.OnSelectedItemChanged += HoverOutlineChoice_OnSelectedItemChanged;
            HoverOutlineColourButton = CreateButton("", 223, 20);
            HoverOutlineColourButton.Anchor = UIAnchor.Right;
            HoverOutlineColourButton.SetButtonColour((ColourF)EditorScene.HoverOutlineColourSetting.GetVector4());
            HoverOutlineColourButton.OnClick += HoverOutlineColourButton_OnClick;
            AddFieldLine("Hovered Outline", HoverOutlineChoice, HoverOutlineColourButton);

            var sv = EditorScene.HoverNameLabelSetting.GetString();
            HoverNamesChoice = CreateChoicebox("None", "Above", "Below");
            HoverNamesChoice.SelectItem(string.IsNullOrEmpty(sv) ? "None" : sv);
            HoverNamesChoice.OnSelectedItemChanged += HoverNamesChoice_OnSelectedItemChanged;
            AddFieldLine("Hovered Names", HoverNamesChoice);

            //var dd3 = CreateDropdown("None", "(TODO!)");
            //dd3.SelectItem("None");
            //EditorSettingsBox.AddFieldLine("Selection Names", dd3);

            //var dd6 = CreateDropdown("None", "(TODO!)");
            //dd6.SelectItem("None");
            //EditorSettingsBox.AddFieldLine("Wireframe", dd6);

            SnapAngleNumEdit = CreateNumEdit(UINumEditStyle.Buttons, 1);
            SnapAngleNumEdit.SetValue(EditorScene.RotationSnappingSetting.GetFloat());
            SnapAngleNumEdit.OnValueChanged += SnapAngleNumEdit_OnValueChanged;
            AddFieldLine("Snap Angle (deg)", SnapAngleNumEdit);
        }

        private void HelpersOpacityNumEdit_OnValueChanged(UIControl control)
        {
            Editor.SetHelperOverlayAlpha((float)HelpersOpacityNumEdit.Value);
        }
        private void SelectionOutlineChoice_OnSelectedItemChanged(UIControl control)
        {
            Editor.SetSelectionOutlineType(SelectionOutlineChoice.SelectedText);
        }
        private void SelectionOutlineColourButton_OnClick(UIControl control, int button)
        {
            Editor.SetSelectionOutlineColour();
        }
        private void HoverOutlineChoice_OnSelectedItemChanged(UIControl control)
        {
            Editor.SetHoverOutlineType(HoverOutlineChoice.SelectedText);
        }
        private void HoverOutlineColourButton_OnClick(UIControl control, int button)
        {
            Editor.SetHoverOutlineColour();
        }
        private void HoverNamesChoice_OnSelectedItemChanged(UIControl control)
        {
            var str = HoverNamesChoice.SelectedText;
            if (str == "None") str = "";
            EditorScene.HoverNameLabelSetting.Set(str);
        }
        private void SnapAngleNumEdit_OnValueChanged(UIControl control)
        {
            Editor.SetRotationSnappingDeg((float)SnapAngleNumEdit.Value);
        }
    }
    public class EditorSettingsSimulationSubPanel : EditorSubPanel
    {
        public UIDropdown SpeedMultiplierDropdown;
        public UICheckbox GravityCheckbox;
        public UICheckbox WindCheckbox;

        public EditorSettingsSimulationSubPanel(EditorPanel panel) : base(panel, "SimSettings", "Simulation Settings")
        {
            SpeedMultiplierDropdown = CreateDropdown(true, "0.1", "0.25", "0.5", "0.75", "1", "1.5", "2");
            SpeedMultiplierDropdown.Textbox.NumbersOnly = true;
            SpeedMultiplierDropdown.SelectItem(FloatUtil.ToString(Physics.LevelPhysics.TimeWarp.GetFloat()));
            SpeedMultiplierDropdown.OnSelectedItemChanged += SpeedMultiplierDropdown_OnSelectedItemChanged;
            AddFieldLine("Speed Multiplier", SpeedMultiplierDropdown);

            GravityCheckbox = CreateCheckbox();
            GravityCheckbox.Checked = Physics.LevelPhysics.Gravity.GetBool();
            GravityCheckbox.OnClick += GravityCheckbox_OnClick;
            AddFieldLine("Gravity", GravityCheckbox);

            WindCheckbox = CreateCheckbox();
            WindCheckbox.Checked = Engine.Weather.WindEnabledSetting.GetBool();
            WindCheckbox.OnClick += WindCheckbox_OnClick;
            AddFieldLine("Wind", WindCheckbox);
        }

        private void SpeedMultiplierDropdown_OnSelectedItemChanged(UIControl control)
        {
            if (FloatUtil.TryParse(SpeedMultiplierDropdown.SelectedText, out var val))
            {
                Physics.LevelPhysics.TimeWarp.Set(val);
            }
        }
        private void GravityCheckbox_OnClick(UIControl control, int button)
        {
            Physics.LevelPhysics.Gravity.Set(GravityCheckbox.Checked);
        }
        private void WindCheckbox_OnClick(UIControl control, int button)
        {
            Engine.Weather.WindEnabledSetting.Set(WindCheckbox.Checked);
        }
    }
    public class EditorSettingsRenderSubPanel : EditorSubPanel
    {
        public UIChoicebox DebugRenderChoice;

        public EditorSettingsRenderSubPanel(EditorPanel panel) : base(panel, "RenderSettings", "Render Settings")
        {
            var sv = Rendering.DeferredScene.DebugOutput.GetString();
            DebugRenderChoice = CreateChoicebox(Rendering.DeferredScene.DebugOutputOptions);
            DebugRenderChoice.SelectItem(string.IsNullOrEmpty(sv) ? "None" : sv);
            DebugRenderChoice.OnSelectedItemChanged += DebugRenderChoice_OnSelectedItemChanged;
            AddFieldLine("Debug Render", DebugRenderChoice);

        }

        private void DebugRenderChoice_OnSelectedItemChanged(UIControl control)
        {
            var str = DebugRenderChoice.SelectedText;
            if (str == "None") str = "";
            Rendering.DeferredScene.DebugOutput.Set(str);
        }
    }
    public class EditorSettingsWorldSubPanel : EditorSubPanel
    {
        public EditorFieldListControl FieldList;

        public Level CurrentLevel;
        public bool ReloadFlag;

        public EditorSettingsWorldSubPanel(EditorPanel panel) : base(panel, "WorldSettings", "World Settings")
        {

            FieldList = new EditorFieldListControl();
            AddFlow(FieldList);

            Visible = false;

            Commands.Register("EditorUI.ReloadWorldSettings", "Refresh World Settings UI", () => { ReloadFlag = true; });
        }

        public void EditorUpdate(EditorScene editor)
        {
            if ((CurrentLevel != editor.CurrentLevel) || ReloadFlag)
            {
                CurrentLevel = editor.CurrentLevel;
                FieldList.SetObject(CurrentLevel, true);
                Visible = (CurrentLevel != null) && (FieldList.FieldsLookup.Count > 0);
                Panel.Flowbox.DoFlowLayout();
                Panel.Scrollbox.ResizeForChildren();
                ReloadFlag = false;
            }
        }

    }


    public class EditorMainPanel : EditorPanel
    {
        public EditorMainCreateSubPanel CreateSubPanel;
        public EditorMainDeleteSubPanel DeleteSubPanel;
        public EditorMainSelectionSubPanel SelectionSubPanel;
        public EditorMainTransformSubPanel TransformSubPanel;
        public EditorMainPropertiesSubPanel PropertiesSubPanel;
        public static Setting MainExpandStates = Settings.Register("Editor.MainExpandStates", SettingType.String, "");
        public static Setting MainWidthState = Settings.Register("Editor.MainPanelWidth", SettingType.Float, 250.0f);

        public EditorMainPanel(EditorUI owner) : base(owner)
        {
            CanFocus = false;
            CanDrag = false;

            AddScrollbox();
            Scrollbox.CanFocus = false;

            CreateSubPanel = new EditorMainCreateSubPanel(this);
            CreateSubPanel.Visible = false;
            AddSubPanel(CreateSubPanel);

            DeleteSubPanel = new EditorMainDeleteSubPanel(this);
            DeleteSubPanel.Visible = false;
            AddSubPanel(DeleteSubPanel);

            SelectionSubPanel = new EditorMainSelectionSubPanel(this);
            SelectionSubPanel.Visible = false;
            AddSubPanel(SelectionSubPanel);

            TransformSubPanel = new EditorMainTransformSubPanel(this);
            TransformSubPanel.Visible = false;
            AddSubPanel(TransformSubPanel);

            PropertiesSubPanel = new EditorMainPropertiesSubPanel(this);
            PropertiesSubPanel.Visible = false;
            AddSubPanel(PropertiesSubPanel);

            LoadWidthState(MainWidthState);
            LoadExpandStates(MainExpandStates);
        }

        public void EditorUpdate(EditorScene editor)
        {
            //TransformSubPanel.EditorUpdate(editor);
        }

    }
    public class EditorMainCreateSubPanel : EditorSubPanel
    {
        public UIDropdown ContDropdown;
        public UIDropdown TypeDropdown;
        public UITextEdit AssetTextbox;
        public UIButton AddButton;//CreateButton already taken
        public BaseObject Container;//container to create things in
        public Asset SelectedAsset;//asset selected by asset browser

        public EditorMainCreateSubPanel(EditorPanel panel) : base(panel, "Create", "Create Objects")
        {
            //TODO: preview placement? use collisions/snapping? builder system? temp entity
            //TODO: create button hotkey?

            AddCloseButton();
            CloseButton.OnClick += CloseButton_OnClick;

            ContDropdown = CreateDropdown(false, new[] { "" });
            ContDropdown.SetDesignSize(183, 20);
            ContDropdown.SetDesignPosition(60, 0);
            AddFieldLine("Create in", ContDropdown);

            TypeDropdown = CreateDropdown(false, new[] { "" });
            TypeDropdown.SetDesignSize(183, 20);
            TypeDropdown.SetDesignPosition(60, 0);
            AddFieldLine("Type", TypeDropdown);

            AssetTextbox = new UITextEdit();
            AssetTextbox.Anchor = UIAnchor.Left | UIAnchor.Right;
            AssetTextbox.SetDesignSize(183, 20);
            AssetTextbox.SetDesignPosition(60, 0);
            AddFieldLine("Asset", AssetTextbox);

            AddButton = new UIButton("Create");
            AddButton.SetDesignPosition(60, 0);
            AddButton.OnClick += AddButton_OnClick;
            var line = AddFieldLine(null, AddButton);
            line.SetDesignSize(DesignSize.X, AddButton.DesignSize.Y);
            DoFlowLayout();

            Editor.GameChanged += Editor_GameChanged;
            Editor.SelectionChanged += Editor_SelectionChanged;
            Editor.ProjectMan.OnSelectionUIChanged += ProjectMan_OnSelectionUIChanged;
            Editor.ProjectMan.OnProjectUnloaded += ProjectMan_OnProjectUnloaded;
            Editor.ProjectMan.OnItemRemoved += ProjectMan_OnItemRemoved;
            Editor.BuildSystem.AssetBrowser.OnSelectedItemChanged += AssetBrowser_OnSelectedItemChanged;
        }

        private void CloseButton_OnClick(UIControl control, int button)
        {
            Owner.CreatePanelVisible = false;
        }

        private void SetContainer(BaseObject container)
        {
            if (container is StreamingLevelBase)
            {
                container = null;//don't try add things to streaming levels
            }

            Container = container;
            ContDropdown.ClearItems();
            TypeDropdown.ClearItems();
            AddButton.Visible = (container != null);
            if (container == null)
            {
                ContDropdown.SelectItem("");
                return;
            }

            ContDropdown.AddItems(container.Name);
            ContDropdown.SelectItem(container.Name);
            var types = container.GetCreateTypes();
            if (types == null) return;

            var mode = Editor.SelectionMode;
            var names = new List<string>();
            foreach(var type in types)
            {
                if (type.Mode != mode) continue;
                names.Add(type.Name);
            }
            if (names.Count > 0)
            {
                TypeDropdown.AddItems(names.ToArray());
                TypeDropdown.SelectItem(names[0]);
            }
        }
        private void SetAsset(Asset asset, string name = null)
        {
            SelectedAsset = asset;
            name = name ?? asset?.Name;
            if (name == null) return;//allow empty string though
            AssetTextbox.SetText(name);
        }

        private void Editor_GameChanged(object sender, EventArgs e)
        {
            SelectedAsset = null;
            SetContainer(Editor.CurrentLevel);
        }
        private void Editor_SelectionChanged(object sender, EventArgs e)
        {
            var items = Editor.CurrentSelection?.Items;
            if (items == null) return;
            foreach (var item in items)
            {
                var obj = Editor.GetSelectionObject(item);
                if (obj == null) continue;
                var cont = obj.GetContainer();
                if (cont == null) continue;
                SetContainer(cont);
                SetAsset(null, (obj as Entity).GetAssetName());
                break;
            }
        }
        private void ProjectMan_OnSelectionUIChanged(ProjectItem[] selection)
        {
            if (selection == null) return;
            if (selection.Length <= 0) return;
            var item = selection[0];
            if (item == null) return;
            var cont = item.EditorObject;
            if (cont == null) return;
            var types = cont.GetCreateTypes();//TODO: maybe use a flag for this instead
            if (types == null) return;
            Canvas?.Invoke(() => { SetContainer(cont); });
        }
        private void ProjectMan_OnProjectUnloaded(Project project)
        {
            Canvas?.Invoke(() => { SetContainer(null); });
        }
        private void ProjectMan_OnItemRemoved(ProjectItem item)
        {
            var obj = item.EditorObject;
            if (obj != Container) return;
            Canvas?.Invoke(() => { SetContainer(null); });
        }
        private void AssetBrowser_OnSelectedItemChanged(UIControl control)
        {
            SetAsset(Editor.BuildSystem.AssetBrowser.SelectedItem?.Asset);
        }

        private void AddButton_OnClick(UIControl control, int button)
        {
            var contstr = ContDropdown.SelectedText;
            var typestr = TypeDropdown.SelectedText;
            var assetstr = AssetTextbox.Text;

            if (Container == null) return;
            var types = Container.GetCreateTypes();
            var type = types.Where(t => t.Name == typestr).FirstOrDefault();
            if (type.Name != typestr) return;


            GetSpawnTransform(out var pos, out var ori, out var sca);

            var args = new BaseCreateArgs();
            args.Type = type;
            args.Asset = assetstr;
            args.Position = pos;
            args.Rotation = ori;
            args.Scale = sca;

            Editor.CreateObject(Container, args);

        }

        private void GetSpawnTransform(out Vector3 pos, out Quaternion ori, out Vector3 sca)
        {
            var player = Editor.CurrentPlayer;
            if (player == null)
            {
                pos = Vector3.Zero;
                ori = Quaternion.Identity;
                sca = Vector3.One;
                return;
            }
            var spawnDistFactor = 2.5f;//TODO: settingify this
            var sphRad = (SelectedAsset?.Piece?.BoundingSphere.Radius ?? 1.75f);
            var pp = player.Position;
            var vd = player.Camera.ViewDirection;
            pos = pp + vd * (sphRad * spawnDistFactor);
            ori = Quaternion.Identity;//TODO: rotate with character and controls
            sca = Vector3.One;//TODO: control scaling
        }

    }
    public class EditorMainDeleteSubPanel : EditorSubPanel
    {
        public UIText ItemsLabel;
        public UIText FilesLabel;
        public UIButton DeleteButton;


        public EditorMainDeleteSubPanel(EditorPanel panel) : base(panel, "Delete", "Delete Objects")
        {
            AddCloseButton();
            CloseButton.OnClick += CloseButton_OnClick;

            ItemsLabel = new UIText("(Nothing selected)");
            ItemsLabel.SetDesignSize(240, 20);
            ItemsLabel.Anchor = UIAnchor.Left | UIAnchor.Right;
            ItemsLabel.TextAutoEllipsis = true;
            AddFieldLine(null, ItemsLabel);

            FilesLabel = new UIText("");
            FilesLabel.SetDesignSize(240, 20);
            FilesLabel.Anchor = UIAnchor.Left | UIAnchor.Right;
            FilesLabel.TextAutoEllipsis = true;
            AddFieldLine(null, FilesLabel);

            DeleteButton = new UIButton("Delete");
            DeleteButton.SetDesignPosition(60, 0);
            DeleteButton.OnClick += DeleteButton_OnClick;
            var line = AddFieldLine(null, DeleteButton);
            line.SetDesignSize(DesignSize.X, DeleteButton.DesignSize.Y);
            DoFlowLayout();


            Editor.SelectionChanged += Editor_SelectionChanged;
            Editor.ProjectMan.OnSelectionChanged += ProjectMan_OnSelectionChanged;
        }

        private void CloseButton_OnClick(UIControl control, int button)
        {
            Owner.DeletePanelVisible = false;
        }

        private void Editor_SelectionChanged(object sender, EventArgs e)
        {
            var selection = Editor.CurrentSelection;
            var candel = CanDelete();
            var txt = candel ? "Delete: " + (selection?.Title ?? "(Nothing selected)") : "Cannot delete:";
            ItemsLabel.SetText(txt);
            DeleteButton.Visible = candel;
            if ((selection.Items == null) || (selection.Items.Length == 0))
            {
                FilesLabel.SetText("");//ProjectMan.OnSelectionChanged won't be raised in this case
                DeleteButton.Visible = false;
            }
        }

        private void ProjectMan_OnSelectionChanged(ProjectItem[] selection)
        {
            var txt = "";
            if ((selection?.Length > 0) && (selection[0] != null))
            {
                txt = "from: " + ((selection.Length == 1) ? selection[0].Name : $"{selection.Length} files");
            }
            var pdr = PreventDeleteReason();
            if (!string.IsNullOrEmpty(pdr))
            {
                txt = pdr;
            }
            FilesLabel.SetText(txt);
        }

        private void DeleteButton_OnClick(UIControl control, int button)
        {
            if (CanDelete() == false) return;
            Editor.DeleteSelection();
        }


        private bool CanDelete()
        {
            if (PreventDeleteReason() != null) return false;
            return true;
        }
        private string PreventDeleteReason()
        {
            var items = Editor.CurrentSelection.Items;
            if (items != null)
            {
                for (int i = 0; i < items.Length; i++)
                {
                    var item = items[i];
                    if (item.InstanceID >= 0) return "Selection is an instance. TODO!";
                    var ent = item.Entity;
                    if (ent == null) continue;
                    if (ent.ParentIndex >= 0) return "Entity is LOD linked. TODO!";
                    if (ent.LodLevel != 0) return "Entity is LOD linked. TODO!";
                    if (ent.Level == null) return "Entity not yet deletable. TODO!";
                }
            }
            return null;
        }

    }
    public class EditorMainSelectionSubPanel : EditorSubPanel
    {

        public EditorMainSelectionSubPanel(EditorPanel panel) : base(panel, "SelectionTools", "Tools")
        {

            //TODO: create quick tools
            //Common:
            // - toggle visibility
            // - goto button
            // - edit pivot?
            //Single selection:
            // - Owner (level/piece/etc?) -> select button
            // - LOD parent (entity)  -> select button
            // - LOD children?  -> select all button?
            // - Piece structure/hierarchy? -> edit XML?
            //Multi selection:
            // - list objects -> toggle/goto/select buttons?
            // - select from list? edit individual transform/properties?

            Editor.SelectionChanged += Editor_SelectionChanged;
        }

        private void Editor_SelectionChanged(object sender, EventArgs e)
        {
            //var selection = Editor.CurrentSelection;
            //var hassel = (selection?.Items?.Length > 0);
            //SetTitleText(selection?.Title ?? "(No selection)");
            //Visible = hassel;
        }

    }
    public class EditorMainTransformSubPanel : EditorSubPanel
    {
        public UINumEdit PositionXNumEdit;
        public UINumEdit PositionYNumEdit;
        public UINumEdit PositionZNumEdit;
        public UINumEdit RotationXNumEdit;
        public UINumEdit RotationYNumEdit;
        public UINumEdit RotationZNumEdit;
        public UINumEdit RotationWNumEdit;
        public UIChoicebox RotationModeDropdown;
        public UINumEdit ScaleXNumEdit;
        public UINumEdit ScaleYNumEdit;
        public UINumEdit ScaleZNumEdit;
        public Vector3 CurrentPosition;
        public Vector4 CurrentRotation;
        public Vector3 CurrentScale;

        public EditorMainTransformSubPanel(EditorPanel panel) : base(panel, "SelectionTransform", "Edit Transform")
        {
            FlowSpacing = new Vector2(5);

            var pg = CreateGroupBox("Position");
            PositionXNumEdit = CreateNumEdit(UINumEditStyle.Buttons, 3, 20, 120);
            PositionYNumEdit = CreateNumEdit(UINumEditStyle.Buttons, 3, 20, 120);
            PositionZNumEdit = CreateNumEdit(UINumEditStyle.Buttons, 3, 20, 120);
            AddFieldLine(pg, "X", PositionXNumEdit);
            AddFieldLine(pg, "Y", PositionYNumEdit);
            AddFieldLine(pg, "Z", PositionZNumEdit);
            var rg = CreateGroupBox("Rotation");
            RotationXNumEdit = CreateNumEdit(UINumEditStyle.Buttons, 3, 20, 120);
            RotationYNumEdit = CreateNumEdit(UINumEditStyle.Buttons, 3, 20, 120);
            RotationZNumEdit = CreateNumEdit(UINumEditStyle.Buttons, 3, 20, 120);
            RotationWNumEdit = CreateNumEdit(UINumEditStyle.Buttons, 3, 20, 120);
            AddFieldLine(rg, "X", RotationXNumEdit);
            AddFieldLine(rg, "Y", RotationYNumEdit);
            AddFieldLine(rg, "Z", RotationZNumEdit);
            AddFieldLine(rg, "W", RotationWNumEdit);
            var sg = CreateGroupBox("Scale");
            ScaleXNumEdit = CreateNumEdit(UINumEditStyle.Buttons, 3, 20, 120);
            ScaleYNumEdit = CreateNumEdit(UINumEditStyle.Buttons, 3, 20, 120);
            ScaleZNumEdit = CreateNumEdit(UINumEditStyle.Buttons, 3, 20, 120);
            AddFieldLine(sg, "X", ScaleXNumEdit);
            AddFieldLine(sg, "Y", ScaleYNumEdit);
            AddFieldLine(sg, "Z", ScaleZNumEdit);
            AddFlow(pg);
            AddFlow(rg);
            AddFlow(sg);

        }

        private void UpdatePosition(Vector3 pos)
        {
            if (CurrentPosition == pos) return;
            CurrentPosition = pos;
            PositionXNumEdit.SetValue(pos.X, false);
            PositionYNumEdit.SetValue(pos.Y, false);
            PositionZNumEdit.SetValue(pos.Z, false);
        }
        private void UpdateRotation(Quaternion ori)
        {
            var rot = ori.ToVector4();
            if (CurrentRotation == rot) return;
            RotationXNumEdit.SetValue(rot.X, false);
            RotationYNumEdit.SetValue(rot.Y, false);
            RotationZNumEdit.SetValue(rot.Z, false);
            RotationWNumEdit.SetValue(rot.W, false);
        }
        private void UpdateScale(Vector3 sca)
        {
            if (CurrentScale == sca) return;
            ScaleXNumEdit.SetValue(sca.X, false);
            ScaleYNumEdit.SetValue(sca.Y, false);
            ScaleZNumEdit.SetValue(sca.Z, false);
        }

        public void EditorUpdate(EditorScene editor)
        {
            var selection = editor.CurrentSelection;
            UpdatePosition(selection.Position);
            UpdateRotation(selection.Orientation);
            UpdateScale(selection.Scale);
        }

    }
    public class EditorMainPropertiesSubPanel : EditorSubPanel
    {

        public EditorMainPropertiesSubPanel(EditorPanel panel) : base(panel, "SelectionProperties", "Properties")
        {
            //TODO: aggregate properties for multiple selections

        }

    }



    public class EditorFieldListControl : UIFlowbox
    {
        public Dictionary<BaseField, EditorFieldControl> FieldsLookup = new();
        public BaseObject CurrentObject;
        public bool DrawFieldBacking;
        public ColourF FieldBackColour;

        public EditorFieldListControl()
        {
            FlowSpacing = Vector2.Zero;
            SetDesignSize(240, 0);
        }

        public void SetObject(BaseObject obj, bool force = false)
        {
            if ((force == false) && (CurrentObject == obj)) return;
            CurrentObject = obj;
            ClearFields(false);
            var flds = obj?.GetFields();
            if (flds != null)
            {
                foreach (var fld in flds)
                {
                    AddField(fld, obj, false);
                }
            }
            DoFlowLayout();
        }

        public void ClearFields(bool doFlow = true)
        {
            FieldsLookup.Clear();
            ClearChildren();
            if (doFlow) DoFlowLayout();
        }
        public void AddField(BaseField fld, BaseObject obj, bool doFlow = true)
        {
            if (fld == null) return;
            var efc = EditorFieldControl.Create(fld, obj);
            if (efc == null) return;
            efc.DrawBacking = DrawFieldBacking;
            efc.BackColour = FieldBackColour;
            FieldsLookup[fld] = efc;
            Add(efc);
            if (doFlow) DoFlowLayout();
        }

    }
    public class EditorFieldControl : UIFlowbox
    {
        public BaseField Field;
        public BaseObject Object;

        public EditorFieldControl(BaseField fld, BaseObject obj)
        {
            Field = fld;
            Object = obj;

            FlowSpacing = Vector2.Zero;
            SetDesignSize(240, 20);
        }
        public static EditorFieldControl Create(BaseField fld, BaseObject obj)
        {
            switch (fld.Type)
            {
                case BaseFieldType.String: return new EditorFieldControlString(fld, obj);
                case BaseFieldType.Object: return new EditorFieldControlObject(fld, obj);
                case BaseFieldType.ObjectArray: return new EditorFieldControlObjectArray(fld, obj);
                default: return null;// new EditorFieldControl(fld, obj);
            }
        }

        protected void AddTitleTextLine()
        {
            var text = new UIText(Field.Title, true);
            text.SetDesignSize(200, 20);
            AddFlow(text);
        }

    }
    public class EditorFieldControlString : EditorFieldControl
    {
        public UIChoicebox Choicebox;
        public UITextEdit TextEdit;

        public EditorFieldControlString(BaseField fld, BaseObject obj) : base(fld, obj)
        {
            Field.GetOptions(Object, out var options);
            Field.GetValue(Object, out var value);

            var line = new UIControl();
            line.SetDesignSize(240, 20);
            var name = new UIText(Field.Title);
            name.SetDesignSize(106, 18);
            name.SetDesignPosition(2, 1);
            name.Anchor = UIAnchor.LeftFrac | UIAnchor.RightFrac;
            name.TextAutoEllipsis = true;
            line.Add(name);
            AddFlow(line);

            if (options != null)
            {
                Choicebox = new UIChoicebox();
                Choicebox.SetDesignSize(130, 20);
                Choicebox.SetDesignPosition(110, 0);
                Choicebox.AddItems(options);
                Choicebox.SelectItem(value);
                Choicebox.OnSelectedItemChanged += Choicebox_OnSelectedItemChanged;
                Choicebox.Anchor = UIAnchor.LeftFrac | UIAnchor.RightFrac;
                line.Add(Choicebox);
            }
            else
            {
                TextEdit = new UITextEdit();
                TextEdit.SetDesignSize(130, 20);
                TextEdit.SetDesignPosition(110, 0);
                TextEdit.SetText(value?.ToString() ?? "");
                TextEdit.OnTextChanged += TextEdit_OnTextChanged;
                TextEdit.Anchor = UIAnchor.LeftFrac | UIAnchor.RightFrac;
                line.Add(TextEdit);
            }

        }

        private void TextEdit_OnTextChanged(UIControl control)
        {
            Field.SetValue(Object, TextEdit.Text);
        }

        private void Choicebox_OnSelectedItemChanged(UIControl control)
        {
            Field.SetValue(Object, Choicebox.SelectedItem);
        }

    }
    public class EditorFieldControlObject : EditorFieldControl
    {
        public EditorFieldControlObject(BaseField fld, BaseObject obj) : base(fld, obj)
        {
        }
    }
    public class EditorFieldControlObjectArray : EditorFieldControl
    {
        public EditorFieldControlObjectArray(BaseField fld, BaseObject obj) : base(fld, obj)
        {
            FlowSpacing = new Vector2(0, 4);

            Field.GetValue(Object, out var value);
            var arr = value as BaseObject[];
            if (arr == null) return;

            AddTitleTextLine();

            foreach (var o in arr)
            {
                if (o == null) continue;
                Add(new ItemControl(this, o));
            }

            DoFlowLayout();
        }

        public class ItemControl : UIControl
        {
            private EditorFieldControlObjectArray Owner;
            private BaseObject Object;
            private UICheckbox Checkbox;
            private EditorFieldListControl FieldList;

            public ItemControl(EditorFieldControlObjectArray owner, BaseObject obj)
            {
                Owner = owner;
                Object = obj;
                DrawBacking = true;
                BackColour = new ColourF(1, 1, 1, 0.2f);

                SetDesignSize(240, 20);
                
                Checkbox = new UICheckbox(obj.Name ?? "");
                Checkbox.Checked = obj.Enabled;
                Checkbox.OnClick += Checkbox_OnClick;
                Add(Checkbox);

                if (obj.GetFields() != null)
                {
                    FieldList = new EditorFieldListControl();
                    FieldList.FlowSpacing = new Vector2(4);
                    FieldList.DrawFieldBacking = true;
                    FieldList.FieldBackColour = new ColourF(1, 1, 1, 0.1f);
                    FieldList.SetDesignPosition(0, 20);
                    FieldList.SetObject(obj);
                    Add(FieldList);
                    SetDesignSize(240, 20 + FieldList.Size.Y);
                }
            }
            protected override void AnchorChildren()
            {
                base.AnchorChildren();
                if (FieldList != null)
                {
                    var s = FieldList.Size;
                    s.X = Size.X;
                    FieldList.SetSize(s);
                }
            }

            private void Checkbox_OnClick(UIControl control, int button)
            {
                Owner.Field.SetChildEnabled(Owner.Object, Object, Checkbox.Checked);
            }

        }

    }

}
