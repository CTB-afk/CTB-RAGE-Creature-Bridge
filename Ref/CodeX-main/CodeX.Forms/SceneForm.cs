using CodeX.Core;
using CodeX.Core.Editor;
using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Rendering;
using CodeX.Core.Rendering.DirectX;
using CodeX.Core.Utilities;
using CodeX.Forms.Docking;
using CodeX.Forms.Panels;
using CodeX.Forms.Themes;
using CodeX.Forms.Toolbars;
using CodeX.Forms.Utilities;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CodeX.Forms
{
    public partial class SceneForm : Form, DXForm
    {
        public CodeXCore Core;

        public InputManager Input;
        public bool HideCursor = false;
        public bool HideCursorResized = false;
        public Point HideCursorPos;

        public MainToolbar MainToolbar;
        public DockExtender DockExtender;
        public DockWindow InfoDockWindow;
        public InfoPanel InfoPanel;
        public DockWindow ProjectDockWindow;
        public ProjectPanel ProjectPanel;

        public ExportForm ExportWindow;

        public EditorScene Editor;

        public static Setting ToolbarVisibleSetting = Settings.Register("SceneForm.ToolbarVisible", SettingType.Bool, false);
        public static Setting ProjectVisibleSetting = Settings.Register("SceneForm.ProjectVisible", SettingType.Bool, false);
        public static Setting StatusVisibleSetting = Settings.Register("SceneForm.StatusVisible", SettingType.Bool, true);
        public static Setting InfoVisibleSetting = Settings.Register("SceneForm.InfoVisible", SettingType.Bool, false);
        public static Setting ClientSizeSetting = Settings.Register("SceneForm.ClientSize", SettingType.Vector2, new Vector2(1008, 729));
        public static Setting LocationSetting = Settings.Register("SceneForm.Location", SettingType.Vector2, new Vector2(0, 0));
        public static Setting MaximisedSetting = Settings.Register("SceneForm.Maximised", SettingType.Bool, false);
        public static Setting FormBorderSetting = Settings.Register("SceneForm.FormBorder", SettingType.String, "Sizable");
        public virtual bool UseFormBorderSetting => true;
        public virtual bool UseMaximisedSetting => true;
        public virtual bool UseLocationSetting => true;
        public virtual bool UseSizeSetting => true;
        public virtual bool UseMainMenu => true;
        public virtual bool UseLoadingScene => true;
        public virtual bool UseProjectPanel => true;


        public SceneForm()
        {
            InitializeComponent();

            Theme.Apply(this);

            if (DesignMode) return;

            Core = new CodeXCore(this);
            ConsolePanel.Init(Core);

            Editor = Core.SceneMan.EditorScene as EditorScene;
            Editor.SelectionChanged += Editor_SelectionChanged;

            Input = Core.InputMan;
            Input.OnButtonPressed += Input_OnButtonPressed;

            InitColourPicker();


            SuspendLayout();

            //setting RowMargin on the ToolStripPanels is necessary because for some reason it starts with 3px padding, and can't set it in the designer.
            MainContainer.TopToolStripPanel.RowMargin = new Padding(0);
            MainContainer.BottomToolStripPanel.RowMargin = new Padding(0);
            MainContainer.RightToolStripPanel.RowMargin = new Padding(0);
            MainContainer.LeftToolStripPanel.RowMargin = new Padding(0);

            MainToolbar = new MainToolbar(this);
            MainContainer.TopToolStripPanel.Controls.Clear();
            MainContainer.TopToolStripPanel.Controls.Add(MainToolbar.GetToolStrip());


            DockExtender = new DockExtender(MainContainer.ContentPanel);

            InfoPanel = new InfoPanel();
            InfoDockWindow = CreateDockWindow("Info", "Information", DockStyle.Right, InfoPanel);
            InfoDockWindow.DockVisibleChanged += InfoPanelDockWindow_DockVisibleChanged;

            if (UseProjectPanel)
            {
                ProjectPanel = new ProjectPanel(this);
                ProjectDockWindow = CreateDockWindow("Project", "Project Explorer", DockStyle.Left, ProjectPanel);
                ProjectDockWindow.DockVisibleChanged += ProjectDockWindow_DockVisibleChanged;
            }


            ResumeLayout();
        }

        private DockWindow CreateDockWindow(string name, string title, DockStyle dock, Control content)
        {
            var dockPanel = new DockPanel();
            dockPanel.Dock = dock;
            dockPanel.Location = new Point(0, 0);
            dockPanel.Margin = new Padding(4, 3, 4, 3);
            dockPanel.Name = name + "DockPanel";
            dockPanel.Size = new Size(250, 682);
            dockPanel.TitleText = title;
            dockPanel.Visible = false;
            var dockSplitter = new Splitter();
            dockSplitter.Dock = dock;
            dockSplitter.Location = new Point(0, 0);
            dockSplitter.Name = name + "DockSplitter";
            dockSplitter.Size = new Size(3, 682);
            dockSplitter.TabStop = false;
            dockSplitter.Visible = false;
            MainContainer.ContentPanel.Controls.Add(dockSplitter);
            MainContainer.ContentPanel.Controls.Add(dockPanel);

            var window = DockExtender.Attach(dockPanel, dockSplitter);
            window.Docking += (s, e) =>
            {
                StatusStrip.SendToBack();
                dockPanel.BringToFront();
                dockSplitter.BringToFront();
                ScenePanel.BringToFront();
            };

            dockPanel.DockWindow = window;

            if (content != null)
            {
                content.Dock = DockStyle.Fill;
                dockPanel.AddContent(content);
            }

            return window;
        }

        private void InitColourPicker()
        {
            var info = "arg0: Form title, arg1: Default colour (hex), returns: New colour (hex) or empty string.";
            Commands.Register("PickColour", info, (args) =>
            {
                var f = new Colours.ColourPickerForm();
                f.Text = ((args.Length > 0) && !string.IsNullOrEmpty(args[0])) ? args[0] : "Choose Colour";
                f.SelectedColour = Colour.FromHexString((args.Length > 1) ? args[1] : "000000FF");
                if (f.ShowDialog() == DialogResult.OK)
                {
                    return f.SelectedColour.ToHexString();
                }
                return "";
            });
        }

        private bool ActiveControlIsTypable()
        {
            var c = GetActiveControl();
            if (c is TextBox)
            {
                var tb = c as TextBox;
                if (!tb.ReadOnly) return true;
            }
            if (c is ComboBox)
            {
                var cb = c as ComboBox;
                if (cb.DropDownStyle != ComboBoxStyle.DropDownList) return true;
            }
            if (c is PropertyGrid)
            {
                return true;
            }
            return false;
        }

        private Control GetActiveControl()
        {
            var c = ActiveControl;
            var cc = ActiveControl as ContainerControl;
            while (cc != null)
            {
                c = cc.ActiveControl;
                cc = c as ContainerControl;
            }
            return c;
        }


        protected virtual void SetExportSelection(List<EditorSelectionItem> items)
        {
            ExportWindow?.SetSelection(items);
        }

        private void Editor_SelectionChanged(object sender, EventArgs e)
        {
            if (Editor == null) return;
            BeginInvoke(new Action(() =>
            {
                var list = Editor.SelectionItems;
                InfoPanel.SetSelection(list);
                SetExportSelection(list);
            }));
        }

        private void Input_OnButtonPressed(string id, bool pressed)
        {
            switch (id)
            {
                case "ToggleToolbar": BeginInvoke(ToggleToolbars); break;
                case "ToggleStatus": BeginInvoke(ToggleStatus); break;
                case "ToggleInfo": BeginInvoke(ToggleInfo); break;
            }
        }


        public void SetToolbarsVisible(bool visible)
        {
            MainContainer.SuspendLayout();
            MainContainer.TopToolStripPanelVisible = visible;
            MainContainer.BottomToolStripPanelVisible = visible;
            MainContainer.RightToolStripPanelVisible = visible;
            MainContainer.LeftToolStripPanelVisible = visible;
            MainContainer.ResumeLayout();
        }
        public void ToggleToolbars()
        {
            var t = !MainContainer.TopToolStripPanelVisible;
            SetToolbarsVisible(t);
            ToolbarVisibleSetting.Set(t);
        }
        public void ToggleInfo()
        {
            InfoDockWindow.Toggle();
        }
        public void ToggleStatus()
        {
            StatusStrip.Visible = !StatusStrip.Visible;
            StatusVisibleSetting.Set(StatusStrip.Visible);
        }
        public void ToggleExport()
        {
            if (ExportWindow == null)
            {
                ExportWindow = new ExportForm();
                ExportWindow.FormClosed += ExportWindow_FormClosed;
                ExportWindow.Show(this);
                SetExportSelection(Editor?.SelectionItems);
                MainToolbar.SetExportWindowButtonSelected(true);
            }
            else
            {
                ExportWindow.Close();
            }
        }
        public void ToggleProject()
        {
            ProjectDockWindow.Toggle();
        }
        public void ToggleConsole()
        {
            var vis = !ConsolePanel.Visible;
            ConsolePanel.Visible = vis;
            ActiveControl = vis ? ConsolePanel : null;
            if (vis) ConsolePanel.Focus();
        }
        public void ToggleFormBorder()
        {
            FormBorderStyle = (FormBorderStyle == FormBorderStyle.None) ? FormBorderStyle.Sizable : FormBorderStyle.None;
        }
        public void ToggleFormMaximised()
        {
            WindowState = (WindowState == FormWindowState.Normal) ? FormWindowState.Maximized : FormWindowState.Normal;
        }
        public void ToggleFullScreen()
        {
            if (FormBorderStyle == FormBorderStyle.Sizable)
            {
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Maximized;
                StatusStrip.Visible = false;
            }
            else
            {
                WindowState = FormWindowState.Normal;
                FormBorderStyle = FormBorderStyle.Sizable;
                StatusStrip.Visible = StatusVisibleSetting.GetBool();
            }
        }
        public void ToggleMainMenu()
        {
            Core?.SceneMan?.MainMenu?.ToggleMenu();
        }
        public void UpdateWindowSettings()
        {
            var ismin = (WindowState == FormWindowState.Minimized);
            var ismax = (WindowState == FormWindowState.Maximized);
            if ((ismin == false) && (ismax == false))
            {
                if (UseLocationSetting)
                {
                    var l = Location;
                    LocationSetting.Set(new Vector2(l.X, l.Y));
                }
                if (UseSizeSetting)
                {
                    var s = ClientSize;
                    ClientSizeSetting.Set(new Vector2(s.Width, s.Height));
                }
            }
            if (UseMaximisedSetting)
            {
                MaximisedSetting.Set(ismax);
            }
            if (UseFormBorderSetting)
            {
                FormBorderSetting.Set(FormBorderStyle.ToString());
            }
            ToolbarVisibleSetting.Set(MainContainer.TopToolStripPanelVisible);
            if ((FormBorderStyle != FormBorderStyle.None) && (WindowState != FormWindowState.Maximized))
            {
                StatusVisibleSetting.Set(StatusStrip.Visible);
            }
            if (InfoDockWindow != null)
            {
                InfoVisibleSetting.Set(InfoDockWindow.DockVisible);
            }
            if (ProjectDockWindow != null)
            {
                ProjectVisibleSetting.Set(ProjectDockWindow.DockVisible);
            }
        }
        public void LoadWindowSettings()
        {
            SuspendLayout();
            if (UseLocationSetting)
            {
                var loc = Vector2.Max(Vector2.Zero, LocationSetting.GetVector2());
                if (loc != Vector2.Zero)
                {
                    Location = new Point((int)loc.X, (int)loc.Y);
                }
            }
            if (UseSizeSetting)
            {
                var siz = ClientSizeSetting.GetVector2();
                ClientSize = new Size((int)siz.X, (int)siz.Y);
            }
            if (UseFormBorderSetting)
            {
                if (Enum.TryParse<FormBorderStyle>(FormBorderSetting.GetString(), out var bs))
                {
                    FormBorderStyle = bs;
                }
            }
            if (UseMaximisedSetting)
            {
                WindowState = MaximisedSetting.GetBool() ? FormWindowState.Maximized : FormWindowState.Normal;
            }

            SetToolbarsVisible(ToolbarVisibleSetting.GetBool());
            if ((FormBorderStyle != FormBorderStyle.None) && (WindowState != FormWindowState.Maximized))
            {
                StatusStrip.Visible = StatusVisibleSetting.GetBool();
            }
            else
            {
                StatusStrip.Visible = false;
            }
            InfoDockWindow?.SetVisible(InfoVisibleSetting.GetBool());
            ProjectDockWindow?.SetVisible(ProjectVisibleSetting.GetBool());
            ResumeLayout();
        }


        #region DXForm events

        public event EventHandler DXFormLoaded;
        public event EventHandler DXFormClosing;
        public event EventHandler DXFormResized;
        public event EventHandler DXFormResizeBegin;
        public event EventHandler DXFormResizeEnd;

        public IntPtr GetHandle()
        {
            return ScenePanel.Handle;
        }
        public Size GetSize()
        {
            return ScenePanel.Size;
        }
        public bool GetIsMinimized()
        {
            return WindowState == FormWindowState.Minimized;
        }
        public bool GetIsMaximized()
        {
            return WindowState == FormWindowState.Maximized;
        }
        public bool GetIsActive()
        {
            return ActiveForm == this;
        }
        public bool GetIsDisposed()
        {
            return IsDisposed;
        }
        public bool GetUseLoadingScene()
        {
            return UseLoadingScene;
        }
        public bool ConfirmQuit()
        {
            if ((ProjectPanel != null) && ProjectPanel.IsConfirmQuitRequired)
            {
                if (MessageBoxEx.Show(this, "Are you sure you want to quit CodeX?\nAll unsaved changes will be lost.", "Confirm quit", MessageBoxButtons.YesNo) != DialogResult.Yes)
                {
                    return false;
                }
            }
            return true;
        }
        public void Quit()
        {
            if (InvokeRequired)
            {
                BeginInvoke(Quit);
            }
            else
            {
                Close();
            }
        }
        public void UpdateStatus(string message)
        {
            try
            {
                if (InvokeRequired)
                {
                    BeginInvoke(new Action(() => { UpdateStatus(message); }));
                }
                else
                {
                    StatusLabel.Text = message;
                }
            }
            catch { }
        }
        public void ShowErrorMessage(string message, Exception ex)
        {
            var msg = message;
            if (ex != null)
            {
                msg = message + "\n" + ex.Message;
            }
            //ErrorLog(msg);
            MessageBoxEx.Show(this, msg, "CodeX - Error!");
        }
        public void ShowGamesConfig(Action onChanged)
        {
            if (InvokeRequired)
            {
                BeginInvoke(() => { ShowGamesConfig(onChanged); });
                return;
            }
            var f = new GamesForm();
            f.ShowDialog(this);
            if (f.GamesChanged && (onChanged != null))
            {
                onChanged();
            }
        }
        public void SetCursorHidden(bool hidden)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => { SetCursorHidden(hidden); }));
            }
            else
            {
                if (HideCursor != hidden)
                {
                    HideCursor = hidden;
                    if (hidden)
                    {
                        var p = ScenePanel.PointToClient(Cursor.Position);
                        var pad = 10;//if outside this padded panel area, reset the cursor pos to center 
                        if ((p.X < pad) || (p.Y < pad) || (p.X > ScenePanel.Width - pad) || (p.Y > ScenePanel.Height - pad))
                        {
                            var c = new Point(ScenePanel.Width / 2, ScenePanel.Height / 2);
                            var h = ScenePanel.PointToScreen(c);
                            Cursor.Position = h;
                            Input.MouseReset(c.X, c.Y);
                        }
                        HideCursorPos = Cursor.Position;
                        Cursor.Hide();
                    }
                    else
                    {
                        Cursor.Position = HideCursorPos;
                        Cursor.Show();
                    }
                    var hp = ScenePanel.PointToClient(HideCursorPos);
                    Input.SetMouseCursorVisibleCallback(!hidden, hp.X, hp.Y);
                }
            }
        }
        public void SetCursorType(InputMouseCursor type)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => { SetCursorType(type); }));
            }
            else
            {
                var c = Cursors.Default;
                switch (type)
                {
                    case InputMouseCursor.Default: c = Cursors.Default; break;
                    case InputMouseCursor.Hand: c = Cursors.Hand; break;
                    case InputMouseCursor.IBeam: c = Cursors.IBeam; break;
                    case InputMouseCursor.Cross: c = Cursors.Cross; break;
                    case InputMouseCursor.SizeAll: c = Cursors.SizeAll; break;
                    case InputMouseCursor.SizeNS: c = Cursors.SizeNS; break;
                    case InputMouseCursor.SizeWE: c = Cursors.SizeWE; break;
                    case InputMouseCursor.SizeNESW: c = Cursors.SizeNESW; break;
                    case InputMouseCursor.SizeNWSE: c = Cursors.SizeNWSE; break;
                }
                ScenePanel.Cursor = c;
            }
        }
        public void SetWindowState(bool maximised, bool formborder)
        {
            MaximisedSetting.Set(maximised);
            FormBorderSetting.Set(formborder ? "Sizable" : "None");
            if (InvokeRequired)
            {
                BeginInvoke(LoadWindowSettings);
            }
            else
            {
                LoadWindowSettings();
            }
        }

        #endregion





        private void SceneForm_Load(object sender, EventArgs e)
        {
            if (DesignMode) return;

            ScenePanel.MouseWheel += ScenePanel_MouseWheel;

            LoadWindowSettings();

            if (Core.Start(UseMainMenu) == false)
            {
                Close();
                return;
            }

            if (DXFormLoaded != null)
            {
                DXFormLoaded(this, EventArgs.Empty);
            }
        }
        private void SceneForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (DesignMode) return;

            if (!e.Cancel)
            {
                if (!ConfirmQuit())
                {
                    e.Cancel = true;
                }
            }
            if (!e.Cancel)
            {
                UpdateWindowSettings();

                if (DXFormClosing != null)
                {
                    DXFormClosing(this, EventArgs.Empty);
                }
            }
        }
        private void SceneForm_ResizeBegin(object sender, EventArgs e)
        {
            if (DXFormResizeBegin != null)
            {
                DXFormResizeBegin(this, EventArgs.Empty);
            }
        }
        private void SceneForm_ResizeEnd(object sender, EventArgs e)
        {
            if (DXFormResizeEnd != null)
            {
                DXFormResizeEnd(this, EventArgs.Empty);
            }

            UpdateWindowSettings();
        }
        private void SceneForm_Deactivate(object sender, EventArgs e)
        {
            if (DesignMode) return;

            //try not to lock keyboard movement if the form loses focus.
            Input.KeyboardStop();
        }
        private void SceneForm_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (DesignMode) return;

            if (ActiveControlIsTypable()) return;

            Input.KeyPress(e.KeyChar);

        }
        private void SceneForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (DesignMode) return;

            var k = (InputKeys)e.KeyCode;
            var m = (InputKeys)e.Modifiers;
            if (Input.KeyBindingMatch(k, "ToggleConsole") && (Input.KeyControlDisabled == false))//TODO: handle this better!
            {
                ToggleConsole();
            }

            if (ActiveControlIsTypable()) return;

            if (Input.KeyControlDisabled == false)
            {
                var shift = (m & InputKeys.Shift) > 0;
                var ctrl = (m & InputKeys.Control) > 0;
                if (ctrl)
                {
                    switch (k)
                    {
                        case InputKeys.Z: Editor?.Undo(); return;
                        case InputKeys.Y: Editor?.Redo(); return;
                        case InputKeys.X: Editor?.Cut(); return;
                        case InputKeys.C: Editor?.Copy(); return;
                        case InputKeys.V: Editor?.Paste(); return;
                        case InputKeys.S:
                            if (shift)
                            {
                                Editor?.SaveAll();
                                return;
                            }
                            else if (ProjectDockWindow.DockVisible)
                            {
                                Editor?.Save();
                                return;
                            }
                            break;
                    }
                }
                if (k == InputKeys.F11)//TODO: change this to a keybind!
                {
                    if (shift) ToggleFormBorder();
                    else if (ctrl) ToggleFormMaximised();
                    else ToggleFullScreen();
                }
            }

            if (k == InputKeys.Escape)//TODO: change this to a keybind?
            {
                ToggleMainMenu();
            }

            ////(this can't be used any more since KeyPress event needs to be handled!)
            //e.SuppressKeyPress = true;//this also disables the default alt key system menu behaviour
            //if ((k == InputKeys.F4) && (m == InputKeys.Alt))
            //{
            //    Close();//since we blocked the default system alt key behaviour, need to reinstate Alt-F4
            //}

            Input.KeyDown(k, m);


        }
        private void SceneForm_KeyUp(object sender, KeyEventArgs e)
        {
            if (DesignMode) return;

            if (ActiveControlIsTypable()) return;//maybe this isn't great here

            Input.KeyUp((InputKeys)e.KeyCode, (InputKeys)e.Modifiers);

            //(this is needed otherwise pressing alt key causes problems, but still KeyPress event will be raised)
            e.SuppressKeyPress = true;//this also disables the default alt key system menu behaviour
        }
        protected override bool ProcessDialogKey(Keys keyData)
        {
            return false;//this allows arrow and tab keys to be used in KeyDown/Up events
        }

        private void ScenePanel_ClientSizeChanged(object sender, EventArgs e)
        {
            HideCursorResized = true;
            if ((DXFormResized != null) && (WindowState != FormWindowState.Minimized))
            {
                DXFormResized(this, EventArgs.Empty);
            }
        }
        private void ScenePanel_MouseDown(object sender, MouseEventArgs e)
        {
            if (DesignMode) return;

            Input.MouseDown(e.X, e.Y, (InputMouseButtons)e.Button, (InputKeys)ModifierKeys);

            ScenePanel.Focus(); //make sure no textboxes etc are focused!
        }
        private void ScenePanel_MouseUp(object sender, MouseEventArgs e)
        {
            if (DesignMode) return;

            Input.MouseUp(e.X, e.Y, (InputMouseButtons)e.Button, (InputKeys)ModifierKeys);
        }
        private void ScenePanel_MouseWheel(object sender, MouseEventArgs e)
        {
            if (DesignMode) return;

            Input.MouseWheel(e.Delta);
        }
        private void ScenePanel_MouseMove(object sender, MouseEventArgs e)
        {
            if (DesignMode) return;
            if (HideCursorResized)
            {
                Input.MouseReset(e.X, e.Y);
                HideCursorResized = false;
            }
            if (HideCursor && (ScenePanel.PointToScreen(new Point(e.X, e.Y)) == HideCursorPos)) return;

            //UpdateStatus($"{e.X}, {e.Y}, {HideCursorPos}");

            Input.MouseMove(e.X, e.Y, (InputMouseButtons)e.Button, (InputKeys)ModifierKeys);

            if (HideCursor)
            {
                Cursor.Position = HideCursorPos;
            }
            else if (Input.MouseWrapWhenDragging && (Input.MouseLButtonDown || Input.MouseRButtonDown))
            {
                var cs = ScenePanel.ClientSize;
                var cp = new Point(e.X, e.Y);
                var op = cp;
                if (e.X < 0) cp.X += cs.Width;
                if (e.X > cs.Width) cp.X -= cs.Width;
                if (e.Y < 0) cp.Y += cs.Height;
                if (e.Y > cs.Height) cp.Y -= cs.Height;
                if (cp != op)
                {
                    Input.MouseReset(cp.X, cp.Y);
                    Cursor.Position = ScenePanel.PointToScreen(cp);
                }
            }
        }

        private void StatsUpdateTimer_Tick(object sender, EventArgs e)
        {
            if (DesignMode) return;

            var p = Core.SceneMan.Camera?.Position ?? Vector3.Zero;
            var px = p.X.ToString("0.0");
            var py = p.Y.ToString("0.0");
            var pz = p.Z.ToString("0.0");
            var r = Core.Renderer;
            var rc = r.RenderableCache;
            int fps = r.FpsStat.CounterValue;
            int rmc = r.RenderedMeshesStat.CounterValue;
            int cpc = rc.PieceCountStat.CounterValue;
            int ctc = rc.TextureCountStat.CounterValue;
            long vr = r.GraphicsMemoryUseStat.TotalBytes;
            string vram = TextUtil.GetBytesReadable(vr);
            StatsLabel.Text = $"{px}, {py}, {pz}   Drawn: {rmc}, Loaded: {cpc} pc, {ctc} tx, Vram: {vram}, Fps: {fps}";
            //return string.Format("Fps: {0}", fps);

            //if (Renderer.timerunning)
            //{
            //    float fv = Renderer.timeofday * 60.0f;
            //    TimeOfDayTrackBar.Value = (int)fv;
            //    UpdateTimeOfDayLabel();
            //}

            //CameraPositionTextBox.Text = FloatUtil.GetVector3StringFormat(camera.Position, "0.##");

        }
        private void StatsLabel_DoubleClick(object sender, EventArgs e)
        {
            var f = new StatsForm();
            f.StartPosition = FormStartPosition.Manual;
            f.Location = new Point(Location.X + Width - 15, Location.Y);
            f.Height = Height;
            f.Show(this);
        }

        private void InfoPanelDockWindow_DockVisibleChanged(object sender, EventArgs e)
        {
            MainToolbar.SetSelectionInfoButtonSelected(InfoDockWindow.DockVisible);
            InfoVisibleSetting.Set(InfoDockWindow.DockVisible);
        }
        private void ProjectDockWindow_DockVisibleChanged(object sender, EventArgs e)
        {
            MainToolbar.SetProjectExplorerButtonSelected(ProjectDockWindow.DockVisible);
            ProjectVisibleSetting.Set(ProjectDockWindow.DockVisible);
        }

        private void ExportWindow_FormClosed(object sender, FormClosedEventArgs e)
        {
            ExportWindow = null;
            MainToolbar.SetExportWindowButtonSelected(false);
        }

    }
}
