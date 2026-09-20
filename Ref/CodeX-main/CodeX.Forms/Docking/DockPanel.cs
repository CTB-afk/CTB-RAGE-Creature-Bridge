using CodeX.Forms.Themes;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CodeX.Forms.Docking
{
    public partial class DockPanel : ThemeControl
    {
        public DockWindow DockWindow;
        public string TitleText { get => TitleLabel.Text; set => TitleLabel.Text = value; }

        public Panel GetTitlePanel() => TitlePanel;
        public Label GetTitleLabel() => TitleLabel;

        public DockPanel()
        {
            InitializeComponent();
            Theme.Apply(this);
        }

        public override void SetTheme(Theme theme)
        {
            BackColor = theme.WindowBack;
            ForeColor = theme.Fore;
            TitlePanel.BackColor = theme.ButtonBack;
            TitleLabel.BackColor = theme.ButtonBack;
            TitleLabel.ForeColor = theme.Fore;
            ContentPanel.BackColor = theme.WindowBack;
            ContentPanel.ForeColor = theme.Fore;
        }


        public void AddContent(Control c)
        {
            ContentPanel.Controls.Add(c);
        }
        public void RemoveContent(Control c)
        {
            ContentPanel.Controls.Remove(c);
        }

        private void CloseButton_Click(object sender, EventArgs e)
        {
            DockWindow?.SetVisible(false);
        }
    }
}
