using CodeX.Core.Engine;
using CodeX.Forms.Controls;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CodeX.Forms.Themes
{
    public class Theme
    {
        public Color Back;
        public Color Fore;
        public Color TextBack;
        public Color WindowBack;
        public Color DisabledBack;
        public Color DisabledFore;
        public Color ButtonBack;
        public Color ButtonBackHovered;
        public Color ButtonBackPressed;
        public Color ButtonBackChecked;
        public Color ButtonBorder;
        public FlatStyle ButtonStyle;
        public bool ButtonUseWindowsStyle;

        public Color StatusText;
        public Color StatusBack;
        public Color StatusGrip;
        public Color StatusGripAccent;
        public Color ToolbarBack;
        public Color ToolbarGrip;
        public Color ToolbarAccent;
        public Color ToolbarShadow;
        public Color ToolbarBorder;
        public Color MenuText;
        public Color MenuTextDisabled;
        public Color MenuTextHovered;
        public Color MenuTextPressed;
        public Color MenuTextChecked;
        public Color MenuTextCheckedHovered;
        public Color MenuBack;
        public Color MenuHovered;
        public Color MenuBorder;
        public Color PopupBack;
        public Color PopupHovered;
        public Color PopupBorder;
        public Color PopupCheckBack;
        public Color PopupCheckHover;
        public Color PopupCheckBorder;

        public ThemeToolStripRenderer ToolStripRenderer;

        public static Setting ThemeSetting = Settings.Register("UI.Theme", SettingType.String, "dark", true);
        private static Dictionary<string, Theme> AllThemes = new Dictionary<string, Theme>();

        static Theme()
        {
            AllThemes["windows"] = new WindowsTheme();
            AllThemes["dark"] = new DarkTheme();
        }

        public static void Apply(Control control)
        {
            //apply current theme from settings to the given control
            var theme = GetTheme();

            control.BackColor = theme.Back;
            //control.ForeColor = theme.Fore;//unfortunately this also changes FCTB fore colour, and other things

            var allcontrols = new List<Control>();
            RecurseControls(control, allcontrols);

            foreach (var c in allcontrols)
            {
                var ct = c.GetType();
                if (c is ThemeControl tc) //set these in the second loop to allow them to override the default theming on children
                { }
                else if (c is ThemePanel tp)
                { }
                else if (c is ThemeListView tlv)
                { }
                else if ((c is CheckedListBox) || (c is ListBox))
                {
                    c.ForeColor = theme.Fore;
                    c.BackColor = theme.TextBack;
                }
                else if ((c is ListView))
                {
                    c.ForeColor = theme.Fore;
                    c.BackColor = theme.WindowBack;
                }
                else if (c is TextBox txtbox)
                {
                    //txtbox.BorderStyle = BorderStyle.Fixed3D;
                    c.ForeColor = txtbox.ReadOnly ? theme.DisabledFore : theme.Fore;
                    c.BackColor = txtbox.ReadOnly ? theme.DisabledBack : txtbox.Multiline ? theme.WindowBack : theme.TextBack;
                }
                else if (c is Button btn)
                {
                    c.ForeColor = theme.Fore;
                    c.BackColor = theme.ButtonBack;
                    btn.FlatAppearance.BorderColor = theme.ButtonBorder;
                    btn.FlatAppearance.CheckedBackColor = theme.ButtonBackChecked;
                    btn.FlatAppearance.MouseDownBackColor = theme.ButtonBackPressed;
                    btn.FlatAppearance.MouseOverBackColor = theme.ButtonBackHovered;
                    btn.FlatStyle = theme.ButtonStyle;
                    btn.UseVisualStyleBackColor = theme.ButtonUseWindowsStyle;
                }
                else if (c is GroupBox)
                {
                    c.ForeColor = theme.Fore;
                    c.BackColor = theme.ButtonBack;
                }
                else if (c is TreeView)
                {
                    c.ForeColor = theme.Fore;
                    c.BackColor = theme.WindowBack;
                    (c as TreeView).LineColor = theme.Fore;
                }
                else if (c is TabControl tabc)
                { //TODO: themes for TabControl?
                    //c.ForeColor = theme.Fore;//this doesn't seem to do anything?
                }
                else if (c is TabPage tabp)
                { //TODO: themes for TabControl?
                    ////tabp.UseVisualStyleBackColor = false;
                }
                else if (c is PropertyGrid pg)
                {
                    //pg.ForeColor = Color.Black;
                    pg.BackColor = theme.Back;
                    pg.HelpForeColor = theme.Fore;
                    pg.HelpBackColor = theme.ButtonBack;
                    pg.HelpBorderColor = theme.ButtonBorder;
                    pg.SelectedItemWithFocusBackColor = theme.TextBack;
                    pg.SelectedItemWithFocusForeColor = theme.Fore;
                    pg.CategoryForeColor = theme.Fore;
                    pg.CategorySplitterColor = theme.ButtonBorder;
                    pg.ViewForeColor = theme.Fore;
                    pg.ViewBackColor = theme.Back;
                    pg.ViewBorderColor = theme.ButtonBorder;
                    pg.DisabledItemForeColor = theme.DisabledFore;
                    pg.LineColor = theme.ButtonBorder;
                    pg.CommandsBackColor = theme.ButtonBack;
                    pg.CommandsForeColor = theme.Fore;
                    pg.CommandsBorderColor = theme.ButtonBorder;
                    //pg.CommandsLinkColor = Color.Red;
                    //pg.CommandsActiveLinkColor = Color.Red;
                    //pg.CommandsDisabledLinkColor = Color.Red;
                }
                else if (c.Parent is PropertyGrid)
                {
                    if (c is ToolStrip pgts)
                    {
                        c.ForeColor = theme.Fore;
                        c.BackColor = theme.Back;
                        pgts.Renderer = theme.ToolStripRenderer;
                    }
                }
                else if (c is ToolStrip ts)
                {
                    c.ForeColor = theme.Fore;
                    c.BackColor = theme.Back;
                    ts.Renderer = theme.ToolStripRenderer;

                    ////not sure what exactly this is supposed to fix, but just incase something needs fixing...
                    //foreach (var item in ts.Items.OfType<ToolStripDropDownItem>())
                    //{
                    //    ItemResetOwnerHack(item);
                    //}
                    foreach (var sbf in ts.Items.OfType<ToolStripSplitButtonFix>())
                    {
                        sbf.CheckedBorderColor = theme.PopupCheckBorder;
                    }
                }
                else if (ct.Name == "FastColoredTextBox")
                { //TODO: themes for FCTB
                    c.ForeColor = SystemColors.ControlText;// theme.Fore;
                    //c.BackColor = theme.WindowBack;
                }
                else
                {
                    c.ForeColor = theme.Fore;
                    c.BackColor = theme.Back;
                }
            }

            foreach (var c in allcontrols)
            {
                if (c is ThemeControl tc)
                {
                    tc.SetTheme(theme);
                }
                else if (c is ThemePanel tp)
                {
                    tp.SetTheme(theme);
                }
                else if (c is ThemeListView tlv)
                {
                    tlv.SetTheme(theme);
                }
            }
            if (control is ThemeControl themeControl)
            {
                themeControl.SetTheme(theme);
            }
        }
        public static Theme GetTheme()
        {
            var name = ThemeSetting.GetString().ToLowerInvariant();
            if (AllThemes.TryGetValue(name, out var theme))
            {
                return theme;
            }
            return AllThemes["windows"];
        }

        private static void RecurseControls(Control c, List<Control> l)
        {
            var ispropgrid = (c is PropertyGrid);
            if (ispropgrid)
            {
                l.Add(c);
            }
            foreach (Control cc in c.Controls)
            {
                if (cc is TabControl) continue;//TODO: themes for TabControl?
                if (cc is ThemeIgnorePanel) continue;
                l.Add(cc);
                if (ispropgrid == false)
                {
                    RecurseControls(cc, l);
                }
            }
        }

        private static void ItemResetOwnerHack(ToolStripDropDownItem item)
        {
            ToolStripItem ownerItem = item.DropDown.OwnerItem;
            item.DropDown.OwnerItem = null;
            item.DropDown.OwnerItem = ownerItem;
            foreach (ToolStripDropDownItem item2 in item.DropDownItems.OfType<ToolStripDropDownItem>())
            {
                ItemResetOwnerHack(item2);
            }
        }

    }
    public class WindowsTheme : Theme
    {
        public WindowsTheme()
        {
            Back = SystemColors.Control;
            Fore = SystemColors.ControlText;
            TextBack = SystemColors.Window;
            WindowBack = SystemColors.Window;
            DisabledBack = SystemColors.Control;
            DisabledFore = SystemColors.ControlText;
            ButtonBack = SystemColors.Control;
            ButtonBackHovered = Color.White;
            ButtonBackPressed = Color.White;
            ButtonBackChecked = Color.White;
            ButtonBorder = Color.White;
            ButtonStyle = FlatStyle.Standard;
            ButtonUseWindowsStyle = true;

            StatusText = SystemColors.ControlText;
            StatusBack = SystemColors.Control;
            StatusGrip = SystemColors.ControlLightLight;
            StatusGripAccent = SystemColors.ControlDark;
            ToolbarBack = SystemColors.Control;
            ToolbarGrip = SystemColors.ControlLightLight;
            ToolbarAccent = SystemColors.ControlLight;
            ToolbarShadow = SystemColors.ControlDark;
            ToolbarBorder = SystemColors.ControlDark;
            MenuText = SystemColors.ControlText;
            MenuTextDisabled = SystemColors.GrayText;
            MenuTextHovered = SystemColors.ControlText;
            MenuTextPressed = SystemColors.ControlText;
            MenuTextChecked = SystemColors.ControlText;
            MenuTextCheckedHovered = SystemColors.ControlText;
            MenuBack = SystemColors.Menu;
            MenuHovered = SystemColors.ControlLightLight;
            MenuBorder = SystemColors.ControlDark;
            PopupBack = SystemColors.ControlLightLight;
            PopupHovered = SystemColors.MenuBar;
            PopupBorder = SystemColors.MenuBar;
            PopupCheckBack = SystemColors.MenuHighlight;
            PopupCheckHover = SystemColors.MenuHighlight;
            PopupCheckBorder = SystemColors.MenuBar;

            //ToolStripRenderer = new ThemeToolStripRenderer(this);
        }
    }
    public class DarkTheme : Theme
    {
        public DarkTheme()
        {
            Back = Color.FromArgb(100, 100, 100);//Color.FromArgb(105, 105, 105); //
            Fore = Color.White;
            TextBack = Color.FromArgb(140, 140, 140); //Color.FromArgb(90, 90, 90);//
            WindowBack = Color.FromArgb(45, 45, 45);
            DisabledBack = Color.FromArgb(125, 125, 125); //Color.FromArgb(105, 105, 105); //
            DisabledFore = Color.FromArgb(180, 180, 180); //Color.FromArgb(200, 200, 200);//
            ButtonBack = Color.FromArgb(130, 130, 130);
            ButtonBackHovered = Color.FromArgb(160, 160, 160);
            ButtonBackPressed = Color.FromArgb(180, 180, 180);
            ButtonBackChecked = Color.FromArgb(190, 190, 190);
            ButtonBorder = Color.FromArgb(70, 70, 70);
            ButtonStyle = FlatStyle.Flat;
            ButtonUseWindowsStyle = false;

            StatusText = Fore;
            StatusBack = Back;
            StatusGrip = Fore;
            StatusGripAccent = Color.FromArgb(40, 40, 40);
            ToolbarBack = Back;
            ToolbarGrip = Fore;
            ToolbarAccent = Color.FromArgb(160, 160, 160);
            ToolbarShadow = Color.FromArgb(40, 40, 40);
            ToolbarBorder = Color.FromArgb(70, 70, 70);
            MenuText = Fore;
            MenuTextDisabled = TextBack; //Color.FromArgb(140, 140, 140);
            MenuTextHovered = Fore;
            MenuTextPressed = Fore;
            MenuTextChecked = Fore;
            MenuTextCheckedHovered = Fore;
            MenuBack = Back;
            MenuHovered = Color.FromArgb(160, 160, 160);
            MenuBorder = ToolbarBorder;
            PopupBack = WindowBack;
            PopupHovered = Back;
            PopupBorder = ToolbarBorder;
            PopupCheckBack = Color.FromArgb(130, 130, 130);
            PopupCheckHover = Back;
            PopupCheckBorder = Color.FromArgb(160, 160, 240);

            ToolStripRenderer = new ThemeToolStripRenderer(this);
        }
    }




    public class ThemeColorTable : ProfessionalColorTable
    {
        private Theme _theme;

        public Color ButtonCheckedHoveredBorder => _theme.PopupCheckBorder;
        public Color ButtonCheckedHoveredBackground => _theme.PopupCheckHover;
        public Color ButtonCheckedBorder => _theme.PopupCheckBorder;
        public override Color ButtonCheckedGradientBegin => _theme.PopupCheckBack;
        public override Color ButtonCheckedGradientMiddle => _theme.PopupCheckBack;
        public override Color ButtonCheckedGradientEnd => _theme.PopupCheckBack;
        public override Color CheckBackground => _theme.PopupCheckBack;
        public override Color CheckPressedBackground => _theme.PopupCheckHover;
        public override Color CheckSelectedBackground => _theme.PopupCheckHover;
        public override Color ButtonPressedBorder => _theme.MenuBorder;
        public override Color ButtonPressedGradientBegin => _theme.PopupBack;
        public override Color ButtonPressedGradientMiddle => _theme.PopupBack;
        public override Color ButtonPressedGradientEnd => _theme.PopupBack;
        public override Color ButtonSelectedBorder => _theme.PopupCheckBorder;
        public override Color ButtonSelectedGradientBegin => _theme.MenuHovered;
        public override Color ButtonSelectedGradientMiddle => _theme.MenuHovered;
        public override Color ButtonSelectedGradientEnd => _theme.MenuHovered;
        public override Color MenuItemPressedGradientBegin => _theme.PopupBack;
        public override Color MenuItemPressedGradientMiddle => _theme.PopupBack;
        public override Color MenuItemPressedGradientEnd => _theme.PopupBack;
        public override Color MenuItemSelected => _theme.PopupHovered;
        public override Color MenuItemSelectedGradientBegin => _theme.MenuHovered;
        public override Color MenuItemSelectedGradientEnd => _theme.MenuHovered;
        public override Color GripDark => _theme.ToolbarGrip;
        public override Color GripLight => _theme.ToolbarGrip;
        public override Color ImageMarginGradientBegin => _theme.MenuBack;
        public override Color ImageMarginGradientMiddle => _theme.MenuBack;
        public override Color ImageMarginGradientEnd => _theme.MenuBack;
        public override Color MenuStripGradientBegin => _theme.MenuBack;
        public override Color MenuStripGradientEnd => _theme.MenuBack;
        public override Color MenuItemBorder => _theme.MenuBorder;
        public override Color MenuBorder => _theme.MenuBorder;
        public override Color SeparatorDark => _theme.ToolbarShadow;
        public override Color SeparatorLight => _theme.ToolbarAccent;
        public override Color StatusStripGradientBegin => _theme.StatusBack;
        public override Color StatusStripGradientEnd => _theme.StatusBack;
        public override Color ToolStripBorder => _theme.ToolbarBorder;
        public override Color ToolStripDropDownBackground => _theme.PopupBack;
        public override Color ToolStripGradientBegin => _theme.ToolbarBack;
        public override Color ToolStripGradientMiddle => _theme.ToolbarBack;
        public override Color ToolStripGradientEnd => _theme.ToolbarBack;
        public override Color OverflowButtonGradientBegin => _theme.ToolbarBack;
        public override Color OverflowButtonGradientMiddle => _theme.ToolbarBack;
        public override Color OverflowButtonGradientEnd => _theme.ToolbarBack;

        public ThemeColorTable(Theme theme)
        {
            _theme = theme;
            UseSystemColors = (theme is WindowsTheme);
        }
    }


}
