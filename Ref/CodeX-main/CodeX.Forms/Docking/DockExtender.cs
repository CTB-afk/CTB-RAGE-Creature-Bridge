// Copyright 2007 Herre Kuijpers - <herre@xs4all.nl>
//
// This source file(s) may be redistributed, altered and customized
// by any means PROVIDING the authors name and all copyright
// notices remain intact.
// THIS SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
// EXPRESS OR IMPLIED. USE IT AT YOUR OWN RISK. THE AUTHOR ACCEPTS NO
// LIABILITY FOR ANY DATA DAMAGE/LOSS THAT THIS PRODUCT MAY CAUSE.
//-----------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Drawing;
using System.Runtime.InteropServices;
using System.ComponentModel;

namespace CodeX.Forms.Docking
{

    public struct DockState
    {
        /// <summary>
        /// the docking control (usually a container class, e.g Panel)
        /// </summary>
        public ScrollableControl Container;
        
        /// <summary>
        /// handle of the container that the user can use to select and move the container
        /// </summary>
        public Control Handle;

        /// <summary>
        /// handle of the container that will be hidden when entering windowed mode (and vice-versa)
        /// </summary>
        public Control TitleBar;

        /// <summary>
        /// splitter that is attached to this panel for resizing.
        /// this is optional
        /// </summary>
        public Splitter Splitter;

        /// <summary>
        /// the parent of the container
        /// </summary>
        public Control OrgDockingParent;

        /// <summary>
        /// the base docking host that contains all docking panels
        /// </summary>
        public Control OrgDockHost;

        /// <summary>
        /// the origional docking style, stored in order to reset the state
        /// </summary>
        public DockStyle OrgDockStyle;

        /// <summary>
        /// the origional bounds of the container
        /// </summary>
        public Rectangle OrgBounds;

    }


    public class DockExtender
    {
        private Control DockHost { get; set; }
        private List<DockWindow> Windows { get; set; }
        internal DockOverlay Overlay = new DockOverlay(); // this is the blue overlay that presents a preview how the control will be docked


        public DockExtender(Control dockHost)
        {
            DockHost = dockHost;
            Windows = new List<DockWindow>();
        }

        /// <summary>
        /// display the container control that is either floating or docked
        /// </summary>
        /// <param name="container"></param>
        public void Show(Control container)
        {
            var f = FindDockWindow(container);
            if (f != null) f.Show();
        }

        /// <summary>
        /// this will gracefully hide the container control
        /// making sure that the floating window is also closed
        /// </summary>
        /// <param name="container"></param>
        public void Hide(Control container)
        {
            var f = FindDockWindow(container);
            if (f != null) f.Hide();
        }

        /// <summary>
        /// Show or hide the container control
        /// </summary>
        /// <param name="container"></param>
        public void Toggle(Control container)
        {
            var f = FindDockWindow(container);
            if (f != null) f.Toggle();
        }



        public DockWindow Attach(DockPanel panel, Splitter splitter)
        {
            return Attach(panel, panel.GetTitleLabel(), panel.GetTitlePanel(), splitter);
        }


        /// <summary>
        /// Attach a container control and use it as a grip hande. The container must support mouse move events.
        /// </summary>
        /// <param name="container">container to make dockable/floatable</param>
        /// <returns>the window that manages the container's behaviour</returns>
        public DockWindow Attach(ScrollableControl container)
        {
            return Attach(container, container, container, null);
        }

        /// <summary>
        /// Attach a container and a grip handle. The handle must support mouse move events.
        /// </summary>
        /// <param name="container">container to make dockable/floatable</param>
        /// <param name="handle">grip handle used to drag the container</param>
        /// <returns>the window that manages the container's behaviour</returns>
        public DockWindow Attach(ScrollableControl container, Control handle, Control titlebar)
        {
            return Attach(container, handle, titlebar, null);
        }

        /// <summary>
        /// attach this class to any dockable type of container control 
        /// to make it dockable.
        /// Attach a container control and use it as a grip hande. The handle must support mouse move events.
        /// Supply a splitter control to allow resizing of the docked container
        /// </summary>
        /// <param name="container">control to be dockable</param>
        /// <param name="handle">handle to be used to track the mouse movement (e.g. caption of the container)</param>
        /// <param name="splitter">splitter to resize the docked container (optional)</param>
        public DockWindow Attach(ScrollableControl container, Control handle, Control titlebar, Splitter splitter)
        {
            if (container == null) throw new ArgumentException("container cannot be null");
            if (handle == null) throw new ArgumentException("handle cannot be null");

            var _dockState = new DockState();
            _dockState.Container = container;
            _dockState.Handle = handle;
            _dockState.TitleBar = titlebar;
            _dockState.OrgDockHost = DockHost;
            _dockState.Splitter = splitter;

            var wnd = new DockWindow(this);
            wnd.Attach(_dockState);
            Windows.Add(wnd);
            return wnd;
        }



        private DockWindow FindDockWindow(Control container)
        {
            foreach (var f in Windows)
            {
                if (f.DockState.Container.Equals(container))
                    return f;
            }
            return null;
        }

        internal Control FindDockHost(DockWindow window, Point pt)
        {
            // finds the potential dockhost control at the specified location
            Control c = null;
            if (FormIsHit(window.DockState.OrgDockHost, pt))
                c = window.DockState.OrgDockHost; //assume toplevel control

            if (window.DockOnHostOnly)
                return c;

            foreach (var f in Windows)
            {
                if (f.DockState.Container.Visible && FormIsHit(f.DockState.Container, pt))
                {
                    // add this line to dissallow docking inside windows
                    //if (f.Visible) continue;

                    c = f.DockState.Container; // found suitable floating form
                    break;
                }
            }
            return c;
        }

        internal bool FormIsHit(Control c, Point pt)
        {
            // finds the potential dockhost control at the specified location
            if (c == null) return false;

            var pc = c.PointToClient(pt);
            var hit = c.ClientRectangle.IntersectsWith(new Rectangle(pc, new Size(1, 1))); //.TopLevelControl; // this is tricky
            return hit;
        }
    }


    public class DockWindow : Form
    {
        
        private const int WM_NCLBUTTONDBLCLK = 0x00A3;
        private const int WM_LBUTTONUP = 0x0202;
        private const int WM_SYSCOMMAND = 0x0112;
        private const int SC_MOVE = 0xF010;
        [DllImport("User32.dll", EntryPoint = "SendMessage")]
        private static extern int SendMessage(int hWnd, int Msg, int wParam, int lParam);
        // this function is used to be able to send some very specific (uncommon) messages
        // to the windows. It is used particularly to switch between start dragging a docked panel
        // to dragging a window.



        public DockState DockState
        {
            get { return _dockState; }
        }
        public bool DockOnHostOnly { get; set; }
        public bool DockOnInside { get; set; }
        private DockState _dockState; // this is the original state of the panel. This state is used to reset a control to its original state if it was floating
        private bool _startFloating; // this is a flag that indicates if a control can start floating
        private bool _isFloating; // indicates if the container is floating or docked
        private DockExtender _dockExtender; // this is the dockmananger that manages this window.

        public event EventHandler Docking = null;

        public bool DockVisible { get; set; }
        public event EventHandler DockVisibleChanged = null;


        
        public DockWindow(DockExtender DockExtender)
        {
            _dockExtender = DockExtender;
            SuspendLayout();
            ClientSize = new Size(250, 650);
            FormBorderStyle = FormBorderStyle.Sizable;//ToolWindow;
            MinimizeBox = false;
            MaximizeBox = false;
            ControlBox = true;
            Name = "DockWindow";
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            ResumeLayout(false);
            DockOnInside = true;
            DockOnHostOnly = true; // keep it simple for now
        }



        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_NCLBUTTONDBLCLK) // doubleclicked on border, so reset.
            {
                DockThis();
            }
            base.WndProc(ref m);
        }

        protected override void OnResizeEnd(EventArgs e)
        {

            if (_dockExtender.Overlay.Visible == true && _dockExtender.Overlay.DockHostControl != null) //ok found new docking position
            {
                _dockState.OrgDockingParent = _dockExtender.Overlay.DockHostControl;
                _dockState.OrgBounds = _dockState.Container.RectangleToClient(_dockExtender.Overlay.Bounds);
                _dockState.OrgDockStyle = _dockExtender.Overlay.Dock;
                _dockExtender.Overlay.Hide();
                DockThis(); // dock the container
            }
            _dockExtender.Overlay.DockHostControl = null;
            _dockExtender.Overlay.Hide();
            base.OnResizeEnd(e);
        }

        protected override void OnMove(EventArgs e)
        {
            if (IsDisposed) return;

            var pt = Cursor.Position;
            var pc = PointToClient(pt);
            if (pc.Y < -21 || pc.Y > 0) return;
            if (pc.X < -1 || pc.X > Width) return;

            var t = _dockExtender.FindDockHost(this, pt);
            if (t == null)
            {
                _dockExtender.Overlay.Hide();
            }
            else
            {
                SetOverlay(t, pt);
            }
            base.OnMove(e);
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            e.Cancel = true;
            Hide(); // hide but don't close
            base.OnClosing(e);
        }


        public new void Show()
        {
            // override base method, this control only allows one way of showing.
            if (!Visible && _isFloating)
                base.Show(_dockState.OrgDockHost);

            _dockState.Container.Show();

            SetDockVisible(true);
        }

        public new void Hide()
        {
            if (Visible)
                base.Hide();

            _dockState.Container.Hide();

            SetDockVisible(false);
        }

        public new void Show(IWin32Window win)
        {
            Show();
        }

        public void Toggle()
        {
            if (_isFloating)
            {
                if (Visible) Hide();
                else Show();
            }
            else
            {
                if (_dockState.Splitter != null)
                {
                    _dockState.Splitter.Visible = !_dockState.Container.Visible;
                }
                _dockState.Container.Visible = !_dockState.Container.Visible;
                SetDockVisible(_dockState.Container.Visible);
            }
        }
        public void SetVisible(bool visible)
        {
            if (_isFloating)
            {
                if (visible) Show();
                else Hide();
            }
            else
            {
                if (_dockState.Splitter != null)
                {
                    _dockState.Splitter.Visible = visible;
                }
                _dockState.Container.Visible = visible;
                SetDockVisible(visible);
            }
        }

        private void SetDockVisible(bool visible)
        {
            DockVisible = visible;
            if (DockVisibleChanged != null)
                DockVisibleChanged.Invoke(this, new EventArgs());
        }


        private Rectangle GetDockingArea(Control c)
        {
            /// <summary>
            /// determines the client area of the control. The area of docked controls are excluded
            /// </summary>
            /// <param name="c">the control to which to determine the client area</param>
            /// <returns>returns the docking area in screen coordinates</returns>
            var r = c.Bounds;

            if (c.Parent != null)
                r = c.Parent.RectangleToScreen(r);

            var rc = c.ClientRectangle;

            int borderwidth = (r.Width - rc.Width) / 2;
            r.X += borderwidth;
            r.Y += (r.Height - rc.Height) - borderwidth;

            if (!DockOnInside)
            {
                rc.X += r.X;
                rc.Y += r.Y;
                return rc;
            }

            foreach (Control cs in c.Controls)
            {
                if (!cs.Visible) continue;
                switch (cs.Dock)
                {
                    case DockStyle.Left:
                        rc.X += cs.Width;
                        rc.Width -= cs.Width;
                        break;
                    case DockStyle.Right:
                        rc.Width -= cs.Width;
                        break;
                    case DockStyle.Top:
                        rc.Y += cs.Height;
                        rc.Height -= cs.Height;
                        break;
                    case DockStyle.Bottom:
                        rc.Height -= cs.Height;
                        break;
                    default:
                        break;
                }
            }
            rc.X += r.X;
            rc.Y += r.Y;

            //Console.WriteLine("Client = " + c.Name + " " + rc.ToString());

            return rc;
        }

        private void SetOverlay(Control c, Point pc)
        {
            /// <summary>
            /// This method will check if the overlay needs to be displayed or not
            /// for display it will position the overlay
            /// </summary>
            /// <param name="c"></param>
            /// <param name="p">position of cursor in screen coordinates</param>

            var r = GetDockingArea(c);
            var rc = r;

            //determine relative coordinates
            var rx = (pc.X - r.Left) / (float)(r.Width);
            var ry = (pc.Y - r.Top) / (float)(r.Height);

            //Console.WriteLine("Moving over " + c.Name + " " +  rx.ToString() + "," + ry.ToString());

            _dockExtender.Overlay.Dock = DockStyle.None; // keep floating

            // this section determines when the overlay is to be displayed.
            // it depends on the position of the mouse cursor on the client area.
            // the overlay is currently only shown if the mouse is moving over either the Northern, Western, 
            // Southern or Eastern parts of the client area.
            // when the mouse is in the center or in the NE, NW, SE or SW, no overlay preview is displayed, hence
            // allowing the user to dock the container.

            // dock to left, checks the Western area
            if (rx > 0 && rx < ry && rx < 0.25 && ry < 0.75 && ry > 0.25)
            {
                r.Width = r.Width / 2;
                if (r.Width > Width)
                    r.Width = Width;

                _dockExtender.Overlay.Dock = DockStyle.Left; // dock to left
            }

            // dock to the right, checks the Easter area
            if (rx < 1 && rx > ry && rx > 0.75 && ry < 0.75 && ry > 0.25)
            {
                r.Width = r.Width / 2;
                if (r.Width > Width)
                    r.Width = Width;
                r.X = rc.X + rc.Width - r.Width;
                _dockExtender.Overlay.Dock = DockStyle.Right;
            }

            // dock to top, checks the Northern area
            if (ry > 0 && ry < rx && ry < 0.25 && rx < 0.75 && rx > 0.25)
            {
                r.Height = r.Height / 2;
                if (r.Height > Height)
                    r.Height = Height;
                _dockExtender.Overlay.Dock = DockStyle.Top;
            }

            // dock to the bottom, checks the Southern area
            if (ry < 1 && ry > rx && ry > 0.75 && rx < 0.75 && rx > 0.25)
            {
                r.Height = r.Height / 2;
                if (r.Height > Height)
                    r.Height = Height;
                r.Y = rc.Y + rc.Height - r.Height;
                _dockExtender.Overlay.Dock = DockStyle.Bottom;
            }
            if (_dockExtender.Overlay.Dock != DockStyle.None)
                _dockExtender.Overlay.Bounds = r;
            else
                _dockExtender.Overlay.Hide();

            if (!_dockExtender.Overlay.Visible && _dockExtender.Overlay.Dock != DockStyle.None)
            {
                _dockExtender.Overlay.DockHostControl = c;
                _dockExtender.Overlay.Show(_dockState.OrgDockHost);
                BringToFront();
            }
        }

        internal void Attach(DockState dockState)
        {
            // track the handle's mouse movements
            _dockState = dockState;
            Text = _dockState.Handle.Text;
            _dockState.Handle.MouseMove += new MouseEventHandler(Handle_MouseMove);
            _dockState.Handle.MouseHover += new EventHandler(Handle_MouseHover);
            _dockState.Handle.MouseLeave += new EventHandler(Handle_MouseLeave);
        }

        private void MakeFloatable(DockState dockState, int offsetx, int offsety)
        {
            /// <summary>
            /// makes the docked control floatable in this window
            /// </summary>
            /// <param name="dockState"></param>
            /// <param name="offsetx"></param>
            /// <param name="offsety"></param>
            var ps = Cursor.Position;
            _dockState = dockState;
            Text = _dockState.Handle.Text;

            var sz = _dockState.Container.Size;
            if (_dockState.Container.Equals(_dockState.Handle))
            {
                sz.Width += 18;
                sz.Height += 38;
            }
            if (sz.Width > 600) sz.Width = 600;
            if (sz.Height > 600) sz.Height = 600;



            _dockState.OrgDockingParent = _dockState.Container.Parent;
            _dockState.OrgBounds = _dockState.Container.Bounds;
            _dockState.OrgDockStyle = _dockState.Container.Dock;
            //_dockState.OrgDockingParent.Controls.Remove(_dockState.Container);
            //Controls.Add(_dockState.Container);
            _dockState.TitleBar.Hide();
            _dockState.Container.Parent = this;
            if ((_dockState.Container is ToolStrip ts) && (sz.Width < sz.Height))
            {
                _dockState.Container.Dock = DockStyle.Left;
            }
            else
            {
                _dockState.Container.Dock = DockStyle.Fill;
            }
            //_dockState.Handle.Visible = false; // hide it for now
            if (_dockState.Splitter != null)
            {
                _dockState.Splitter.Visible = false; // hide splitter
                _dockState.Splitter.Parent = this;
            }
            // allow redraw of window and container
            //Application.DoEvents();  

            // this is kind of tricky
            // disable the mousemove events of the handle
            SendMessage(_dockState.Handle.Handle.ToInt32(), WM_LBUTTONUP, 0, 0);
            ps.X -= offsetx;
            ps.Y -= offsety;


            Bounds = new Rectangle(ps, sz);
            _isFloating = true;
            Show();
            // enable the mousemove events of the new floating form, start dragging the form immediately
            SendMessage(Handle.ToInt32(), WM_SYSCOMMAND, SC_MOVE | 0x02, 0);
        }

        private void DockThis()
        {
            /// <summary>
            /// this will dock the window's control
            /// </summary>
            // bring dockhost to front first to prevent flickering
            _dockState.OrgDockHost.TopLevelControl.BringToFront();
            Hide();
            _dockState.Container.Visible = false; // hide it temporarely
            _dockState.Container.Parent = _dockState.OrgDockingParent;
            _dockState.Container.Dock = _dockState.OrgDockStyle;
            _dockState.Container.Bounds = _dockState.OrgBounds;
            _dockState.TitleBar.Visible = true; // show handle again
            _dockState.Container.Visible = true; // it's good, show it

            if (DockOnInside)
                _dockState.Container.BringToFront(); // set to front

            //show splitter
            if (_dockState.Splitter != null && _dockState.OrgDockStyle != DockStyle.Fill && _dockState.OrgDockStyle != DockStyle.None)
            {
                _dockState.Splitter.Parent = _dockState.OrgDockingParent;
                _dockState.Splitter.Dock = _dockState.OrgDockStyle;
                _dockState.Splitter.Visible = true; // show splitter

                if (DockOnInside)
                    _dockState.Splitter.BringToFront();
                else
                    _dockState.Splitter.SendToBack();
            }

            if (!DockOnInside)
                _dockState.Container.SendToBack(); // set to back

            _isFloating = false;

            if (Docking != null)
                Docking.Invoke(this, new EventArgs());

            SetDockVisible(true);
        }

        private void DetachHandle()
        {
            _dockState.Handle.MouseMove -= new MouseEventHandler(Handle_MouseMove);
            _dockState.Handle.MouseHover -= new EventHandler(Handle_MouseHover);
            _dockState.Handle.MouseLeave -= new EventHandler(Handle_MouseLeave);
            _dockState.Container = null;
            _dockState.Handle = null;
        }


        void Handle_MouseHover(object sender, EventArgs e)
        {
            _startFloating = true;
        }

        void Handle_MouseLeave(object sender, EventArgs e)
        {
            _startFloating = false;
        }

        void Handle_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && _startFloating)
            {
                MakeFloatable(_dockState, e.X, e.Y);
            }
        }


    }


    public class DockOverlay : Form
    {
        public DockOverlay()
        {
            SuspendLayout();
            BackColor = SystemColors.ActiveCaption;
            ControlBox = false;
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "DockOverlay";
            Opacity = 0.3;
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Text = "Docking Overlay";
            ResumeLayout(false);
        }

        public new DockStyle Dock;
        public Control DockHostControl;

    }

}