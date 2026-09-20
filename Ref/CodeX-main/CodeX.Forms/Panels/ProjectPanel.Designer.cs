namespace CodeX.Forms.Panels
{
    partial class ProjectPanel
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

        #region Component Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            MenuStrip = new System.Windows.Forms.MenuStrip();
            FileMenu = new System.Windows.Forms.ToolStripMenuItem();
            FileNewMenu = new System.Windows.Forms.ToolStripMenuItem();
            FileMenuSeparator1 = new System.Windows.Forms.ToolStripSeparator();
            FileOpenMenu = new System.Windows.Forms.ToolStripMenuItem();
            FileOpenFolderMenu = new System.Windows.Forms.ToolStripMenuItem();
            FileMenuSeparator2 = new System.Windows.Forms.ToolStripSeparator();
            FileSaveMenu = new System.Windows.Forms.ToolStripMenuItem();
            FileSaveAsMenu = new System.Windows.Forms.ToolStripMenuItem();
            FileSaveAllMenu = new System.Windows.Forms.ToolStripMenuItem();
            FileMenuSeparator3 = new System.Windows.Forms.ToolStripSeparator();
            FileRemoveMenu = new System.Windows.Forms.ToolStripMenuItem();
            FileMenuSeparator4 = new System.Windows.Forms.ToolStripSeparator();
            FileCloseProjectMenu = new System.Windows.Forms.ToolStripMenuItem();
            EditMenu = new System.Windows.Forms.ToolStripMenuItem();
            ViewMenu = new System.Windows.Forms.ToolStripMenuItem();
            ViewItemPropertiesMenu = new System.Windows.Forms.ToolStripMenuItem();
            ToolsMenu = new System.Windows.Forms.ToolStripMenuItem();
            OptionsMenu = new System.Windows.Forms.ToolStripMenuItem();
            SplitContainer = new System.Windows.Forms.SplitContainer();
            ProjectTree = new Controls.TreeViewFix();
            ItemPropertyGrid = new System.Windows.Forms.PropertyGrid();
            OpenFileDialog = new System.Windows.Forms.OpenFileDialog();
            FolderBrowserDialog = new System.Windows.Forms.FolderBrowserDialog();
            SaveFileDialog = new System.Windows.Forms.SaveFileDialog();
            FileIcons16 = new Utilities.FileIcons(components);
            MenuStrip.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)SplitContainer).BeginInit();
            SplitContainer.Panel1.SuspendLayout();
            SplitContainer.Panel2.SuspendLayout();
            SplitContainer.SuspendLayout();
            SuspendLayout();
            // 
            // MenuStrip
            // 
            MenuStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { FileMenu, EditMenu, ViewMenu, ToolsMenu, OptionsMenu });
            MenuStrip.Location = new System.Drawing.Point(0, 0);
            MenuStrip.Name = "MenuStrip";
            MenuStrip.Size = new System.Drawing.Size(250, 24);
            MenuStrip.TabIndex = 0;
            MenuStrip.Text = "MenuStrip";
            // 
            // FileMenu
            // 
            FileMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { FileNewMenu, FileMenuSeparator1, FileOpenMenu, FileOpenFolderMenu, FileMenuSeparator2, FileSaveMenu, FileSaveAsMenu, FileSaveAllMenu, FileMenuSeparator3, FileRemoveMenu, FileMenuSeparator4, FileCloseProjectMenu });
            FileMenu.Name = "FileMenu";
            FileMenu.Size = new System.Drawing.Size(37, 20);
            FileMenu.Text = "File";
            // 
            // FileNewMenu
            // 
            FileNewMenu.Enabled = false;
            FileNewMenu.Name = "FileNewMenu";
            FileNewMenu.Size = new System.Drawing.Size(148, 22);
            FileNewMenu.Text = "New File...";
            FileNewMenu.Click += FileNewMenu_Click;
            // 
            // FileMenuSeparator1
            // 
            FileMenuSeparator1.Name = "FileMenuSeparator1";
            FileMenuSeparator1.Size = new System.Drawing.Size(145, 6);
            // 
            // FileOpenMenu
            // 
            FileOpenMenu.Name = "FileOpenMenu";
            FileOpenMenu.Size = new System.Drawing.Size(148, 22);
            FileOpenMenu.Text = "Open...";
            FileOpenMenu.Click += FileOpenMenu_Click;
            // 
            // FileOpenFolderMenu
            // 
            FileOpenFolderMenu.Name = "FileOpenFolderMenu";
            FileOpenFolderMenu.Size = new System.Drawing.Size(148, 22);
            FileOpenFolderMenu.Text = "Open Folder...";
            FileOpenFolderMenu.Click += FileOpenFolderMenu_Click;
            // 
            // FileMenuSeparator2
            // 
            FileMenuSeparator2.Name = "FileMenuSeparator2";
            FileMenuSeparator2.Size = new System.Drawing.Size(145, 6);
            // 
            // FileSaveMenu
            // 
            FileSaveMenu.Enabled = false;
            FileSaveMenu.Name = "FileSaveMenu";
            FileSaveMenu.Size = new System.Drawing.Size(148, 22);
            FileSaveMenu.Text = "Save File";
            FileSaveMenu.Click += FileSaveMenu_Click;
            // 
            // FileSaveAsMenu
            // 
            FileSaveAsMenu.Enabled = false;
            FileSaveAsMenu.Name = "FileSaveAsMenu";
            FileSaveAsMenu.Size = new System.Drawing.Size(148, 22);
            FileSaveAsMenu.Text = "Save File As...";
            FileSaveAsMenu.Click += FileSaveAsMenu_Click;
            // 
            // FileSaveAllMenu
            // 
            FileSaveAllMenu.Enabled = false;
            FileSaveAllMenu.Name = "FileSaveAllMenu";
            FileSaveAllMenu.Size = new System.Drawing.Size(148, 22);
            FileSaveAllMenu.Text = "Save All";
            FileSaveAllMenu.Click += FileSaveAllMenu_Click;
            // 
            // FileMenuSeparator3
            // 
            FileMenuSeparator3.Name = "FileMenuSeparator3";
            FileMenuSeparator3.Size = new System.Drawing.Size(145, 6);
            // 
            // FileRemoveMenu
            // 
            FileRemoveMenu.Enabled = false;
            FileRemoveMenu.Name = "FileRemoveMenu";
            FileRemoveMenu.Size = new System.Drawing.Size(148, 22);
            FileRemoveMenu.Text = "Remove File";
            FileRemoveMenu.Click += FileRemoveMenu_Click;
            // 
            // FileMenuSeparator4
            // 
            FileMenuSeparator4.Name = "FileMenuSeparator4";
            FileMenuSeparator4.Size = new System.Drawing.Size(145, 6);
            // 
            // FileCloseProjectMenu
            // 
            FileCloseProjectMenu.Enabled = false;
            FileCloseProjectMenu.Name = "FileCloseProjectMenu";
            FileCloseProjectMenu.Size = new System.Drawing.Size(148, 22);
            FileCloseProjectMenu.Text = "Close Project";
            FileCloseProjectMenu.Click += FileCloseProjectMenu_Click;
            // 
            // EditMenu
            // 
            EditMenu.Enabled = false;
            EditMenu.Name = "EditMenu";
            EditMenu.Size = new System.Drawing.Size(39, 20);
            EditMenu.Text = "Edit";
            EditMenu.Visible = false;
            // 
            // ViewMenu
            // 
            ViewMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { ViewItemPropertiesMenu });
            ViewMenu.Name = "ViewMenu";
            ViewMenu.Size = new System.Drawing.Size(44, 20);
            ViewMenu.Text = "View";
            // 
            // ViewItemPropertiesMenu
            // 
            ViewItemPropertiesMenu.Checked = true;
            ViewItemPropertiesMenu.CheckState = System.Windows.Forms.CheckState.Checked;
            ViewItemPropertiesMenu.Name = "ViewItemPropertiesMenu";
            ViewItemPropertiesMenu.Size = new System.Drawing.Size(154, 22);
            ViewItemPropertiesMenu.Text = "Item Properties";
            ViewItemPropertiesMenu.Click += ViewItemPropertiesMenu_Click;
            // 
            // ToolsMenu
            // 
            ToolsMenu.Enabled = false;
            ToolsMenu.Name = "ToolsMenu";
            ToolsMenu.Size = new System.Drawing.Size(46, 20);
            ToolsMenu.Text = "Tools";
            ToolsMenu.Visible = false;
            // 
            // OptionsMenu
            // 
            OptionsMenu.Enabled = false;
            OptionsMenu.Name = "OptionsMenu";
            OptionsMenu.Size = new System.Drawing.Size(61, 20);
            OptionsMenu.Text = "Options";
            OptionsMenu.Visible = false;
            // 
            // SplitContainer
            // 
            SplitContainer.Dock = System.Windows.Forms.DockStyle.Fill;
            SplitContainer.Location = new System.Drawing.Point(0, 24);
            SplitContainer.Name = "SplitContainer";
            SplitContainer.Orientation = System.Windows.Forms.Orientation.Horizontal;
            // 
            // SplitContainer.Panel1
            // 
            SplitContainer.Panel1.Controls.Add(ProjectTree);
            // 
            // SplitContainer.Panel2
            // 
            SplitContainer.Panel2.Controls.Add(ItemPropertyGrid);
            SplitContainer.Size = new System.Drawing.Size(250, 626);
            SplitContainer.SplitterDistance = 500;
            SplitContainer.TabIndex = 1;
            // 
            // ProjectTree
            // 
            ProjectTree.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            ProjectTree.Dock = System.Windows.Forms.DockStyle.Fill;
            ProjectTree.DrawMode = System.Windows.Forms.TreeViewDrawMode.OwnerDrawText;
            ProjectTree.HideSelection = false;
            ProjectTree.Location = new System.Drawing.Point(0, 0);
            ProjectTree.Name = "ProjectTree";
            ProjectTree.Size = new System.Drawing.Size(250, 500);
            ProjectTree.TabIndex = 0;
            ProjectTree.AfterCollapse += ProjectTree_AfterCollapse;
            ProjectTree.AfterExpand += ProjectTree_AfterExpand;
            ProjectTree.AfterSelect += ProjectTree_AfterSelect;
            // 
            // ItemPropertyGrid
            // 
            ItemPropertyGrid.Dock = System.Windows.Forms.DockStyle.Fill;
            ItemPropertyGrid.HelpVisible = false;
            ItemPropertyGrid.Location = new System.Drawing.Point(0, 0);
            ItemPropertyGrid.Name = "ItemPropertyGrid";
            ItemPropertyGrid.Size = new System.Drawing.Size(250, 122);
            ItemPropertyGrid.TabIndex = 0;
            ItemPropertyGrid.ToolbarVisible = false;
            // 
            // OpenFileDialog
            // 
            OpenFileDialog.Multiselect = true;
            // 
            // ProjectPanel
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            Controls.Add(SplitContainer);
            Controls.Add(MenuStrip);
            DoubleBuffered = true;
            Name = "ProjectPanel";
            Size = new System.Drawing.Size(250, 650);
            MenuStrip.ResumeLayout(false);
            MenuStrip.PerformLayout();
            SplitContainer.Panel1.ResumeLayout(false);
            SplitContainer.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)SplitContainer).EndInit();
            SplitContainer.ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.MenuStrip MenuStrip;
        private System.Windows.Forms.ToolStripMenuItem FileMenu;
        private System.Windows.Forms.ToolStripMenuItem EditMenu;
        private System.Windows.Forms.ToolStripMenuItem ViewMenu;
        private System.Windows.Forms.ToolStripMenuItem ToolsMenu;
        private System.Windows.Forms.SplitContainer SplitContainer;
        private CodeX.Forms.Controls.TreeViewFix ProjectTree;
        private System.Windows.Forms.PropertyGrid ItemPropertyGrid;
        private System.Windows.Forms.ToolStripMenuItem OptionsMenu;
        private System.Windows.Forms.ToolStripMenuItem FileNewMenu;
        private System.Windows.Forms.ToolStripSeparator FileMenuSeparator1;
        private System.Windows.Forms.ToolStripMenuItem FileOpenMenu;
        private System.Windows.Forms.ToolStripMenuItem FileOpenFolderMenu;
        private System.Windows.Forms.ToolStripSeparator FileMenuSeparator2;
        private System.Windows.Forms.ToolStripMenuItem FileSaveMenu;
        private System.Windows.Forms.ToolStripMenuItem FileSaveAsMenu;
        private System.Windows.Forms.ToolStripMenuItem FileSaveAllMenu;
        private System.Windows.Forms.ToolStripSeparator FileMenuSeparator3;
        private System.Windows.Forms.ToolStripMenuItem FileCloseProjectMenu;
        private System.Windows.Forms.ToolStripMenuItem ViewItemPropertiesMenu;
        private System.Windows.Forms.OpenFileDialog OpenFileDialog;
        private System.Windows.Forms.FolderBrowserDialog FolderBrowserDialog;
        private System.Windows.Forms.SaveFileDialog SaveFileDialog;
        private Utilities.FileIcons FileIcons16;
        private System.Windows.Forms.ToolStripMenuItem FileRemoveMenu;
        private System.Windows.Forms.ToolStripSeparator FileMenuSeparator4;
    }
}
