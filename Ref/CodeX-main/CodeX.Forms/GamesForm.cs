using CodeX.Core;
using CodeX.Core.Engine;
using CodeX.Forms.Themes;
using CodeX.Forms.Utilities;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CodeX.Forms
{
    public partial class GamesForm : Form
    {
        public bool GamesChanged { get; set; }
        private List<GamesFormPanel> GamesPanels = new List<GamesFormPanel>();

        public GamesForm()
        {
            InitializeComponent();

            LoadGames();

            Theme.Apply(this);
        }

        private void LoadGames()
        {
            var games = CodeXCore.GetGames(false);
            var top = 0;
            var autodetects = new List<string>();
            GamesPanels.Clear();
            foreach (var game in games)
            {
                if (game.RequiresGameFolder == false) continue;
                if (game.GameFolderOk == false)
                {
                    var detected = game.AutoDetectGameFolder(out var source);
                    if (detected)
                    {
                        autodetects.Add(game.Name + " folder auto-detected from " + source + ".");
                        if (game.GameFolderOk)
                        {
                            game.Enabled = true;
                        }
                    }
                }
                var panel = new GamesFormPanel(this, game);
                panel.Top = top;
                panel.Width = GamesPanel.Width;
                panel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                top += panel.Height + 2;
                GamesPanel.Controls.Add(panel);
                GamesPanels.Add(panel);
            }
            if (autodetects.Count > 0)
            {
                Settings.Save();
                MessageBoxEx.Show(this, string.Join("\n", autodetects), "Auto-detected game folder" + ((autodetects.Count > 1) ? "s" : ""));
            }
        }

        private void ButtonOk_Click(object sender, EventArgs e)
        {
            foreach (var panel in GamesPanels)
            {
                panel.ApplySettings();
            }
            Settings.Save();
            GamesChanged = true;
            Close();
        }

        private void ButtonCancel_Click(object sender, EventArgs e)
        {
            GamesChanged = false;
            Close();
        }
    }

    public class GamesFormPanel : ThemePanel
    {
        public GamesForm Form;
        public Game Game;
        public Panel InnerPanel;
        public CheckBox EnableCheckBox;
        public PictureBox ErrorBox;
        public TextBox PathTextBox;
        public Button BrowseButton;

        public GamesFormPanel(GamesForm form, Game game)
        {
            Form = form;
            Game = game;

            Width = 400;
            Height = 60;

            InnerPanel = new Panel();
            InnerPanel.Top = 1;
            InnerPanel.Left = 1;
            InnerPanel.Width = Width - 2;
            InnerPanel.Height = Height - 2;
            InnerPanel.BorderStyle = BorderStyle.FixedSingle;
            InnerPanel.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(InnerPanel);

            EnableCheckBox = new CheckBox();
            EnableCheckBox.AutoSize = true;
            EnableCheckBox.Top = 8;
            EnableCheckBox.Left = 8;
            EnableCheckBox.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            EnableCheckBox.Text = game.Name;
            EnableCheckBox.Checked = game.Enabled;
            EnableCheckBox.CheckedChanged += EnableCheckBox_CheckedChanged;
            InnerPanel.Controls.Add(EnableCheckBox);

            ErrorBox = new PictureBox();
            ErrorBox.Top = 32;
            ErrorBox.Left = 10;
            ErrorBox.Width = 16;
            ErrorBox.Height = 16;
            ErrorBox.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            ErrorBox.Image = form.ErrorIconBox.Image;
            ErrorBox.Visible = game.Enabled && (game.CheckGameFolder(game.GameFolder) == false);
            InnerPanel.Controls.Add(ErrorBox);

            PathTextBox = new TextBox();
            PathTextBox.Top = 30;
            PathTextBox.Left = 30;
            PathTextBox.Width = Width - 80;
            PathTextBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            PathTextBox.Text = game.GameFolder;
            PathTextBox.ReadOnly = (game.Enabled == false);
            PathTextBox.TextChanged += PathTextBox_TextChanged;
            InnerPanel.Controls.Add(PathTextBox);

            BrowseButton = new Button();
            BrowseButton.Top = 30;
            BrowseButton.Left = Width - 40;
            BrowseButton.Width = 30;
            BrowseButton.Height = 22;
            BrowseButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            BrowseButton.Text = "...";
            BrowseButton.TextAlign = ContentAlignment.MiddleCenter;
            BrowseButton.Enabled = game.Enabled;
            BrowseButton.Click += BrowseButton_Click;
            InnerPanel.Controls.Add(BrowseButton);

        }

        public void ApplySettings()
        {
            Game.Enabled = EnableCheckBox.Checked;
            Game.GameFolder = PathTextBox.Text.Trim().TrimEnd('/', '\\', ' '); //remove any trailing slashes
        }

        private void EnableCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            PathTextBox.ReadOnly = (EnableCheckBox.Checked == false);
            BrowseButton.Enabled = EnableCheckBox.Checked;
            PathTextBox_TextChanged(this, null);
            Theme.Apply(InnerPanel);
        }

        private void PathTextBox_TextChanged(object sender, EventArgs e)
        {
            var ok = Game.CheckGameFolder(PathTextBox.Text);
            ErrorBox.Visible = EnableCheckBox.Checked && (ok == false);
        }

        private void BrowseButton_Click(object sender, EventArgs e)
        {
            var selpath = PathTextBox.Text;
            if (!string.IsNullOrEmpty(selpath))
            {
                Form.FolderBrowserDialog.SelectedPath = selpath;
            }
            if (Form.FolderBrowserDialog.ShowDialog() != DialogResult.OK) return;
            selpath = Form.FolderBrowserDialog.SelectedPath;
            PathTextBox.Text = selpath;
        }

        public override void SetTheme(Theme theme)
        {
            BackColor = theme.ButtonBorder;
        }

    }

}
