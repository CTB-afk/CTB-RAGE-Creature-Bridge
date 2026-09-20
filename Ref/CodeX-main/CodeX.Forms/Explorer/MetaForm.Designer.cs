namespace CodeX.Forms.Explorer
{
    partial class MetaForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MetaForm));
            MainMenu = new System.Windows.Forms.MenuStrip();
            FileMenu = new System.Windows.Forms.ToolStripMenuItem();
            FileNewMenu = new System.Windows.Forms.ToolStripMenuItem();
            FileOpenMenu = new System.Windows.Forms.ToolStripMenuItem();
            FileSaveMenu = new System.Windows.Forms.ToolStripMenuItem();
            FileSaveAsMenu = new System.Windows.Forms.ToolStripMenuItem();
            toolStripSeparator1 = new System.Windows.Forms.ToolStripSeparator();
            FileCloseMenu = new System.Windows.Forms.ToolStripMenuItem();
            EditMenu = new System.Windows.Forms.ToolStripMenuItem();
            wIPToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            ViewMenu = new System.Windows.Forms.ToolStripMenuItem();
            wIPToolStripMenuItem1 = new System.Windows.Forms.ToolStripMenuItem();
            MainToolbar = new System.Windows.Forms.ToolStrip();
            NewButton = new System.Windows.Forms.ToolStripSplitButton();
            OpenButton = new System.Windows.Forms.ToolStripSplitButton();
            SaveButton = new System.Windows.Forms.ToolStripSplitButton();
            MainStatusStrip = new System.Windows.Forms.StatusStrip();
            StatusLabel = new System.Windows.Forms.ToolStripStatusLabel();
            MainTabControl = new System.Windows.Forms.TabControl();
            TextTabPage = new System.Windows.Forms.TabPage();
            MainTextBox = new Controls.FCTB.FastColoredTextBox();
            DetailsTabPage = new System.Windows.Forms.TabPage();
            DetailsPropertyGrid = new System.Windows.Forms.PropertyGrid();
            OpenFileDialog = new System.Windows.Forms.OpenFileDialog();
            SaveFileDialog = new System.Windows.Forms.SaveFileDialog();
            MainMenu.SuspendLayout();
            MainToolbar.SuspendLayout();
            MainStatusStrip.SuspendLayout();
            MainTabControl.SuspendLayout();
            TextTabPage.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)MainTextBox).BeginInit();
            DetailsTabPage.SuspendLayout();
            SuspendLayout();
            // 
            // MainMenu
            // 
            MainMenu.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { FileMenu, EditMenu, ViewMenu });
            MainMenu.Location = new System.Drawing.Point(0, 0);
            MainMenu.Name = "MainMenu";
            MainMenu.Padding = new System.Windows.Forms.Padding(7, 2, 0, 2);
            MainMenu.Size = new System.Drawing.Size(985, 24);
            MainMenu.TabIndex = 6;
            MainMenu.Text = "Main Menu";
            // 
            // FileMenu
            // 
            FileMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { FileNewMenu, FileOpenMenu, FileSaveMenu, FileSaveAsMenu, toolStripSeparator1, FileCloseMenu });
            FileMenu.Name = "FileMenu";
            FileMenu.Size = new System.Drawing.Size(37, 20);
            FileMenu.Text = "File";
            // 
            // FileNewMenu
            // 
            FileNewMenu.Name = "FileNewMenu";
            FileNewMenu.Size = new System.Drawing.Size(145, 22);
            FileNewMenu.Text = "New";
            FileNewMenu.Click += FileNewMenu_Click;
            // 
            // FileOpenMenu
            // 
            FileOpenMenu.Name = "FileOpenMenu";
            FileOpenMenu.Size = new System.Drawing.Size(145, 22);
            FileOpenMenu.Text = "Open...";
            FileOpenMenu.Click += FileOpenMenu_Click;
            // 
            // FileSaveMenu
            // 
            FileSaveMenu.Name = "FileSaveMenu";
            FileSaveMenu.Size = new System.Drawing.Size(145, 22);
            FileSaveMenu.Text = "Save";
            FileSaveMenu.Click += FileSaveMenu_Click;
            // 
            // FileSaveAsMenu
            // 
            FileSaveAsMenu.Name = "FileSaveAsMenu";
            FileSaveAsMenu.Size = new System.Drawing.Size(145, 22);
            FileSaveAsMenu.Text = "Save As...";
            FileSaveAsMenu.Click += FileSaveAsMenu_Click;
            // 
            // toolStripSeparator1
            // 
            toolStripSeparator1.Name = "toolStripSeparator1";
            toolStripSeparator1.Size = new System.Drawing.Size(142, 6);
            // 
            // FileCloseMenu
            // 
            FileCloseMenu.Name = "FileCloseMenu";
            FileCloseMenu.ShortcutKeys = System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.F4;
            FileCloseMenu.Size = new System.Drawing.Size(145, 22);
            FileCloseMenu.Text = "Close";
            FileCloseMenu.Click += FileCloseMenu_Click;
            // 
            // EditMenu
            // 
            EditMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { wIPToolStripMenuItem });
            EditMenu.Enabled = false;
            EditMenu.Name = "EditMenu";
            EditMenu.Size = new System.Drawing.Size(39, 20);
            EditMenu.Text = "Edit";
            // 
            // wIPToolStripMenuItem
            // 
            wIPToolStripMenuItem.Name = "wIPToolStripMenuItem";
            wIPToolStripMenuItem.Size = new System.Drawing.Size(106, 22);
            wIPToolStripMenuItem.Text = "[WIP!]";
            // 
            // ViewMenu
            // 
            ViewMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { wIPToolStripMenuItem1 });
            ViewMenu.Enabled = false;
            ViewMenu.Name = "ViewMenu";
            ViewMenu.Size = new System.Drawing.Size(44, 20);
            ViewMenu.Text = "View";
            // 
            // wIPToolStripMenuItem1
            // 
            wIPToolStripMenuItem1.Name = "wIPToolStripMenuItem1";
            wIPToolStripMenuItem1.Size = new System.Drawing.Size(106, 22);
            wIPToolStripMenuItem1.Text = "[WIP!]";
            // 
            // MainToolbar
            // 
            MainToolbar.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { NewButton, OpenButton, SaveButton });
            MainToolbar.Location = new System.Drawing.Point(0, 24);
            MainToolbar.Name = "MainToolbar";
            MainToolbar.Size = new System.Drawing.Size(985, 25);
            MainToolbar.TabIndex = 7;
            MainToolbar.Text = "Main Toolbar";
            // 
            // NewButton
            // 
            NewButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            NewButton.Image = (System.Drawing.Image)resources.GetObject("NewButton.Image");
            NewButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            NewButton.Name = "NewButton";
            NewButton.Size = new System.Drawing.Size(32, 22);
            NewButton.Text = "New...";
            NewButton.ButtonClick += NewButton_ButtonClick;
            // 
            // OpenButton
            // 
            OpenButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            OpenButton.Image = (System.Drawing.Image)resources.GetObject("OpenButton.Image");
            OpenButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            OpenButton.Name = "OpenButton";
            OpenButton.Size = new System.Drawing.Size(32, 22);
            OpenButton.Text = "Open...";
            OpenButton.ButtonClick += OpenButton_ButtonClick;
            // 
            // SaveButton
            // 
            SaveButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            SaveButton.Image = (System.Drawing.Image)resources.GetObject("SaveButton.Image");
            SaveButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            SaveButton.Name = "SaveButton";
            SaveButton.Size = new System.Drawing.Size(32, 22);
            SaveButton.Text = "Save";
            SaveButton.ButtonClick += SaveButton_ButtonClick;
            // 
            // MainStatusStrip
            // 
            MainStatusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { StatusLabel });
            MainStatusStrip.Location = new System.Drawing.Point(0, 625);
            MainStatusStrip.Name = "MainStatusStrip";
            MainStatusStrip.Padding = new System.Windows.Forms.Padding(1, 0, 16, 0);
            MainStatusStrip.Size = new System.Drawing.Size(985, 22);
            MainStatusStrip.TabIndex = 8;
            MainStatusStrip.Text = "Main Status Strip";
            // 
            // StatusLabel
            // 
            StatusLabel.Name = "StatusLabel";
            StatusLabel.Size = new System.Drawing.Size(968, 17);
            StatusLabel.Spring = true;
            StatusLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // MainTabControl
            // 
            MainTabControl.Controls.Add(TextTabPage);
            MainTabControl.Controls.Add(DetailsTabPage);
            MainTabControl.Dock = System.Windows.Forms.DockStyle.Fill;
            MainTabControl.Location = new System.Drawing.Point(0, 49);
            MainTabControl.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            MainTabControl.Name = "MainTabControl";
            MainTabControl.SelectedIndex = 0;
            MainTabControl.Size = new System.Drawing.Size(985, 576);
            MainTabControl.TabIndex = 9;
            // 
            // TextTabPage
            // 
            TextTabPage.Controls.Add(MainTextBox);
            TextTabPage.Location = new System.Drawing.Point(4, 24);
            TextTabPage.Margin = new System.Windows.Forms.Padding(0);
            TextTabPage.Name = "TextTabPage";
            TextTabPage.Size = new System.Drawing.Size(977, 548);
            TextTabPage.TabIndex = 0;
            TextTabPage.Text = "Text";
            TextTabPage.UseVisualStyleBackColor = true;
            // 
            // MainTextBox
            // 
            MainTextBox.AutoCompleteBracketsList = new char[] { '(', ')', '{', '}', '[', ']', '"', '"', '\'', '\'' };
            MainTextBox.AutoIndentCharsPatterns = "^\\s*[\\w\\.]+(\\s\\w+)?\\s*(?<range>=)\\s*(?<range>[^;=]+);\n^\\s*(case|default)\\s*[^:]*(?<range>:)\\s*(?<range>[^;]+);";
            MainTextBox.AutoScrollMinSize = new System.Drawing.Size(27, 14);
            MainTextBox.BackBrush = null;
            MainTextBox.CharHeight = 14;
            MainTextBox.CharWidth = 8;
            MainTextBox.Cursor = System.Windows.Forms.Cursors.IBeam;
            MainTextBox.DefaultMarkerSize = 8;
            MainTextBox.DisabledColor = System.Drawing.Color.FromArgb(100, 180, 180, 180);
            MainTextBox.Dock = System.Windows.Forms.DockStyle.Fill;
            MainTextBox.Font = new System.Drawing.Font("Courier New", 9.75F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point);
            MainTextBox.IsReplaceMode = false;
            MainTextBox.Location = new System.Drawing.Point(0, 0);
            MainTextBox.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            MainTextBox.Name = "MainTextBox";
            MainTextBox.Paddings = new System.Windows.Forms.Padding(0);
            MainTextBox.SelectionColor = System.Drawing.Color.FromArgb(60, 0, 0, 255);
            MainTextBox.ServiceColors = (CodeX.Forms.Controls.FCTB.ServiceColors)resources.GetObject("MainTextBox.ServiceColors");
            MainTextBox.Size = new System.Drawing.Size(977, 548);
            MainTextBox.TabIndex = 0;
            MainTextBox.Zoom = 100;
            MainTextBox.TextChanged += MainTextBox_TextChanged;
            MainTextBox.VisibleRangeChangedDelayed += MainTextBox_VisibleRangeChangedDelayed;
            // 
            // DetailsTabPage
            // 
            DetailsTabPage.Controls.Add(DetailsPropertyGrid);
            DetailsTabPage.Location = new System.Drawing.Point(4, 24);
            DetailsTabPage.Margin = new System.Windows.Forms.Padding(0);
            DetailsTabPage.Name = "DetailsTabPage";
            DetailsTabPage.Size = new System.Drawing.Size(977, 548);
            DetailsTabPage.TabIndex = 1;
            DetailsTabPage.Text = "Details";
            DetailsTabPage.UseVisualStyleBackColor = true;
            // 
            // DetailsPropertyGrid
            // 
            DetailsPropertyGrid.Dock = System.Windows.Forms.DockStyle.Fill;
            DetailsPropertyGrid.HelpVisible = false;
            DetailsPropertyGrid.Location = new System.Drawing.Point(0, 0);
            DetailsPropertyGrid.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            DetailsPropertyGrid.Name = "DetailsPropertyGrid";
            DetailsPropertyGrid.Size = new System.Drawing.Size(977, 548);
            DetailsPropertyGrid.TabIndex = 0;
            // 
            // OpenFileDialog
            // 
            OpenFileDialog.AddExtension = false;
            OpenFileDialog.Filter = "XML files|*.xml|All files|*.*";
            OpenFileDialog.SupportMultiDottedExtensions = true;
            // 
            // SaveFileDialog
            // 
            SaveFileDialog.AddExtension = false;
            SaveFileDialog.Filter = "XML files|*.xml|All files|*.*";
            SaveFileDialog.SupportMultiDottedExtensions = true;
            // 
            // MetaForm
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(985, 647);
            Controls.Add(MainTabControl);
            Controls.Add(MainStatusStrip);
            Controls.Add(MainToolbar);
            Controls.Add(MainMenu);
            Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
            Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            Name = "MetaForm";
            Text = "MetaForm";
            FormClosing += MetaForm_FormClosing;
            MainMenu.ResumeLayout(false);
            MainMenu.PerformLayout();
            MainToolbar.ResumeLayout(false);
            MainToolbar.PerformLayout();
            MainStatusStrip.ResumeLayout(false);
            MainStatusStrip.PerformLayout();
            MainTabControl.ResumeLayout(false);
            TextTabPage.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)MainTextBox).EndInit();
            DetailsTabPage.ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.MenuStrip MainMenu;
        private System.Windows.Forms.ToolStripMenuItem FileMenu;
        private System.Windows.Forms.ToolStripMenuItem FileNewMenu;
        private System.Windows.Forms.ToolStripMenuItem FileOpenMenu;
        private System.Windows.Forms.ToolStripMenuItem FileSaveMenu;
        private System.Windows.Forms.ToolStripMenuItem FileSaveAsMenu;
        private System.Windows.Forms.ToolStripSeparator toolStripSeparator1;
        private System.Windows.Forms.ToolStripMenuItem FileCloseMenu;
        private System.Windows.Forms.ToolStripMenuItem EditMenu;
        private System.Windows.Forms.ToolStripMenuItem wIPToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem ViewMenu;
        private System.Windows.Forms.ToolStripMenuItem wIPToolStripMenuItem1;
        private System.Windows.Forms.ToolStrip MainToolbar;
        private System.Windows.Forms.ToolStripSplitButton NewButton;
        private System.Windows.Forms.ToolStripSplitButton OpenButton;
        private System.Windows.Forms.ToolStripSplitButton SaveButton;
        private System.Windows.Forms.StatusStrip MainStatusStrip;
        private System.Windows.Forms.ToolStripStatusLabel StatusLabel;
        private System.Windows.Forms.TabControl MainTabControl;
        private System.Windows.Forms.TabPage TextTabPage;
        private System.Windows.Forms.TabPage DetailsTabPage;
        private System.Windows.Forms.PropertyGrid DetailsPropertyGrid;
        private CodeX.Forms.Controls.FCTB.FastColoredTextBox MainTextBox;
        private System.Windows.Forms.OpenFileDialog OpenFileDialog;
        private System.Windows.Forms.SaveFileDialog SaveFileDialog;
    }
}