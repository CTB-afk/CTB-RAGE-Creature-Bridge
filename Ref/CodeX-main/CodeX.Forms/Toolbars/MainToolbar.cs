using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using CodeX.Core;
using CodeX.Core.Editor;
using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Physics;
using CodeX.Forms.Colours;
using CodeX.Forms.Themes;

namespace CodeX.Forms.Toolbars
{
    public partial class MainToolbar : UserControl
    {
        public SceneForm SceneForm;
        public CodeXCore Core;
        public EditorScene Editor;

        public MainToolbar(SceneForm sceneForm)
        {
            SceneForm = sceneForm;
            Core = sceneForm.Core;

            InitializeComponent();

            Theme.Apply(this);

            CreateHandle();//for some reason handle doesn't get created automatically for this, and later Invoke makes errors!

            Editor = Core.SceneMan.EditorScene as EditorScene;
            Editor.ToolChanged += Editor_ToolChanged;
            Editor.SelectionChanged += Editor_SelectionChanged;
            Editor.MouseSelectChanged += Editor_MouseSelectChanged;
            Editor.SelectionModeChanged += Editor_SelectionModeChanged;
            Editor.UndoRedoStackChanged += Editor_UndoRedoStackChanged;
            Editor.TransformSpaceChanged += Editor_TransformSpaceChanged;
            Editor.SettingsPanelVisibilityChanged += Editor_SettingsPanelVisibilityChanged;
            Editor.AssetBrowserVisibilityChanged += Editor_AssetBrowserVisibilityChanged;
            Editor.PrefabEditorVisibilityChanged += Editor_PrefabEditorVisibilityChanged;
            Editor.CreatePanelVisibilityChanged += Editor_CreatePanelVisibilityChanged;
            Editor.DeletePanelVisibilityChanged += Editor_DeletePanelVisibilityChanged;
            var modes = Editor.GetAvailableSelectionModes();
            MouseSelectButton.Checked = Editor.EnableMouseSelect;
            SelectionModeButton.DropDownItems.Clear();
            foreach (var mode in modes)
            {
                var item = SelectionModeButton.DropDownItems.Add(mode) as ToolStripMenuItem;
                item.Click += SelectionModeListButton_Click;
                if (mode == Editor.SelectionMode)
                {
                    item.Checked = true;
                }
            }
            UndoButton.DropDownItems.Clear();
            RedoButton.DropDownItems.Clear();

            RunSimulationButton.Checked = LevelPhysics.Running.GetBool();

            var useProject = sceneForm.UseProjectPanel;
            ProjectExplorerButton.Visible = useProject;
            NewButton.Visible = useProject;
            OpenButton.Visible = useProject;
            SaveButton.Visible = useProject;
            SaveAllButton.Visible = useProject;
            Separator1.Visible = useProject;
            PrefabEditorButton.Visible = useProject;
            AssetBrowserButton.Visible = useProject;
            AddItemButton.Visible = useProject;
            DeleteItemButton.Visible = useProject;
            Separator5.Visible = useProject;
            CopyButton.Visible = useProject;
            PasteButton.Visible = useProject;
            Separator6.Visible = useProject;
        }


        private void SetMenuColourIcon(ToolStripMenuItem item, Colour colour)
        {
            var c = Color.FromArgb(colour.A, colour.R, colour.G, colour.B);
            var bmp = new Bitmap(16, 16);
            for (var x = 0; x < 16; x++) for (var y = 0; y < 16; y++) bmp.SetPixel(x, y, c);
            item.Image = bmp;
        }


        public ToolStrip GetToolStrip()
        {
            return MainToolStrip;
        }


        public void SetProjectExplorerButtonSelected(bool selected)
        {
            ProjectExplorerButton.Checked = selected;
        }
        public void SetSelectionInfoButtonSelected(bool selected)
        {
            SelectionInfoButton.Checked = selected;
        }
        public void SetExportWindowButtonSelected(bool selected)
        {
            ExportWindowButton.Checked = selected;
        }
        public void SetSaveEnabled(bool save, bool saveAll, string saveText)
        {
            SaveButton.Text = saveText + " (Ctrl+S)";
            SaveButton.ToolTipText = SaveButton.Text;
            SaveButton.Enabled = save;
            SaveAllButton.Enabled = saveAll;
        }
        public void SetNewEnabled(bool enable)
        {
            NewButton.Enabled = enable;
        }

        public void PiecePackLoaded(PiecePack pp)
        {
            UpdateTextureEditorButton(pp?.Piece?.TexturePack);
        }

        private void UpdateTextureEditorButton(TexturePack tp)
        {
            TextureEditorButton.Tag = tp;
            TextureEditorButton.Enabled = (tp != null);
        }

        private void EditorEvent(Action target)
        {
            if (Editor == null) return;
            Invoke(target);
        }
        private void Editor_ToolChanged(object sender, EventArgs e)
        {
            EditorEvent(() =>
            {
                var tool = Editor.Tool;
                MoveButton.Checked = (tool == "Move");
                RotateButton.Checked = (tool == "Rotate");
                ScaleButton.Checked = (tool == "Scale");

            });
        }
        private void Editor_SelectionChanged(object sender, EventArgs e)
        {
            EditorEvent(() =>
            {
                var list = Editor.SelectionItems;
                if (list.Count == 1)
                {
                    var pce = list[0].Piece;
                    UpdateTextureEditorButton(pce?.TexturePack);
                }
                else
                {
                    UpdateTextureEditorButton(null);
                }
            });
        }
        private void Editor_MouseSelectChanged(object sender, EventArgs e)
        {
            EditorEvent(() =>
            {
                MouseSelectButton.Checked = Editor.EnableMouseSelect;
            });
        }
        private void Editor_SelectionModeChanged(object sender, EventArgs e)
        {
            EditorEvent(() =>
            {
                SelectionModeButton.Text = Editor.SelectionMode;
                foreach (var i in SelectionModeButton.DropDownItems)
                {
                    if (i is ToolStripMenuItem item)
                    {
                        item.Checked = (item.Text == Editor.SelectionMode);
                    }
                }
            });
        }
        private void Editor_UndoRedoStackChanged(object sender, EventArgs e)
        {
            EditorEvent(() =>
            {
                var n = 0;
                UndoButton.Enabled = Editor.UndoStack.Count > 0;
                UndoButton.DropDownItems.Clear();
                foreach (var undo in Editor.UndoStack)
                {
                    var item = UndoButton.DropDownItems.Add(undo.UndoText);
                    item.Tag = ++n;
                    item.Click += UndoListButton_Click;
                    if (n >= 10) break;
                }
                n = 0;
                RedoButton.Enabled = Editor.RedoStack.Count > 0;
                RedoButton.DropDownItems.Clear();
                foreach (var redo in Editor.RedoStack)
                {
                    var item = RedoButton.DropDownItems.Add(redo.RedoText);
                    item.Tag = ++n;
                    item.Click += RedoListButton_Click;
                    if (n >= 10) break;
                }
            });
        }
        private void Editor_TransformSpaceChanged(object sender, EventArgs e)
        {
            EditorEvent(() =>
            {
                var space = Editor.TransformSpace;
                switch (space)
                {
                    case EditorTransformSpace.WorldSpace:
                        TransformSpaceButton.Image = WorldSpaceButton.Image;
                        WorldSpaceButton.Checked = true;
                        ObjectSpaceButton.Checked = false;
                        break;
                    case EditorTransformSpace.ObjectSpace:
                        TransformSpaceButton.Image = ObjectSpaceButton.Image;
                        ObjectSpaceButton.Checked = true;
                        WorldSpaceButton.Checked = false;
                        break;
                }
            });
        }
        private void Editor_SettingsPanelVisibilityChanged(object sender, EventArgs e)
        {
            EditorEvent(() =>
            {
                SettingsButton.Checked = Editor.SettingsPanelVisible;
            });
        }
        private void Editor_AssetBrowserVisibilityChanged(object sender, EventArgs e)
        {
            EditorEvent(() =>
            {
                AssetBrowserButton.Checked = Editor.AssetBrowserVisible;
            });
        }
        private void Editor_PrefabEditorVisibilityChanged(object sender, EventArgs e)
        {
            EditorEvent(() =>
            {
                PrefabEditorButton.Checked = Editor.PrefabEditorVisible;
            });
        }
        private void Editor_CreatePanelVisibilityChanged(object sender, EventArgs e)
        {
            EditorEvent(() =>
            {
                AddItemButton.Checked = Editor.CreatePanelVisible;
            });
        }
        private void Editor_DeletePanelVisibilityChanged(object sender, EventArgs e)
        {
            EditorEvent(() =>
            {
                DeleteItemButton.Checked = Editor.DeletePanelVisible;
            });
        }



        private void NewButton_ButtonClick(object sender, EventArgs e)
        {
            Editor?.NewFile();
        }
        private void NewFileButton_Click(object sender, EventArgs e)
        {
            Editor?.NewFile();
        }
        private void NewProjectButton_Click(object sender, EventArgs e)
        {
            Editor?.NewProject();
        }
        private void OpenButton_ButtonClick(object sender, EventArgs e)
        {
            Editor?.OpenFiles();
        }
        private void OpenFilesButton_Click(object sender, EventArgs e)
        {
            Editor?.OpenFiles();
        }
        private void OpenFolderButton_Click(object sender, EventArgs e)
        {
            Editor?.OpenFolder();
        }
        private void SaveButton_Click(object sender, EventArgs e)
        {
            Editor?.Save();
        }
        private void SaveAllButton_Click(object sender, EventArgs e)
        {
            Editor?.SaveAll();
        }
        private void MouseSelectButton_Click(object sender, EventArgs e)
        {
            Editor?.SetMouseSelectEnabled(!MouseSelectButton.Checked);
        }
        private void SelectionModeButton_ButtonClick(object sender, EventArgs e)
        {
            SelectionModeButton.ShowDropDown();
        }
        private void SelectionModeListButton_Click(object sender, EventArgs e)
        {
            Editor?.SetSelectionMode((sender as ToolStripItem)?.Text);
        }
        private void MoveButton_Click(object sender, EventArgs e)
        {
            Editor?.SetTool(MoveButton.Checked ? "Default" : "Move");
        }
        private void RotateButton_Click(object sender, EventArgs e)
        {
            Editor?.SetTool(RotateButton.Checked ? "Default" : "Rotate");
        }
        private void ScaleButton_Click(object sender, EventArgs e)
        {
            Editor?.SetTool(ScaleButton.Checked ? "Default" : "Scale");
        }
        private void TransformSpaceButton_ButtonClick(object sender, EventArgs e)
        {
            Editor?.SetTransformSpace(ObjectSpaceButton.Checked ? "WorldSpace" : "ObjectSpace");
        }
        private void ObjectSpaceButton_Click(object sender, EventArgs e)
        {
            Editor?.SetTransformSpace("ObjectSpace");
        }
        private void WorldSpaceButton_Click(object sender, EventArgs e)
        {
            Editor?.SetTransformSpace("WorldSpace");
        }
        private void SnapButton_ButtonClick(object sender, EventArgs e)
        {

        }
        private void SnapToGroundButton_Click(object sender, EventArgs e)
        {

        }
        private void SnapToGridButton_Click(object sender, EventArgs e)
        {

        }
        private void SnapToGroundGridButton_Click(object sender, EventArgs e)
        {

        }
        private void UndoButton_ButtonClick(object sender, EventArgs e)
        {
            Editor?.Undo();
        }
        private void UndoListButton_Click(object sender, EventArgs e)
        {
            Editor?.Undo((int)(sender as ToolStripDropDownItem)?.Tag);
        }
        private void RedoButton_ButtonClick(object sender, EventArgs e)
        {
            Editor?.Redo();
        }
        private void RedoListButton_Click(object sender, EventArgs e)
        {
            Editor?.Redo((int)(sender as ToolStripDropDownItem)?.Tag);
        }
        private void ProjectExplorerButton_Click(object sender, EventArgs e)
        {
            SceneForm?.ToggleProject();
        }
        private void SelectionInfoButton_Click(object sender, EventArgs e)
        {
            SceneForm?.ToggleInfo();
        }
        private void ExportWindowButton_Click(object sender, EventArgs e)
        {
            SceneForm?.ToggleExport();
        }
        private void TextureEditorButton_Click(object sender, EventArgs e)
        {
            var tp = TextureEditorButton.Tag as TexturePack;
            if (tp != null)
            {
                var frm = new Explorer.TextureForm(null);
                frm.LoadTexturePack(tp, null);
                frm.Show();
            }
        }
        private void AssetBrowserButton_Click(object sender, EventArgs e)
        {
            Editor?.UIInvoke(() =>
            {
                Editor.AssetBrowserVisible = !Editor.AssetBrowserVisible;
            });
        }
        private void PrefabEditorButton_Click(object sender, EventArgs e)
        {
            Editor?.UIInvoke(() =>
            {
                Editor.PrefabEditorVisible = !Editor.PrefabEditorVisible;
            });
        }
        private void AddItemButton_Click(object sender, EventArgs e)
        {
            Editor?.UIInvoke(() =>
            {
                Editor.CreatePanelVisible = !AddItemButton.Checked;
            });
        }
        private void DeleteItemButton_Click(object sender, EventArgs e)
        {
            Editor?.UIInvoke(() =>
            {
                Editor.DeletePanelVisible = !DeleteItemButton.Checked;
            });
        }
        private void CopyButton_Click(object sender, EventArgs e)
        {
            Editor?.Copy();
        }
        private void PasteButton_Click(object sender, EventArgs e)
        {
            Editor?.Paste();
        }
        private void CameraModeButton_ButtonClick(object sender, EventArgs e)
        {

        }
        private void CameraPerspectiveButton_Click(object sender, EventArgs e)
        {

        }
        private void CameraMapViewButton_Click(object sender, EventArgs e)
        {

        }
        private void CameraOrthographicButton_Click(object sender, EventArgs e)
        {

        }
        private void RunSimulationButton_Click(object sender, EventArgs e)
        {
            LevelPhysics.Running.Set(!RunSimulationButton.Checked);
            RunSimulationButton.Checked = LevelPhysics.Running.GetBool();
        }
        private void ResetSimulationButton_Click(object sender, EventArgs e)
        {
            Editor?.ResetPhysics();
        }
        private void SettingsButton_Click(object sender, EventArgs e)
        {
            Editor?.UIInvoke(() =>
            {
                Editor.SettingsPanelVisible = !SettingsButton.Checked;
            });
        }

    }
}
