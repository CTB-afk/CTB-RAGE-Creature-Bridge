namespace CodeX.Forms.Toolbars
{
    partial class MainToolbar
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainToolbar));
            MainToolStrip = new System.Windows.Forms.ToolStrip();
            NewButton = new System.Windows.Forms.ToolStripSplitButton();
            NewFileButton = new System.Windows.Forms.ToolStripMenuItem();
            NewProjectButton = new System.Windows.Forms.ToolStripMenuItem();
            OpenButton = new System.Windows.Forms.ToolStripSplitButton();
            OpenFilesButton = new System.Windows.Forms.ToolStripMenuItem();
            OpenFolderButton = new System.Windows.Forms.ToolStripMenuItem();
            SaveButton = new System.Windows.Forms.ToolStripButton();
            SaveAllButton = new System.Windows.Forms.ToolStripButton();
            Separator1 = new System.Windows.Forms.ToolStripSeparator();
            MouseSelectButton = new System.Windows.Forms.ToolStripButton();
            SelectionModeButton = new Controls.ToolStripSplitButtonFix();
            SelectionModeListButton = new System.Windows.Forms.ToolStripMenuItem();
            Separator2 = new System.Windows.Forms.ToolStripSeparator();
            MoveButton = new System.Windows.Forms.ToolStripButton();
            RotateButton = new System.Windows.Forms.ToolStripButton();
            ScaleButton = new System.Windows.Forms.ToolStripButton();
            TransformSpaceButton = new System.Windows.Forms.ToolStripSplitButton();
            ObjectSpaceButton = new System.Windows.Forms.ToolStripMenuItem();
            WorldSpaceButton = new System.Windows.Forms.ToolStripMenuItem();
            SnapButton = new Controls.ToolStripSplitButtonFix();
            SnapToGroundButton = new System.Windows.Forms.ToolStripMenuItem();
            SnapToGridButton = new System.Windows.Forms.ToolStripMenuItem();
            SnapToGroundGridButton = new System.Windows.Forms.ToolStripMenuItem();
            Separator3 = new System.Windows.Forms.ToolStripSeparator();
            UndoButton = new System.Windows.Forms.ToolStripSplitButton();
            UndoListButton = new System.Windows.Forms.ToolStripMenuItem();
            RedoButton = new System.Windows.Forms.ToolStripSplitButton();
            RedoListButton = new System.Windows.Forms.ToolStripMenuItem();
            Separator4 = new System.Windows.Forms.ToolStripSeparator();
            ProjectExplorerButton = new System.Windows.Forms.ToolStripButton();
            SelectionInfoButton = new System.Windows.Forms.ToolStripButton();
            ExportWindowButton = new System.Windows.Forms.ToolStripButton();
            TextureEditorButton = new System.Windows.Forms.ToolStripButton();
            PrefabEditorButton = new System.Windows.Forms.ToolStripButton();
            AssetBrowserButton = new System.Windows.Forms.ToolStripButton();
            Separator5 = new System.Windows.Forms.ToolStripSeparator();
            AddItemButton = new System.Windows.Forms.ToolStripButton();
            DeleteItemButton = new System.Windows.Forms.ToolStripButton();
            Separator6 = new System.Windows.Forms.ToolStripSeparator();
            CopyButton = new System.Windows.Forms.ToolStripButton();
            PasteButton = new System.Windows.Forms.ToolStripButton();
            Separator7 = new System.Windows.Forms.ToolStripSeparator();
            CameraModeButton = new System.Windows.Forms.ToolStripSplitButton();
            CameraPerspectiveButton = new System.Windows.Forms.ToolStripMenuItem();
            CameraMapViewButton = new System.Windows.Forms.ToolStripMenuItem();
            CameraOrthographicButton = new System.Windows.Forms.ToolStripMenuItem();
            Separator8 = new System.Windows.Forms.ToolStripSeparator();
            RunSimulationButton = new System.Windows.Forms.ToolStripButton();
            ResetSimulationButton = new System.Windows.Forms.ToolStripButton();
            Separator9 = new System.Windows.Forms.ToolStripSeparator();
            SettingsButton = new System.Windows.Forms.ToolStripButton();
            MainToolStrip.SuspendLayout();
            SuspendLayout();
            // 
            // MainToolStrip
            // 
            MainToolStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { NewButton, OpenButton, SaveButton, SaveAllButton, Separator1, MouseSelectButton, SelectionModeButton, Separator2, MoveButton, RotateButton, ScaleButton, TransformSpaceButton, SnapButton, Separator3, UndoButton, RedoButton, Separator4, ProjectExplorerButton, SelectionInfoButton, ExportWindowButton, TextureEditorButton, PrefabEditorButton, AssetBrowserButton, Separator5, AddItemButton, DeleteItemButton, Separator6, CopyButton, PasteButton, Separator7, CameraModeButton, Separator8, RunSimulationButton, ResetSimulationButton, Separator9, SettingsButton });
            MainToolStrip.Location = new System.Drawing.Point(0, 0);
            MainToolStrip.Name = "MainToolStrip";
            MainToolStrip.Size = new System.Drawing.Size(948, 25);
            MainToolStrip.TabIndex = 0;
            MainToolStrip.Text = "Main Toolbar";
            // 
            // NewButton
            // 
            NewButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            NewButton.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { NewFileButton, NewProjectButton });
            NewButton.Enabled = false;
            NewButton.Image = (System.Drawing.Image)resources.GetObject("NewButton.Image");
            NewButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            NewButton.Name = "NewButton";
            NewButton.Size = new System.Drawing.Size(32, 22);
            NewButton.Text = "New...";
            NewButton.ToolTipText = "New... (Ctrl+N)";
            NewButton.ButtonClick += NewButton_ButtonClick;
            // 
            // NewFileButton
            // 
            NewFileButton.Name = "NewFileButton";
            NewFileButton.Size = new System.Drawing.Size(138, 22);
            NewFileButton.Text = "New File...";
            NewFileButton.Click += NewFileButton_Click;
            // 
            // NewProjectButton
            // 
            NewProjectButton.Name = "NewProjectButton";
            NewProjectButton.Size = new System.Drawing.Size(138, 22);
            NewProjectButton.Text = "New Project";
            NewProjectButton.Click += NewProjectButton_Click;
            // 
            // OpenButton
            // 
            OpenButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            OpenButton.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { OpenFilesButton, OpenFolderButton });
            OpenButton.Image = (System.Drawing.Image)resources.GetObject("OpenButton.Image");
            OpenButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            OpenButton.Name = "OpenButton";
            OpenButton.Size = new System.Drawing.Size(32, 22);
            OpenButton.Text = "Open...";
            OpenButton.ToolTipText = "Open... (Ctrl+O)";
            OpenButton.ButtonClick += OpenButton_ButtonClick;
            // 
            // OpenFilesButton
            // 
            OpenFilesButton.Name = "OpenFilesButton";
            OpenFilesButton.Size = new System.Drawing.Size(148, 22);
            OpenFilesButton.Text = "Open Files...";
            OpenFilesButton.Click += OpenFilesButton_Click;
            // 
            // OpenFolderButton
            // 
            OpenFolderButton.Name = "OpenFolderButton";
            OpenFolderButton.Size = new System.Drawing.Size(148, 22);
            OpenFolderButton.Text = "Open Folder...";
            OpenFolderButton.Click += OpenFolderButton_Click;
            // 
            // SaveButton
            // 
            SaveButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            SaveButton.Enabled = false;
            SaveButton.Image = (System.Drawing.Image)resources.GetObject("SaveButton.Image");
            SaveButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            SaveButton.Name = "SaveButton";
            SaveButton.Size = new System.Drawing.Size(23, 22);
            SaveButton.Text = "Save";
            SaveButton.ToolTipText = "Save (Ctrl+S)";
            SaveButton.Click += SaveButton_Click;
            // 
            // SaveAllButton
            // 
            SaveAllButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            SaveAllButton.Enabled = false;
            SaveAllButton.Image = (System.Drawing.Image)resources.GetObject("SaveAllButton.Image");
            SaveAllButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            SaveAllButton.Name = "SaveAllButton";
            SaveAllButton.Size = new System.Drawing.Size(23, 22);
            SaveAllButton.Text = "Save All";
            SaveAllButton.ToolTipText = "Save All (Ctrl+Shift+S)";
            SaveAllButton.Click += SaveAllButton_Click;
            // 
            // Separator1
            // 
            Separator1.Name = "Separator1";
            Separator1.Size = new System.Drawing.Size(6, 25);
            // 
            // MouseSelectButton
            // 
            MouseSelectButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            MouseSelectButton.Image = (System.Drawing.Image)resources.GetObject("MouseSelectButton.Image");
            MouseSelectButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            MouseSelectButton.Name = "MouseSelectButton";
            MouseSelectButton.Size = new System.Drawing.Size(23, 22);
            MouseSelectButton.Text = "Mouse Select";
            MouseSelectButton.Click += MouseSelectButton_Click;
            // 
            // SelectionModeButton
            // 
            SelectionModeButton.CheckedBorderColor = System.Drawing.SystemColors.MenuHighlight;
            SelectionModeButton.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { SelectionModeListButton });
            SelectionModeButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            SelectionModeButton.Name = "SelectionModeButton";
            SelectionModeButton.Size = new System.Drawing.Size(53, 22);
            SelectionModeButton.Text = "Entity";
            SelectionModeButton.ToolTipText = "Selection Mode";
            SelectionModeButton.ButtonClick += SelectionModeButton_ButtonClick;
            // 
            // SelectionModeListButton
            // 
            SelectionModeListButton.Name = "SelectionModeListButton";
            SelectionModeListButton.Size = new System.Drawing.Size(174, 22);
            SelectionModeListButton.Text = "Selection mode list";
            SelectionModeListButton.Click += SelectionModeListButton_Click;
            // 
            // Separator2
            // 
            Separator2.Name = "Separator2";
            Separator2.Size = new System.Drawing.Size(6, 25);
            // 
            // MoveButton
            // 
            MoveButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            MoveButton.Image = (System.Drawing.Image)resources.GetObject("MoveButton.Image");
            MoveButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            MoveButton.Name = "MoveButton";
            MoveButton.Size = new System.Drawing.Size(23, 22);
            MoveButton.Text = "Move";
            MoveButton.ToolTipText = "Move";
            MoveButton.Click += MoveButton_Click;
            // 
            // RotateButton
            // 
            RotateButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            RotateButton.Image = (System.Drawing.Image)resources.GetObject("RotateButton.Image");
            RotateButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            RotateButton.Name = "RotateButton";
            RotateButton.Size = new System.Drawing.Size(23, 22);
            RotateButton.Text = "Rotate";
            RotateButton.ToolTipText = "Rotate";
            RotateButton.Click += RotateButton_Click;
            // 
            // ScaleButton
            // 
            ScaleButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            ScaleButton.Image = (System.Drawing.Image)resources.GetObject("ScaleButton.Image");
            ScaleButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            ScaleButton.Name = "ScaleButton";
            ScaleButton.Size = new System.Drawing.Size(23, 22);
            ScaleButton.Text = "Scale";
            ScaleButton.ToolTipText = "Scale";
            ScaleButton.Click += ScaleButton_Click;
            // 
            // TransformSpaceButton
            // 
            TransformSpaceButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            TransformSpaceButton.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { ObjectSpaceButton, WorldSpaceButton });
            TransformSpaceButton.Image = (System.Drawing.Image)resources.GetObject("TransformSpaceButton.Image");
            TransformSpaceButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            TransformSpaceButton.Name = "TransformSpaceButton";
            TransformSpaceButton.Size = new System.Drawing.Size(32, 22);
            TransformSpaceButton.Text = "Toggle transform space";
            TransformSpaceButton.ButtonClick += TransformSpaceButton_ButtonClick;
            // 
            // ObjectSpaceButton
            // 
            ObjectSpaceButton.Checked = true;
            ObjectSpaceButton.CheckState = System.Windows.Forms.CheckState.Checked;
            ObjectSpaceButton.Image = (System.Drawing.Image)resources.GetObject("ObjectSpaceButton.Image");
            ObjectSpaceButton.Name = "ObjectSpaceButton";
            ObjectSpaceButton.Size = new System.Drawing.Size(142, 22);
            ObjectSpaceButton.Text = "Object space";
            ObjectSpaceButton.Click += ObjectSpaceButton_Click;
            // 
            // WorldSpaceButton
            // 
            WorldSpaceButton.Image = (System.Drawing.Image)resources.GetObject("WorldSpaceButton.Image");
            WorldSpaceButton.Name = "WorldSpaceButton";
            WorldSpaceButton.Size = new System.Drawing.Size(142, 22);
            WorldSpaceButton.Text = "World space";
            WorldSpaceButton.Click += WorldSpaceButton_Click;
            // 
            // SnapButton
            // 
            SnapButton.CheckedBorderColor = System.Drawing.SystemColors.MenuHighlight;
            SnapButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            SnapButton.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { SnapToGroundButton, SnapToGridButton, SnapToGroundGridButton });
            SnapButton.Enabled = false;
            SnapButton.Image = (System.Drawing.Image)resources.GetObject("SnapButton.Image");
            SnapButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            SnapButton.Name = "SnapButton";
            SnapButton.Size = new System.Drawing.Size(32, 22);
            SnapButton.Text = "Snap to Ground";
            SnapButton.Visible = false;
            SnapButton.ButtonClick += SnapButton_ButtonClick;
            // 
            // SnapToGroundButton
            // 
            SnapToGroundButton.Image = (System.Drawing.Image)resources.GetObject("SnapToGroundButton.Image");
            SnapToGroundButton.Name = "SnapToGroundButton";
            SnapToGroundButton.Size = new System.Drawing.Size(205, 22);
            SnapToGroundButton.Text = "Snap to Ground";
            SnapToGroundButton.Click += SnapToGroundButton_Click;
            // 
            // SnapToGridButton
            // 
            SnapToGridButton.Image = (System.Drawing.Image)resources.GetObject("SnapToGridButton.Image");
            SnapToGridButton.Name = "SnapToGridButton";
            SnapToGridButton.Size = new System.Drawing.Size(205, 22);
            SnapToGridButton.Text = "Snap to Grid";
            SnapToGridButton.Click += SnapToGridButton_Click;
            // 
            // SnapToGroundGridButton
            // 
            SnapToGroundGridButton.Image = (System.Drawing.Image)resources.GetObject("SnapToGroundGridButton.Image");
            SnapToGroundGridButton.Name = "SnapToGroundGridButton";
            SnapToGroundGridButton.Size = new System.Drawing.Size(205, 22);
            SnapToGroundGridButton.Text = "Snap to Grid and Ground";
            SnapToGroundGridButton.Click += SnapToGroundGridButton_Click;
            // 
            // Separator3
            // 
            Separator3.Name = "Separator3";
            Separator3.Size = new System.Drawing.Size(6, 25);
            // 
            // UndoButton
            // 
            UndoButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            UndoButton.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { UndoListButton });
            UndoButton.Enabled = false;
            UndoButton.Image = (System.Drawing.Image)resources.GetObject("UndoButton.Image");
            UndoButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            UndoButton.Name = "UndoButton";
            UndoButton.Size = new System.Drawing.Size(32, 22);
            UndoButton.Text = "Undo";
            UndoButton.ToolTipText = "Undo (Ctrl+Z)";
            UndoButton.ButtonClick += UndoButton_ButtonClick;
            // 
            // UndoListButton
            // 
            UndoListButton.Name = "UndoListButton";
            UndoListButton.Size = new System.Drawing.Size(121, 22);
            UndoListButton.Text = "Undo list";
            UndoListButton.Click += UndoListButton_Click;
            // 
            // RedoButton
            // 
            RedoButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            RedoButton.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { RedoListButton });
            RedoButton.Enabled = false;
            RedoButton.Image = (System.Drawing.Image)resources.GetObject("RedoButton.Image");
            RedoButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            RedoButton.Name = "RedoButton";
            RedoButton.Size = new System.Drawing.Size(32, 22);
            RedoButton.Text = "Redo";
            RedoButton.ToolTipText = "Redo (Ctrl+Y)";
            RedoButton.ButtonClick += RedoButton_ButtonClick;
            // 
            // RedoListButton
            // 
            RedoListButton.Name = "RedoListButton";
            RedoListButton.Size = new System.Drawing.Size(119, 22);
            RedoListButton.Text = "Redo list";
            RedoListButton.Click += RedoListButton_Click;
            // 
            // Separator4
            // 
            Separator4.Name = "Separator4";
            Separator4.Size = new System.Drawing.Size(6, 25);
            // 
            // ProjectExplorerButton
            // 
            ProjectExplorerButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            ProjectExplorerButton.Image = (System.Drawing.Image)resources.GetObject("ProjectExplorerButton.Image");
            ProjectExplorerButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            ProjectExplorerButton.Name = "ProjectExplorerButton";
            ProjectExplorerButton.Size = new System.Drawing.Size(23, 22);
            ProjectExplorerButton.Text = "Project Explorer";
            ProjectExplorerButton.Click += ProjectExplorerButton_Click;
            // 
            // SelectionInfoButton
            // 
            SelectionInfoButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            SelectionInfoButton.Image = (System.Drawing.Image)resources.GetObject("SelectionInfoButton.Image");
            SelectionInfoButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            SelectionInfoButton.Name = "SelectionInfoButton";
            SelectionInfoButton.Size = new System.Drawing.Size(23, 22);
            SelectionInfoButton.Text = "Selection Information";
            SelectionInfoButton.Click += SelectionInfoButton_Click;
            // 
            // ExportWindowButton
            // 
            ExportWindowButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            ExportWindowButton.Image = (System.Drawing.Image)resources.GetObject("ExportWindowButton.Image");
            ExportWindowButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            ExportWindowButton.Name = "ExportWindowButton";
            ExportWindowButton.Size = new System.Drawing.Size(23, 22);
            ExportWindowButton.Text = "Export Selection...";
            ExportWindowButton.Click += ExportWindowButton_Click;
            // 
            // TextureEditorButton
            // 
            TextureEditorButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            TextureEditorButton.Enabled = false;
            TextureEditorButton.Image = (System.Drawing.Image)resources.GetObject("TextureEditorButton.Image");
            TextureEditorButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            TextureEditorButton.Name = "TextureEditorButton";
            TextureEditorButton.Size = new System.Drawing.Size(23, 22);
            TextureEditorButton.Text = "Texture Editor";
            TextureEditorButton.Click += TextureEditorButton_Click;
            // 
            // PrefabEditorButton
            // 
            PrefabEditorButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            PrefabEditorButton.Image = (System.Drawing.Image)resources.GetObject("PrefabEditorButton.Image");
            PrefabEditorButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            PrefabEditorButton.Name = "PrefabEditorButton";
            PrefabEditorButton.Size = new System.Drawing.Size(23, 22);
            PrefabEditorButton.Text = "Prefab Editor";
            PrefabEditorButton.Click += PrefabEditorButton_Click;
            // 
            // AssetBrowserButton
            // 
            AssetBrowserButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            AssetBrowserButton.Image = (System.Drawing.Image)resources.GetObject("AssetBrowserButton.Image");
            AssetBrowserButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            AssetBrowserButton.Name = "AssetBrowserButton";
            AssetBrowserButton.Size = new System.Drawing.Size(23, 22);
            AssetBrowserButton.Text = "Asset Browser";
            AssetBrowserButton.Click += AssetBrowserButton_Click;
            // 
            // Separator5
            // 
            Separator5.Name = "Separator5";
            Separator5.Size = new System.Drawing.Size(6, 25);
            // 
            // AddItemButton
            // 
            AddItemButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            AddItemButton.Image = (System.Drawing.Image)resources.GetObject("AddItemButton.Image");
            AddItemButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            AddItemButton.Name = "AddItemButton";
            AddItemButton.Size = new System.Drawing.Size(23, 22);
            AddItemButton.Text = "Create Objects...";
            AddItemButton.Click += AddItemButton_Click;
            // 
            // DeleteItemButton
            // 
            DeleteItemButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            DeleteItemButton.Image = (System.Drawing.Image)resources.GetObject("DeleteItemButton.Image");
            DeleteItemButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            DeleteItemButton.Name = "DeleteItemButton";
            DeleteItemButton.Size = new System.Drawing.Size(23, 22);
            DeleteItemButton.Text = "Delete Objects...";
            DeleteItemButton.Click += DeleteItemButton_Click;
            // 
            // Separator6
            // 
            Separator6.Name = "Separator6";
            Separator6.Size = new System.Drawing.Size(6, 25);
            // 
            // CopyButton
            // 
            CopyButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            CopyButton.Enabled = false;
            CopyButton.Image = (System.Drawing.Image)resources.GetObject("CopyButton.Image");
            CopyButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            CopyButton.Name = "CopyButton";
            CopyButton.Size = new System.Drawing.Size(23, 22);
            CopyButton.Text = "Copy";
            CopyButton.ToolTipText = "Copy (Ctrl+C)";
            CopyButton.Click += CopyButton_Click;
            // 
            // PasteButton
            // 
            PasteButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            PasteButton.Enabled = false;
            PasteButton.Image = (System.Drawing.Image)resources.GetObject("PasteButton.Image");
            PasteButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            PasteButton.Name = "PasteButton";
            PasteButton.Size = new System.Drawing.Size(23, 22);
            PasteButton.Text = "Paste";
            PasteButton.ToolTipText = "Paste (Ctrl+V)";
            PasteButton.Click += PasteButton_Click;
            // 
            // Separator7
            // 
            Separator7.Name = "Separator7";
            Separator7.Size = new System.Drawing.Size(6, 25);
            // 
            // CameraModeButton
            // 
            CameraModeButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            CameraModeButton.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { CameraPerspectiveButton, CameraMapViewButton, CameraOrthographicButton });
            CameraModeButton.Enabled = false;
            CameraModeButton.Image = (System.Drawing.Image)resources.GetObject("CameraModeButton.Image");
            CameraModeButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            CameraModeButton.Name = "CameraModeButton";
            CameraModeButton.Size = new System.Drawing.Size(32, 22);
            CameraModeButton.Text = "Camera Mode";
            CameraModeButton.Visible = false;
            CameraModeButton.ButtonClick += CameraModeButton_ButtonClick;
            // 
            // CameraPerspectiveButton
            // 
            CameraPerspectiveButton.Checked = true;
            CameraPerspectiveButton.CheckState = System.Windows.Forms.CheckState.Checked;
            CameraPerspectiveButton.Image = (System.Drawing.Image)resources.GetObject("CameraPerspectiveButton.Image");
            CameraPerspectiveButton.Name = "CameraPerspectiveButton";
            CameraPerspectiveButton.Size = new System.Drawing.Size(145, 22);
            CameraPerspectiveButton.Text = "Perspective";
            CameraPerspectiveButton.Click += CameraPerspectiveButton_Click;
            // 
            // CameraMapViewButton
            // 
            CameraMapViewButton.Image = (System.Drawing.Image)resources.GetObject("CameraMapViewButton.Image");
            CameraMapViewButton.Name = "CameraMapViewButton";
            CameraMapViewButton.Size = new System.Drawing.Size(145, 22);
            CameraMapViewButton.Text = "Map View";
            CameraMapViewButton.Click += CameraMapViewButton_Click;
            // 
            // CameraOrthographicButton
            // 
            CameraOrthographicButton.Image = (System.Drawing.Image)resources.GetObject("CameraOrthographicButton.Image");
            CameraOrthographicButton.Name = "CameraOrthographicButton";
            CameraOrthographicButton.Size = new System.Drawing.Size(145, 22);
            CameraOrthographicButton.Text = "Orthographic";
            CameraOrthographicButton.Click += CameraOrthographicButton_Click;
            // 
            // Separator8
            // 
            Separator8.Name = "Separator8";
            Separator8.Size = new System.Drawing.Size(6, 25);
            Separator8.Visible = false;
            // 
            // RunSimulationButton
            // 
            RunSimulationButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            RunSimulationButton.Image = (System.Drawing.Image)resources.GetObject("RunSimulationButton.Image");
            RunSimulationButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            RunSimulationButton.Name = "RunSimulationButton";
            RunSimulationButton.Size = new System.Drawing.Size(23, 22);
            RunSimulationButton.Text = "Run Simulation";
            RunSimulationButton.Click += RunSimulationButton_Click;
            // 
            // ResetSimulationButton
            // 
            ResetSimulationButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            ResetSimulationButton.Image = (System.Drawing.Image)resources.GetObject("ResetSimulationButton.Image");
            ResetSimulationButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            ResetSimulationButton.Name = "ResetSimulationButton";
            ResetSimulationButton.Size = new System.Drawing.Size(23, 22);
            ResetSimulationButton.Text = "Reset Simulation";
            ResetSimulationButton.Click += ResetSimulationButton_Click;
            // 
            // Separator9
            // 
            Separator9.Name = "Separator9";
            Separator9.Size = new System.Drawing.Size(6, 25);
            // 
            // SettingsButton
            // 
            SettingsButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            SettingsButton.Image = (System.Drawing.Image)resources.GetObject("SettingsButton.Image");
            SettingsButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            SettingsButton.Name = "SettingsButton";
            SettingsButton.Size = new System.Drawing.Size(23, 22);
            SettingsButton.Text = "Settings";
            SettingsButton.Click += SettingsButton_Click;
            // 
            // MainToolbar
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            Controls.Add(MainToolStrip);
            Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            Name = "MainToolbar";
            Size = new System.Drawing.Size(948, 141);
            MainToolStrip.ResumeLayout(false);
            MainToolStrip.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.ToolStrip MainToolStrip;
        private System.Windows.Forms.ToolStripSplitButton NewButton;
        private System.Windows.Forms.ToolStripMenuItem NewProjectButton;
        private System.Windows.Forms.ToolStripSplitButton OpenButton;
        private System.Windows.Forms.ToolStripMenuItem OpenFilesButton;
        private System.Windows.Forms.ToolStripMenuItem OpenFolderButton;
        private System.Windows.Forms.ToolStripButton SaveButton;
        private System.Windows.Forms.ToolStripButton SaveAllButton;
        private System.Windows.Forms.ToolStripSeparator Separator1;
        private Controls.ToolStripSplitButtonFix SelectionModeButton;
        private System.Windows.Forms.ToolStripMenuItem SelectionModeListButton;
        private System.Windows.Forms.ToolStripSeparator Separator2;
        private System.Windows.Forms.ToolStripButton MoveButton;
        private System.Windows.Forms.ToolStripButton RotateButton;
        private System.Windows.Forms.ToolStripButton ScaleButton;
        private System.Windows.Forms.ToolStripSplitButton TransformSpaceButton;
        private System.Windows.Forms.ToolStripMenuItem ObjectSpaceButton;
        private System.Windows.Forms.ToolStripMenuItem WorldSpaceButton;
        private Controls.ToolStripSplitButtonFix SnapButton;
        private System.Windows.Forms.ToolStripMenuItem SnapToGroundButton;
        private System.Windows.Forms.ToolStripMenuItem SnapToGridButton;
        private System.Windows.Forms.ToolStripMenuItem SnapToGroundGridButton;
        private System.Windows.Forms.ToolStripSeparator Separator3;
        private System.Windows.Forms.ToolStripSplitButton UndoButton;
        private System.Windows.Forms.ToolStripMenuItem UndoListButton;
        private System.Windows.Forms.ToolStripSplitButton RedoButton;
        private System.Windows.Forms.ToolStripMenuItem RedoListButton;
        private System.Windows.Forms.ToolStripSeparator Separator4;
        private System.Windows.Forms.ToolStripButton SelectionInfoButton;
        private System.Windows.Forms.ToolStripButton ProjectExplorerButton;
        private System.Windows.Forms.ToolStripSeparator Separator5;
        private System.Windows.Forms.ToolStripButton AddItemButton;
        private System.Windows.Forms.ToolStripButton DeleteItemButton;
        private System.Windows.Forms.ToolStripSeparator Separator6;
        private System.Windows.Forms.ToolStripButton CopyButton;
        private System.Windows.Forms.ToolStripButton PasteButton;
        private System.Windows.Forms.ToolStripSeparator Separator7;
        private System.Windows.Forms.ToolStripSplitButton CameraModeButton;
        private System.Windows.Forms.ToolStripMenuItem CameraPerspectiveButton;
        private System.Windows.Forms.ToolStripMenuItem CameraMapViewButton;
        private System.Windows.Forms.ToolStripMenuItem CameraOrthographicButton;
        private System.Windows.Forms.ToolStripSeparator Separator8;
        private System.Windows.Forms.ToolStripButton RunSimulationButton;
        private System.Windows.Forms.ToolStripButton MouseSelectButton;
        private System.Windows.Forms.ToolStripButton ResetSimulationButton;
        private System.Windows.Forms.ToolStripButton TextureEditorButton;
        private System.Windows.Forms.ToolStripButton ExportWindowButton;
        private System.Windows.Forms.ToolStripSeparator Separator9;
        private System.Windows.Forms.ToolStripButton SettingsButton;
        private System.Windows.Forms.ToolStripButton AssetBrowserButton;
        private System.Windows.Forms.ToolStripButton PrefabEditorButton;
        private System.Windows.Forms.ToolStripMenuItem NewFileButton;
    }
}
