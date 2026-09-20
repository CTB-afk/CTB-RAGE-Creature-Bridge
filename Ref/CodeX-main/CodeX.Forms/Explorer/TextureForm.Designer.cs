namespace CodeX.Forms.Explorer
{
    partial class TextureForm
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(TextureForm));
            MainStatusBar = new System.Windows.Forms.StatusStrip();
            StatusLabel = new System.Windows.Forms.ToolStripStatusLabel();
            MainToolbar = new System.Windows.Forms.ToolStrip();
            ToolbarNewButton = new System.Windows.Forms.ToolStripSplitButton();
            ToolbarOpenButton = new System.Windows.Forms.ToolStripSplitButton();
            ToolbarSaveButton = new System.Windows.Forms.ToolStripSplitButton();
            ToolbarSaveMenu = new System.Windows.Forms.ToolStripMenuItem();
            ToolbarSaveAsMenu = new System.Windows.Forms.ToolStripMenuItem();
            ToolbarSaveTextureAsMenu = new System.Windows.Forms.ToolStripMenuItem();
            ToolbarSaveAllTexturesMenu = new System.Windows.Forms.ToolStripMenuItem();
            ToolbarSaveSelectedButton = new System.Windows.Forms.ToolStripButton();
            toolStripSeparator1 = new System.Windows.Forms.ToolStripSeparator();
            ToolbarAddButton = new System.Windows.Forms.ToolStripButton();
            ToolbarRemoveButton = new System.Windows.Forms.ToolStripButton();
            ToolbarReplaceButton = new System.Windows.Forms.ToolStripButton();
            MainMenu = new System.Windows.Forms.MenuStrip();
            FileMenu = new System.Windows.Forms.ToolStripMenuItem();
            FileSaveMenu = new System.Windows.Forms.ToolStripMenuItem();
            FileSaveAsMenu = new System.Windows.Forms.ToolStripMenuItem();
            FileSaveTextureAsMenu = new System.Windows.Forms.ToolStripMenuItem();
            FileSaveAllTexturesMenu = new System.Windows.Forms.ToolStripMenuItem();
            EditMenu = new System.Windows.Forms.ToolStripMenuItem();
            EditAddMenu = new System.Windows.Forms.ToolStripMenuItem();
            EditRemoveMenu = new System.Windows.Forms.ToolStripMenuItem();
            EditReplaceMenu = new System.Windows.Forms.ToolStripMenuItem();
            ViewMenu = new System.Windows.Forms.ToolStripMenuItem();
            ViewZoomMenu = new System.Windows.Forms.ToolStripMenuItem();
            ViewZoomFillMenu = new System.Windows.Forms.ToolStripMenuItem();
            ViewZoom100Menu = new System.Windows.Forms.ToolStripMenuItem();
            ViewZoom200Menu = new System.Windows.Forms.ToolStripMenuItem();
            ViewZoom400Menu = new System.Windows.Forms.ToolStripMenuItem();
            OptionsMenu = new System.Windows.Forms.ToolStripMenuItem();
            OptionsGammaCorrectionMenu = new System.Windows.Forms.ToolStripMenuItem();
            SaveDDSFileDialog = new System.Windows.Forms.SaveFileDialog();
            FolderBrowserDialog = new System.Windows.Forms.FolderBrowserDialog();
            OpenImageFileDialog = new System.Windows.Forms.OpenFileDialog();
            SavePackFileDialog = new System.Windows.Forms.SaveFileDialog();
            MainSplitContainer = new System.Windows.Forms.SplitContainer();
            TexturesListView = new System.Windows.Forms.ListView();
            TextureNameColumnHeader = new System.Windows.Forms.ColumnHeader();
            TextureSizeColumnHeader = new System.Windows.Forms.ColumnHeader();
            label5 = new System.Windows.Forms.Label();
            SelTextureNameTextBox = new System.Windows.Forms.TextBox();
            TextureTabControl = new System.Windows.Forms.TabControl();
            TextureTabPage = new System.Windows.Forms.TabPage();
            SelTextureMaskCombo = new System.Windows.Forms.ComboBox();
            SelTextureMipCombo = new System.Windows.Forms.ComboBox();
            SelTextureSliceCombo = new System.Windows.Forms.ComboBox();
            SelTextureSliceLabel = new System.Windows.Forms.Label();
            label3 = new System.Windows.Forms.Label();
            SelTextureZoomCombo = new System.Windows.Forms.ComboBox();
            SelTexturePanel = new Themes.ThemePanel();
            SelTexturePictureBox = new System.Windows.Forms.PictureBox();
            SelTextureMipLabel = new System.Windows.Forms.Label();
            label4 = new System.Windows.Forms.Label();
            DetailsTabPage = new System.Windows.Forms.TabPage();
            DetailsPropertyGrid = new System.Windows.Forms.PropertyGrid();
            MainStatusBar.SuspendLayout();
            MainToolbar.SuspendLayout();
            MainMenu.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)MainSplitContainer).BeginInit();
            MainSplitContainer.Panel1.SuspendLayout();
            MainSplitContainer.Panel2.SuspendLayout();
            MainSplitContainer.SuspendLayout();
            TextureTabControl.SuspendLayout();
            TextureTabPage.SuspendLayout();
            SelTexturePanel.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)SelTexturePictureBox).BeginInit();
            DetailsTabPage.SuspendLayout();
            SuspendLayout();
            // 
            // MainStatusBar
            // 
            MainStatusBar.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { StatusLabel });
            MainStatusBar.Location = new System.Drawing.Point(0, 707);
            MainStatusBar.Name = "MainStatusBar";
            MainStatusBar.Padding = new System.Windows.Forms.Padding(1, 0, 16, 0);
            MainStatusBar.Size = new System.Drawing.Size(1008, 22);
            MainStatusBar.TabIndex = 5;
            // 
            // StatusLabel
            // 
            StatusLabel.Name = "StatusLabel";
            StatusLabel.Size = new System.Drawing.Size(991, 17);
            StatusLabel.Spring = true;
            StatusLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // MainToolbar
            // 
            MainToolbar.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { ToolbarNewButton, ToolbarOpenButton, ToolbarSaveButton, ToolbarSaveSelectedButton, toolStripSeparator1, ToolbarAddButton, ToolbarRemoveButton, ToolbarReplaceButton });
            MainToolbar.Location = new System.Drawing.Point(0, 24);
            MainToolbar.Name = "MainToolbar";
            MainToolbar.Size = new System.Drawing.Size(1008, 25);
            MainToolbar.TabIndex = 4;
            MainToolbar.Text = "toolStrip1";
            // 
            // ToolbarNewButton
            // 
            ToolbarNewButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            ToolbarNewButton.Enabled = false;
            ToolbarNewButton.Image = (System.Drawing.Image)resources.GetObject("ToolbarNewButton.Image");
            ToolbarNewButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            ToolbarNewButton.Name = "ToolbarNewButton";
            ToolbarNewButton.Size = new System.Drawing.Size(32, 22);
            ToolbarNewButton.Text = "New Texture Pack";
            // 
            // ToolbarOpenButton
            // 
            ToolbarOpenButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            ToolbarOpenButton.Enabled = false;
            ToolbarOpenButton.Image = (System.Drawing.Image)resources.GetObject("ToolbarOpenButton.Image");
            ToolbarOpenButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            ToolbarOpenButton.Name = "ToolbarOpenButton";
            ToolbarOpenButton.Size = new System.Drawing.Size(32, 22);
            ToolbarOpenButton.Text = "Open Texture Pack...";
            // 
            // ToolbarSaveButton
            // 
            ToolbarSaveButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            ToolbarSaveButton.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { ToolbarSaveMenu, ToolbarSaveAsMenu, ToolbarSaveTextureAsMenu, ToolbarSaveAllTexturesMenu });
            ToolbarSaveButton.Image = (System.Drawing.Image)resources.GetObject("ToolbarSaveButton.Image");
            ToolbarSaveButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            ToolbarSaveButton.Name = "ToolbarSaveButton";
            ToolbarSaveButton.Size = new System.Drawing.Size(32, 22);
            ToolbarSaveButton.Text = "Save Texture Pack";
            ToolbarSaveButton.ButtonClick += ToolbarSaveButton_ButtonClick;
            // 
            // ToolbarSaveMenu
            // 
            ToolbarSaveMenu.Image = (System.Drawing.Image)resources.GetObject("ToolbarSaveMenu.Image");
            ToolbarSaveMenu.Name = "ToolbarSaveMenu";
            ToolbarSaveMenu.Size = new System.Drawing.Size(192, 22);
            ToolbarSaveMenu.Text = "Save Texture Pack";
            ToolbarSaveMenu.Click += ToolbarSaveMenu_Click;
            // 
            // ToolbarSaveAsMenu
            // 
            ToolbarSaveAsMenu.Name = "ToolbarSaveAsMenu";
            ToolbarSaveAsMenu.Size = new System.Drawing.Size(192, 22);
            ToolbarSaveAsMenu.Text = "Save Texture Pack As...";
            ToolbarSaveAsMenu.Click += ToolbarSaveAsMenu_Click;
            // 
            // ToolbarSaveTextureAsMenu
            // 
            ToolbarSaveTextureAsMenu.Name = "ToolbarSaveTextureAsMenu";
            ToolbarSaveTextureAsMenu.Size = new System.Drawing.Size(192, 22);
            ToolbarSaveTextureAsMenu.Text = "Save Texture As...";
            ToolbarSaveTextureAsMenu.Click += ToolbarSaveTextureAsMenu_Click;
            // 
            // ToolbarSaveAllTexturesMenu
            // 
            ToolbarSaveAllTexturesMenu.Image = (System.Drawing.Image)resources.GetObject("ToolbarSaveAllTexturesMenu.Image");
            ToolbarSaveAllTexturesMenu.Name = "ToolbarSaveAllTexturesMenu";
            ToolbarSaveAllTexturesMenu.Size = new System.Drawing.Size(192, 22);
            ToolbarSaveAllTexturesMenu.Text = "Save All Textures...";
            ToolbarSaveAllTexturesMenu.Click += ToolbarSaveAllTexturesMenu_Click;
            // 
            // ToolbarSaveSelectedButton
            // 
            ToolbarSaveSelectedButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            ToolbarSaveSelectedButton.Image = (System.Drawing.Image)resources.GetObject("ToolbarSaveSelectedButton.Image");
            ToolbarSaveSelectedButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            ToolbarSaveSelectedButton.Name = "ToolbarSaveSelectedButton";
            ToolbarSaveSelectedButton.Size = new System.Drawing.Size(23, 22);
            ToolbarSaveSelectedButton.Text = "Save Selected Texture As...";
            ToolbarSaveSelectedButton.Click += ToolbarSaveSelectedButton_Click;
            // 
            // toolStripSeparator1
            // 
            toolStripSeparator1.Name = "toolStripSeparator1";
            toolStripSeparator1.Size = new System.Drawing.Size(6, 25);
            // 
            // ToolbarAddButton
            // 
            ToolbarAddButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            ToolbarAddButton.Image = (System.Drawing.Image)resources.GetObject("ToolbarAddButton.Image");
            ToolbarAddButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            ToolbarAddButton.Name = "ToolbarAddButton";
            ToolbarAddButton.Size = new System.Drawing.Size(23, 22);
            ToolbarAddButton.Text = "Add Textures...";
            ToolbarAddButton.Click += ToolbarAddButton_Click;
            // 
            // ToolbarRemoveButton
            // 
            ToolbarRemoveButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            ToolbarRemoveButton.Image = (System.Drawing.Image)resources.GetObject("ToolbarRemoveButton.Image");
            ToolbarRemoveButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            ToolbarRemoveButton.Name = "ToolbarRemoveButton";
            ToolbarRemoveButton.Size = new System.Drawing.Size(23, 22);
            ToolbarRemoveButton.Text = "Remove Selected Texture";
            ToolbarRemoveButton.Click += ToolbarRemoveButton_Click;
            // 
            // ToolbarReplaceButton
            // 
            ToolbarReplaceButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            ToolbarReplaceButton.Image = (System.Drawing.Image)resources.GetObject("ToolbarReplaceButton.Image");
            ToolbarReplaceButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            ToolbarReplaceButton.Name = "ToolbarReplaceButton";
            ToolbarReplaceButton.Size = new System.Drawing.Size(23, 22);
            ToolbarReplaceButton.Text = "Replace Selected Texture...";
            ToolbarReplaceButton.Click += ToolbarReplaceButton_Click;
            // 
            // MainMenu
            // 
            MainMenu.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { FileMenu, EditMenu, ViewMenu, OptionsMenu });
            MainMenu.Location = new System.Drawing.Point(0, 0);
            MainMenu.Name = "MainMenu";
            MainMenu.Padding = new System.Windows.Forms.Padding(7, 2, 0, 2);
            MainMenu.Size = new System.Drawing.Size(1008, 24);
            MainMenu.TabIndex = 3;
            MainMenu.Text = "menuStrip1";
            // 
            // FileMenu
            // 
            FileMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { FileSaveMenu, FileSaveAsMenu, FileSaveTextureAsMenu, FileSaveAllTexturesMenu });
            FileMenu.Name = "FileMenu";
            FileMenu.Size = new System.Drawing.Size(37, 20);
            FileMenu.Text = "File";
            // 
            // FileSaveMenu
            // 
            FileSaveMenu.Image = (System.Drawing.Image)resources.GetObject("FileSaveMenu.Image");
            FileSaveMenu.Name = "FileSaveMenu";
            FileSaveMenu.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.S;
            FileSaveMenu.Size = new System.Drawing.Size(242, 22);
            FileSaveMenu.Text = "Save Texture Pack";
            FileSaveMenu.Click += FileSaveMenu_Click;
            // 
            // FileSaveAsMenu
            // 
            FileSaveAsMenu.Name = "FileSaveAsMenu";
            FileSaveAsMenu.Size = new System.Drawing.Size(242, 22);
            FileSaveAsMenu.Text = "Save Texture Pack As...";
            FileSaveAsMenu.Click += FileSaveAsMenu_Click;
            // 
            // FileSaveTextureAsMenu
            // 
            FileSaveTextureAsMenu.Name = "FileSaveTextureAsMenu";
            FileSaveTextureAsMenu.Size = new System.Drawing.Size(242, 22);
            FileSaveTextureAsMenu.Text = "Save Texture As...";
            FileSaveTextureAsMenu.Click += FileSaveTextureAsMenu_Click;
            // 
            // FileSaveAllTexturesMenu
            // 
            FileSaveAllTexturesMenu.Image = (System.Drawing.Image)resources.GetObject("FileSaveAllTexturesMenu.Image");
            FileSaveAllTexturesMenu.Name = "FileSaveAllTexturesMenu";
            FileSaveAllTexturesMenu.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.S;
            FileSaveAllTexturesMenu.Size = new System.Drawing.Size(242, 22);
            FileSaveAllTexturesMenu.Text = "Save All Textures...";
            FileSaveAllTexturesMenu.Click += FileSaveAllTexturesMenu_Click;
            // 
            // EditMenu
            // 
            EditMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { EditAddMenu, EditRemoveMenu, EditReplaceMenu });
            EditMenu.Name = "EditMenu";
            EditMenu.Size = new System.Drawing.Size(39, 20);
            EditMenu.Text = "Edit";
            // 
            // EditAddMenu
            // 
            EditAddMenu.Name = "EditAddMenu";
            EditAddMenu.Size = new System.Drawing.Size(212, 22);
            EditAddMenu.Text = "Add Textures...";
            EditAddMenu.Click += EditAddMenu_Click;
            // 
            // EditRemoveMenu
            // 
            EditRemoveMenu.Name = "EditRemoveMenu";
            EditRemoveMenu.Size = new System.Drawing.Size(212, 22);
            EditRemoveMenu.Text = "Remove Selected Texture";
            EditRemoveMenu.Click += EditRemoveMenu_Click;
            // 
            // EditReplaceMenu
            // 
            EditReplaceMenu.Name = "EditReplaceMenu";
            EditReplaceMenu.Size = new System.Drawing.Size(212, 22);
            EditReplaceMenu.Text = "Replace Selected Texture...";
            EditReplaceMenu.Click += EditReplaceMenu_Click;
            // 
            // ViewMenu
            // 
            ViewMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { ViewZoomMenu });
            ViewMenu.Name = "ViewMenu";
            ViewMenu.Size = new System.Drawing.Size(44, 20);
            ViewMenu.Text = "View";
            // 
            // ViewZoomMenu
            // 
            ViewZoomMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { ViewZoomFillMenu, ViewZoom100Menu, ViewZoom200Menu, ViewZoom400Menu });
            ViewZoomMenu.Name = "ViewZoomMenu";
            ViewZoomMenu.Size = new System.Drawing.Size(106, 22);
            ViewZoomMenu.Text = "Zoom";
            // 
            // ViewZoomFillMenu
            // 
            ViewZoomFillMenu.Name = "ViewZoomFillMenu";
            ViewZoomFillMenu.Size = new System.Drawing.Size(102, 22);
            ViewZoomFillMenu.Text = "Fill";
            ViewZoomFillMenu.Click += ViewZoomFillMenu_Click;
            // 
            // ViewZoom100Menu
            // 
            ViewZoom100Menu.Name = "ViewZoom100Menu";
            ViewZoom100Menu.Size = new System.Drawing.Size(102, 22);
            ViewZoom100Menu.Text = "100%";
            ViewZoom100Menu.Click += ViewZoom100Menu_Click;
            // 
            // ViewZoom200Menu
            // 
            ViewZoom200Menu.Name = "ViewZoom200Menu";
            ViewZoom200Menu.Size = new System.Drawing.Size(102, 22);
            ViewZoom200Menu.Text = "200%";
            ViewZoom200Menu.Click += ViewZoom200Menu_Click;
            // 
            // ViewZoom400Menu
            // 
            ViewZoom400Menu.Name = "ViewZoom400Menu";
            ViewZoom400Menu.Size = new System.Drawing.Size(102, 22);
            ViewZoom400Menu.Text = "400%";
            ViewZoom400Menu.Click += ViewZoom400Menu_Click;
            // 
            // OptionsMenu
            // 
            OptionsMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { OptionsGammaCorrectionMenu });
            OptionsMenu.Name = "OptionsMenu";
            OptionsMenu.Size = new System.Drawing.Size(61, 20);
            OptionsMenu.Text = "Options";
            // 
            // OptionsGammaCorrectionMenu
            // 
            OptionsGammaCorrectionMenu.Checked = true;
            OptionsGammaCorrectionMenu.CheckState = System.Windows.Forms.CheckState.Checked;
            OptionsGammaCorrectionMenu.Name = "OptionsGammaCorrectionMenu";
            OptionsGammaCorrectionMenu.Size = new System.Drawing.Size(205, 22);
            OptionsGammaCorrectionMenu.Text = "sRGB Gamma Correction";
            OptionsGammaCorrectionMenu.Click += OptionsGammaCorrectionMenu_Click;
            // 
            // SaveDDSFileDialog
            // 
            SaveDDSFileDialog.Filter = "DDS files|*.dds|All files|*.*";
            // 
            // OpenImageFileDialog
            // 
            OpenImageFileDialog.Filter = "Supported formats|*.dds;*.png;*.jpg;*.gif;*.bmp|All files|*.*";
            // 
            // SavePackFileDialog
            // 
            SavePackFileDialog.Filter = "All files|*.*";
            // 
            // MainSplitContainer
            // 
            MainSplitContainer.Dock = System.Windows.Forms.DockStyle.Fill;
            MainSplitContainer.Location = new System.Drawing.Point(0, 49);
            MainSplitContainer.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            MainSplitContainer.Name = "MainSplitContainer";
            // 
            // MainSplitContainer.Panel1
            // 
            MainSplitContainer.Panel1.Controls.Add(TexturesListView);
            // 
            // MainSplitContainer.Panel2
            // 
            MainSplitContainer.Panel2.Controls.Add(label5);
            MainSplitContainer.Panel2.Controls.Add(SelTextureNameTextBox);
            MainSplitContainer.Panel2.Controls.Add(TextureTabControl);
            MainSplitContainer.Size = new System.Drawing.Size(1008, 658);
            MainSplitContainer.SplitterDistance = 306;
            MainSplitContainer.SplitterWidth = 5;
            MainSplitContainer.TabIndex = 6;
            // 
            // TexturesListView
            // 
            TexturesListView.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            TexturesListView.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] { TextureNameColumnHeader, TextureSizeColumnHeader });
            TexturesListView.FullRowSelect = true;
            TexturesListView.Location = new System.Drawing.Point(4, 3);
            TexturesListView.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            TexturesListView.Name = "TexturesListView";
            TexturesListView.ShowItemToolTips = true;
            TexturesListView.Size = new System.Drawing.Size(298, 651);
            TexturesListView.TabIndex = 0;
            TexturesListView.UseCompatibleStateImageBehavior = false;
            TexturesListView.View = System.Windows.Forms.View.Details;
            TexturesListView.SelectedIndexChanged += TexturesListView_SelectedIndexChanged;
            // 
            // TextureNameColumnHeader
            // 
            TextureNameColumnHeader.Text = "Name";
            TextureNameColumnHeader.Width = 185;
            // 
            // TextureSizeColumnHeader
            // 
            TextureSizeColumnHeader.Text = "Size";
            TextureSizeColumnHeader.Width = 90;
            // 
            // label5
            // 
            label5.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            label5.AutoSize = true;
            label5.Location = new System.Drawing.Point(324, 5);
            label5.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            label5.Name = "label5";
            label5.Size = new System.Drawing.Size(42, 15);
            label5.TabIndex = 50;
            label5.Text = "Name:";
            // 
            // SelTextureNameTextBox
            // 
            SelTextureNameTextBox.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            SelTextureNameTextBox.Location = new System.Drawing.Point(375, 1);
            SelTextureNameTextBox.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            SelTextureNameTextBox.Name = "SelTextureNameTextBox";
            SelTextureNameTextBox.Size = new System.Drawing.Size(316, 23);
            SelTextureNameTextBox.TabIndex = 46;
            SelTextureNameTextBox.TextChanged += SelTextureNameTextBox_TextChanged;
            // 
            // TextureTabControl
            // 
            TextureTabControl.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            TextureTabControl.Controls.Add(TextureTabPage);
            TextureTabControl.Controls.Add(DetailsTabPage);
            TextureTabControl.Location = new System.Drawing.Point(4, 3);
            TextureTabControl.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            TextureTabControl.Name = "TextureTabControl";
            TextureTabControl.SelectedIndex = 0;
            TextureTabControl.Size = new System.Drawing.Size(690, 651);
            TextureTabControl.TabIndex = 0;
            // 
            // TextureTabPage
            // 
            TextureTabPage.Controls.Add(SelTextureMaskCombo);
            TextureTabPage.Controls.Add(SelTextureMipCombo);
            TextureTabPage.Controls.Add(SelTextureSliceCombo);
            TextureTabPage.Controls.Add(SelTextureSliceLabel);
            TextureTabPage.Controls.Add(label3);
            TextureTabPage.Controls.Add(SelTextureZoomCombo);
            TextureTabPage.Controls.Add(SelTexturePanel);
            TextureTabPage.Controls.Add(SelTextureMipLabel);
            TextureTabPage.Controls.Add(label4);
            TextureTabPage.Location = new System.Drawing.Point(4, 24);
            TextureTabPage.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            TextureTabPage.Name = "TextureTabPage";
            TextureTabPage.Padding = new System.Windows.Forms.Padding(4, 3, 4, 3);
            TextureTabPage.Size = new System.Drawing.Size(682, 623);
            TextureTabPage.TabIndex = 0;
            TextureTabPage.Text = "Texture";
            TextureTabPage.UseVisualStyleBackColor = true;
            // 
            // SelTextureMaskCombo
            // 
            SelTextureMaskCombo.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
            SelTextureMaskCombo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            SelTextureMaskCombo.FormattingEnabled = true;
            SelTextureMaskCombo.Items.AddRange(new object[] { "RGBA", "RGB", "R", "G", "B", "A" });
            SelTextureMaskCombo.Location = new System.Drawing.Point(515, 594);
            SelTextureMaskCombo.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            SelTextureMaskCombo.Name = "SelTextureMaskCombo";
            SelTextureMaskCombo.Size = new System.Drawing.Size(68, 23);
            SelTextureMaskCombo.TabIndex = 60;
            SelTextureMaskCombo.SelectedIndexChanged += SelTextureMaskCombo_SelectedIndexChanged;
            // 
            // SelTextureMipCombo
            // 
            SelTextureMipCombo.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
            SelTextureMipCombo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            SelTextureMipCombo.FormattingEnabled = true;
            SelTextureMipCombo.Location = new System.Drawing.Point(218, 594);
            SelTextureMipCombo.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            SelTextureMipCombo.Name = "SelTextureMipCombo";
            SelTextureMipCombo.Size = new System.Drawing.Size(119, 23);
            SelTextureMipCombo.TabIndex = 59;
            SelTextureMipCombo.SelectedIndexChanged += SelTextureMipCombo_SelectedIndexChanged;
            // 
            // SelTextureSliceCombo
            // 
            SelTextureSliceCombo.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
            SelTextureSliceCombo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            SelTextureSliceCombo.FormattingEnabled = true;
            SelTextureSliceCombo.Location = new System.Drawing.Point(58, 594);
            SelTextureSliceCombo.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            SelTextureSliceCombo.Name = "SelTextureSliceCombo";
            SelTextureSliceCombo.Size = new System.Drawing.Size(68, 23);
            SelTextureSliceCombo.TabIndex = 58;
            SelTextureSliceCombo.SelectedIndexChanged += SelTextureSliceCombo_SelectedIndexChanged;
            // 
            // SelTextureSliceLabel
            // 
            SelTextureSliceLabel.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
            SelTextureSliceLabel.AutoSize = true;
            SelTextureSliceLabel.ForeColor = System.Drawing.Color.Black;
            SelTextureSliceLabel.Location = new System.Drawing.Point(134, 597);
            SelTextureSliceLabel.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            SelTextureSliceLabel.Name = "SelTextureSliceLabel";
            SelTextureSliceLabel.Size = new System.Drawing.Size(13, 15);
            SelTextureSliceLabel.TabIndex = 57;
            SelTextureSliceLabel.Text = "0";
            // 
            // label3
            // 
            label3.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
            label3.AutoSize = true;
            label3.ForeColor = System.Drawing.Color.Black;
            label3.Location = new System.Drawing.Point(13, 597);
            label3.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            label3.Name = "label3";
            label3.Size = new System.Drawing.Size(34, 15);
            label3.TabIndex = 55;
            label3.Text = "Slice:";
            // 
            // SelTextureZoomCombo
            // 
            SelTextureZoomCombo.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
            SelTextureZoomCombo.FormattingEnabled = true;
            SelTextureZoomCombo.Items.AddRange(new object[] { "Fill", "100%", "200%" });
            SelTextureZoomCombo.Location = new System.Drawing.Point(603, 594);
            SelTextureZoomCombo.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            SelTextureZoomCombo.Name = "SelTextureZoomCombo";
            SelTextureZoomCombo.Size = new System.Drawing.Size(70, 23);
            SelTextureZoomCombo.TabIndex = 53;
            SelTextureZoomCombo.Text = "Fill";
            SelTextureZoomCombo.TextChanged += SelTextureZoomCombo_TextChanged;
            // 
            // SelTexturePanel
            // 
            SelTexturePanel.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            SelTexturePanel.AutoScroll = true;
            SelTexturePanel.BackColor = System.Drawing.Color.DarkGray;
            SelTexturePanel.BackgroundImage = (System.Drawing.Image)resources.GetObject("SelTexturePanel.BackgroundImage");
            SelTexturePanel.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            SelTexturePanel.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            SelTexturePanel.Controls.Add(SelTexturePictureBox);
            SelTexturePanel.Location = new System.Drawing.Point(7, 7);
            SelTexturePanel.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            SelTexturePanel.Name = "SelTexturePanel";
            SelTexturePanel.Size = new System.Drawing.Size(668, 579);
            SelTexturePanel.TabIndex = 52;
            // 
            // SelTexturePictureBox
            // 
            SelTexturePictureBox.BackColor = System.Drawing.Color.Transparent;
            SelTexturePictureBox.Location = new System.Drawing.Point(0, 0);
            SelTexturePictureBox.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            SelTexturePictureBox.Name = "SelTexturePictureBox";
            SelTexturePictureBox.Size = new System.Drawing.Size(133, 96);
            SelTexturePictureBox.SizeMode = System.Windows.Forms.PictureBoxSizeMode.AutoSize;
            SelTexturePictureBox.TabIndex = 45;
            SelTexturePictureBox.TabStop = false;
            // 
            // SelTextureMipLabel
            // 
            SelTextureMipLabel.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
            SelTextureMipLabel.AutoSize = true;
            SelTextureMipLabel.ForeColor = System.Drawing.Color.Black;
            SelTextureMipLabel.Location = new System.Drawing.Point(345, 597);
            SelTextureMipLabel.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            SelTextureMipLabel.Name = "SelTextureMipLabel";
            SelTextureMipLabel.Size = new System.Drawing.Size(13, 15);
            SelTextureMipLabel.TabIndex = 51;
            SelTextureMipLabel.Text = "0";
            // 
            // label4
            // 
            label4.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
            label4.AutoSize = true;
            label4.ForeColor = System.Drawing.Color.Black;
            label4.Location = new System.Drawing.Point(180, 597);
            label4.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            label4.Name = "label4";
            label4.Size = new System.Drawing.Size(31, 15);
            label4.TabIndex = 47;
            label4.Text = "Mip:";
            // 
            // DetailsTabPage
            // 
            DetailsTabPage.Controls.Add(DetailsPropertyGrid);
            DetailsTabPage.Location = new System.Drawing.Point(4, 24);
            DetailsTabPage.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            DetailsTabPage.Name = "DetailsTabPage";
            DetailsTabPage.Padding = new System.Windows.Forms.Padding(4, 3, 4, 3);
            DetailsTabPage.Size = new System.Drawing.Size(799, 724);
            DetailsTabPage.TabIndex = 1;
            DetailsTabPage.Text = "Details";
            DetailsTabPage.UseVisualStyleBackColor = true;
            // 
            // DetailsPropertyGrid
            // 
            DetailsPropertyGrid.Dock = System.Windows.Forms.DockStyle.Fill;
            DetailsPropertyGrid.HelpVisible = false;
            DetailsPropertyGrid.Location = new System.Drawing.Point(4, 3);
            DetailsPropertyGrid.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            DetailsPropertyGrid.Name = "DetailsPropertyGrid";
            DetailsPropertyGrid.Size = new System.Drawing.Size(791, 718);
            DetailsPropertyGrid.TabIndex = 1;
            // 
            // TextureForm
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(1008, 729);
            Controls.Add(MainSplitContainer);
            Controls.Add(MainStatusBar);
            Controls.Add(MainToolbar);
            Controls.Add(MainMenu);
            Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
            Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            Name = "TextureForm";
            Text = "TextureForm";
            MainStatusBar.ResumeLayout(false);
            MainStatusBar.PerformLayout();
            MainToolbar.ResumeLayout(false);
            MainToolbar.PerformLayout();
            MainMenu.ResumeLayout(false);
            MainMenu.PerformLayout();
            MainSplitContainer.Panel1.ResumeLayout(false);
            MainSplitContainer.Panel2.ResumeLayout(false);
            MainSplitContainer.Panel2.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)MainSplitContainer).EndInit();
            MainSplitContainer.ResumeLayout(false);
            TextureTabControl.ResumeLayout(false);
            TextureTabPage.ResumeLayout(false);
            TextureTabPage.PerformLayout();
            SelTexturePanel.ResumeLayout(false);
            SelTexturePanel.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)SelTexturePictureBox).EndInit();
            DetailsTabPage.ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.StatusStrip MainStatusBar;
        private System.Windows.Forms.ToolStripStatusLabel StatusLabel;
        private System.Windows.Forms.ToolStrip MainToolbar;
        private System.Windows.Forms.ToolStripSplitButton ToolbarNewButton;
        private System.Windows.Forms.ToolStripSplitButton ToolbarOpenButton;
        private System.Windows.Forms.ToolStripSplitButton ToolbarSaveButton;
        private System.Windows.Forms.ToolStripMenuItem ToolbarSaveMenu;
        private System.Windows.Forms.ToolStripMenuItem ToolbarSaveAsMenu;
        private System.Windows.Forms.ToolStripMenuItem ToolbarSaveTextureAsMenu;
        private System.Windows.Forms.ToolStripMenuItem ToolbarSaveAllTexturesMenu;
        private System.Windows.Forms.MenuStrip MainMenu;
        private System.Windows.Forms.ToolStripMenuItem FileMenu;
        private System.Windows.Forms.ToolStripMenuItem FileSaveMenu;
        private System.Windows.Forms.ToolStripMenuItem FileSaveAsMenu;
        private System.Windows.Forms.ToolStripMenuItem FileSaveTextureAsMenu;
        private System.Windows.Forms.ToolStripMenuItem FileSaveAllTexturesMenu;
        private System.Windows.Forms.ToolStripMenuItem EditMenu;
        private System.Windows.Forms.ToolStripMenuItem ViewMenu;
        private System.Windows.Forms.SaveFileDialog SaveDDSFileDialog;
        private System.Windows.Forms.FolderBrowserDialog FolderBrowserDialog;
        private System.Windows.Forms.OpenFileDialog OpenImageFileDialog;
        private System.Windows.Forms.SaveFileDialog SavePackFileDialog;
        private System.Windows.Forms.SplitContainer MainSplitContainer;
        private System.Windows.Forms.ListView TexturesListView;
        private System.Windows.Forms.ColumnHeader TextureNameColumnHeader;
        private System.Windows.Forms.ColumnHeader TextureSizeColumnHeader;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.TextBox SelTextureNameTextBox;
        private System.Windows.Forms.TabControl TextureTabControl;
        private System.Windows.Forms.TabPage TextureTabPage;
        private System.Windows.Forms.ComboBox SelTextureZoomCombo;
        private CodeX.Forms.Themes.ThemePanel SelTexturePanel;
        private System.Windows.Forms.PictureBox SelTexturePictureBox;
        private System.Windows.Forms.Label SelTextureMipLabel;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.TabPage DetailsTabPage;
        private System.Windows.Forms.PropertyGrid DetailsPropertyGrid;
        private System.Windows.Forms.Label SelTextureSliceLabel;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.ComboBox SelTextureSliceCombo;
        private System.Windows.Forms.ComboBox SelTextureMipCombo;
        private System.Windows.Forms.ComboBox SelTextureMaskCombo;
        private System.Windows.Forms.ToolStripSeparator toolStripSeparator1;
        private System.Windows.Forms.ToolStripButton ToolbarAddButton;
        private System.Windows.Forms.ToolStripButton ToolbarRemoveButton;
        private System.Windows.Forms.ToolStripButton ToolbarReplaceButton;
        private System.Windows.Forms.ToolStripButton ToolbarSaveSelectedButton;
        private System.Windows.Forms.ToolStripMenuItem EditAddMenu;
        private System.Windows.Forms.ToolStripMenuItem EditRemoveMenu;
        private System.Windows.Forms.ToolStripMenuItem EditReplaceMenu;
        private System.Windows.Forms.ToolStripMenuItem ViewZoomMenu;
        private System.Windows.Forms.ToolStripMenuItem ViewZoomFillMenu;
        private System.Windows.Forms.ToolStripMenuItem ViewZoom100Menu;
        private System.Windows.Forms.ToolStripMenuItem ViewZoom200Menu;
        private System.Windows.Forms.ToolStripMenuItem ViewZoom400Menu;
        private System.Windows.Forms.ToolStripMenuItem OptionsMenu;
        private System.Windows.Forms.ToolStripMenuItem OptionsGammaCorrectionMenu;
    }
}