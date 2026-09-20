using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using CodeX.Core;
using CodeX.Forms.Themes;

namespace CodeX.Forms.Panels
{
    public partial class ConsolePanel : ThemeControl
    {
        private CodeXCore Core;
        private bool Resizing = false;
        private int ResizeStartX = 0;
        private int ResizeStartY = 0;
        private int ResizeStartWidth = 0;
        private int ResizeStartHeight = 0;
        private List<string> History = new List<string>();
        private int HistoryIndex = 0;

        public ConsolePanel()
        {
            InitializeComponent();
        }

        public override void SetTheme(Theme theme)
        {
            base.SetTheme(theme);

            BackColor = theme.ButtonBorder;
            LogTextBox.BackColor = theme.WindowBack;
            LogTextBox.ForeColor = theme.Fore;
            ResizePanel.BackColor = theme.ButtonBorder;
            InputTextBox.BackColor = theme.ButtonBorder;
            InputTextBox.ForeColor = theme.Fore;
        }

        public void Init(CodeXCore core)
        {
            Core = core;
        }

        private void ConsolePanel_Load(object sender, EventArgs e)
        {
            if (Core == null) return;

            LogTextBox.Text = Core.Console.GetAllMessagesStr();
            LogTextBox.SelectionStart = LogTextBox.Text.Length;
            LogTextBox.SelectionLength = 0;
            LogTextBox.ScrollToCaret();

            Core.Console.OnMessage += Console_OnMessage;

        }

        private void Console_OnMessage(object sender, Core.Engine.ConsoleMessage e)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => Console_OnMessage(sender, e)));
                return;
            }
            var text = e.ToString();
            LogTextBox.AppendText((LogTextBox.Text.Length > 0) ? "\r\n" + text : text);
            LogTextBox.ScrollToCaret();
        }

        private void InputTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (Core == null) return;

            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                var str = InputTextBox.Text;
                InputTextBox.Text = string.Empty;
                if (str.ToLowerInvariant() == "clear")//special command to just clear the log textbox
                {
                    LogTextBox.Clear();
                }
                else
                {
                    Core.Console.UserInput(Core, str);
                }
                if ((History.Count == 0) || (History[History.Count - 1] != str))
                {
                    History.Add(str);
                }
                HistoryIndex = 0;
            }
            if ((e.KeyCode == Keys.Escape) || (e.KeyCode == Keys.Oemtilde))
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            if (e.KeyCode == Keys.Up)
            {
                e.Handled = true;
                HistoryIndex++;
                var hc = History.Count;
                if (HistoryIndex > hc) HistoryIndex = 1;
                if (HistoryIndex <= hc)
                {
                    InputTextBox.Text = History[hc - HistoryIndex];
                    InputTextBox.SelectionStart = InputTextBox.Text.Length;
                    InputTextBox.SelectionLength = 0;
                }
            }
            if (e.KeyCode == Keys.Down)
            {
                e.Handled = true;
                if (HistoryIndex <= 0) return;
                HistoryIndex--;
                var hc = History.Count;
                if (HistoryIndex < 1) HistoryIndex = hc;
                if (HistoryIndex > 0)
                {
                    InputTextBox.Text = History[hc - HistoryIndex];
                    InputTextBox.SelectionStart = InputTextBox.Text.Length;
                    InputTextBox.SelectionLength = 0;
                }
            }
        }

        private void ResizePanel_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Resizing = true;
                ResizeStartX = e.X + Left + ResizePanel.Left;
                ResizeStartY = e.Y + Top + ResizePanel.Top;
                ResizeStartWidth = Width;
                ResizeStartHeight = Height;
            }
        }
        private void ResizePanel_MouseUp(object sender, MouseEventArgs e)
        {
            Resizing = false;
        }
        private void ResizePanel_MouseMove(object sender, MouseEventArgs e)
        {
            if (Resizing)
            {
                int rx = e.X + Left + ResizePanel.Left;
                int ry = e.Y + Top + ResizePanel.Top;
                int dx = rx - ResizeStartX;
                int dy = ry - ResizeStartY;
                //Width = ResizeStartWidth + dx;
                Height = ResizeStartHeight + dy;
            }
        }
    }
}
