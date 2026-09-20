using CodeX.Core.Editor;
using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Forms.Themes;
using CodeX.Forms.Utilities;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CodeX.Forms.Panels
{
    public partial class ProjectPanel : UserControl
    {
        public SceneForm SceneForm;
        public EditorScene Editor;
        public ProjectManager ProjectMan;
        public ProjectItem[] SelectedItems;
        private Dictionary<object, TreeNode> ItemNodeLookup = new();
        private List<TreeNode> SelectedNodesTemp = new();
        private List<ProjectItem> SelectedItemsTemp = new();
        private Dictionary<string, bool> FolderExpandStatus = new();
        private List<ProjectItem> UnAddedItems = new();//items in a world selection that aren't added to the project

        public bool IsConfirmQuitRequired
        {
            get
            {
                return (ProjectMan.Project != null);
            }
        }


        public ProjectPanel(SceneForm sceneForm)
        {
            InitializeComponent();
            ProjectTree.ImageList = FileIcons16.Icons;
            Theme.Apply(this);
            SceneForm = sceneForm;
            Editor = SceneForm.Editor;
            ProjectMan = Editor.ProjectMan;
            ProjectMan.OnAction += ProjectMan_OnAction;
            ProjectMan.OnSelectionChanged += ProjectMan_OnSelectionChanged;
            ProjectMan.OnSelectionModified += ProjectMan_OnSelectionModified;
        }

        private void ProjectMan_OnAction(ProjectAction action)
        {
            if (InvokeRequired) { BeginInvoke(() => ProjectMan_OnAction(action)); return; };
            switch (action)
            {
                case ProjectAction.GameChanged: SelectItems(null); RefreshProjectUI(); break;
                case ProjectAction.OpenFiles: OpenFiles(); break;
                case ProjectAction.OpenFolder: OpenFolder(); break;
                case ProjectAction.SaveFiles: SaveFiles(false); break;
                case ProjectAction.SaveFilesAs: SaveFiles(true); break;
                case ProjectAction.SaveAll: SaveAll(); break;
                case ProjectAction.NewFile: NewFile(); break;
                case ProjectAction.NewProject: NewProject(); break;
            }
        }
        private void ProjectMan_OnSelectionChanged(ProjectItem[] selection)
        {
            if (InvokeRequired) { BeginInvoke(() => ProjectMan_OnSelectionChanged(selection)); return; };
            SelectItems(selection);
        }
        private void ProjectMan_OnSelectionModified(ProjectItem[] selection)
        {
            if (InvokeRequired) { BeginInvoke(() => ProjectMan_OnSelectionModified(selection)); return; };
            RefreshProjectUI();//items were added to the project when this happens, so need to update
            SelectItems(selection);//expand the selection if something was added
        }

        private void OpenFiles()
        {
            if (OpenFileDialog.ShowDialog() != DialogResult.OK) return;
            Open(OpenFileDialog.FileNames);
        }
        private void OpenFolder()
        {
            if (FolderBrowserDialog.ShowDialog() != DialogResult.OK) return;
            Open(Directory.GetFiles(FolderBrowserDialog.SelectedPath, "*", SearchOption.AllDirectories));
        }
        private void Open(params string[] files)
        {
            if (files == null) return;
            if (Visible == false) SceneForm.ToggleProject();

            //try to open a project file if one was given - TODO: make this a choice?
            foreach (var file in files)
            {
                if (Path.GetExtension(file) == ".cxproj")
                {
                    OpenProject(file);
                    return;
                }
            }


            var path = PathUtil.GetCommonFolder(files);
            var project = ProjectMan.Project;
            if (project == null)
            {
                ProjectMan.CreateProject(path);
            }
            else if (string.IsNullOrEmpty(project.Path))
            {
                ProjectMan.SetProjectPath(path);//project has no path, so just use this one
            }
            else if (string.Compare(path, project.Path, StringComparison.OrdinalIgnoreCase) != 0)
            {
                var commonPath = PathUtil.GetCommonFolder(new[] { path, project.Path });
                if ((string.IsNullOrEmpty(commonPath) == false) && string.IsNullOrEmpty(project.File))
                {
                    ProjectMan.SetProjectPath(commonPath);//use this path if project isn't saved yet
                }
                else
                {
                    //some files will have to be displayed as "external" to the project
                }
            }


            foreach (var file in files)
            {
                ProjectMan.AddFileToProject(file);
            }


            RefreshProjectUI();
        }
        private void OpenProject(string file)
        {
            if (!CloseProject()) return;
            //TODO: load project file and items

            RefreshProjectUI();
        }
        private bool CloseProject()
        {
            if (ProjectMan.Project == null) return true;
            if (MessageBoxEx.Show(SceneForm, "Are you sure you want to close the current project?\nAll changes will be lost!", "Confirm close project", MessageBoxButtons.YesNo) != DialogResult.Yes) return false;

            ProjectMan.UnloadProject();
            Editor.UIInvoke(Editor.ClearUndoHistory);//bad to clear editor history from this winforms thread! so defer to main thread
            SelectedItems = null;
            UnAddedItems.Clear();
            FolderExpandStatus.Clear();
            RefreshProjectUI();
            RefreshItemUI();
            return true;
        }
        private void RemoveSelectedItems()
        {
            if (MessageBoxEx.Show(SceneForm, "Are you sure you want to remove the selected files from the project?\nAll changes to those files will be lost!", "Confirm remove selected files", MessageBoxButtons.YesNo) != DialogResult.Yes) return;

            if (SelectedItems == null) return;
            foreach (var item in SelectedItems)
            {
                ProjectMan.RemoveItemFromProject(item);
            }
            SelectedItems = null;
            Editor.UIInvoke(Editor.ClearSelection);//make sure to do this on main thread
            RefreshProjectUI();
            RefreshItemUI();
        }

        private void SaveFiles(bool saveAs)
        {
            var items = new List<ProjectItem>();
            items.AddRange(UnAddedItems);
            if (SelectedItems != null) items.AddRange(SelectedItems);
            if (items.Count == 0) return;//nothing to save!

            foreach (var item in items)
            {
                Save(item, saveAs);
            }

            foreach (var item in UnAddedItems)//add any unadded items to the project after saving
            {
                ProjectMan.AddItemToProject(item);
            }
            UnAddedItems.Clear();

            RefreshProjectUI();
        }
        private void SaveAll()
        {
            if (ProjectMan.Project == null) return;//nothing to save! //TODO: also save unadded items?

            foreach (var item in ProjectMan.Project.Items)
            {
                if (item.ChangesPending == false) continue;//only save changed files here
                Save(item, false);
            }

            RefreshProjectUI();
        }
        private void Save(ProjectItem item, bool saveAs)
        {
            if (item == null) return;
            if (item.FilePack == null) return;

            var filePath = item.FilePath;
            if (string.IsNullOrEmpty(filePath)) saveAs = true;//TODO: auto-choose project folder?

            if (saveAs)
            {
                SaveFileDialog.InitialDirectory = ProjectMan.Project?.Path;
                SaveFileDialog.FileName = string.IsNullOrEmpty(filePath) ? item.Name : filePath;
                if (SaveFileDialog.ShowDialog() != DialogResult.OK) return;
                filePath = SaveFileDialog.FileName;
            }
            if (string.IsNullOrEmpty(filePath)) return;

            item.EditorObject?.PreSaveUpdate();

            try
            {
                var data = item.FilePack.Save();
                if (data == null) throw new Exception("Unable to pack file.");

                if (File.Exists(filePath))
                {
                    //TODO: save backup of original file?
                }

                File.WriteAllBytes(filePath, data);

                item.FileSaved(filePath);
            }
            catch (Exception ex)
            {
                MessageBoxEx.Show(SceneForm, $"There was an error saving the file:\n{filePath}\n{ex}");
            }

        }

        private void NewFile()
        {
            //determine which file type to create, the folder and the file name

            var type = (FileCreateInfo)null;
            var name = "new";
            var path = ProjectMan.Project?.Path ?? FolderBrowserDialog.SelectedPath ?? "";
            var types = ProjectMan.Game?.FileManager?.CreateInfos;
            if ((types == null) || (types.Count == 0))
            {
                MessageBoxEx.Show(SceneForm, "Unable to create new file: No file types currently available!\nPlease load a compatible game first.");
                return;
            }
            var form = new Form()
            {
                Width = 450,
                Height = 270,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                Text = "Create New File...",
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false
            };
            var label1 = new Label() { Left = 20, Top = 22, Width = 80, Height = 20, Text = "File type:", };
            var typeListBox = new ListBox() { Left = 100, Top = 20, Width = 300, Height = 100 };
            var label2 = new Label() { Left = 20, Top = 122, Width = 80, Height = 20, Text = "Folder:" };
            var pathTextBox = new TextBox() { Left = 100, Top = 120, Width = 265, Text = path };
            var browseButton = new Button() { Left = 370, Top = 120, Width = 30, Text = "..." };
            var label3 = new Label() { Left = 20, Top = 152, Width = 80, Height = 20, Text = "File name:" };
            var nameTextBox = new TextBox() { Left = 100, Top = 150, Width = 300, Text = name };
            var cancelButton = new Button() { Left = 230, Top = 190, Width = 80, Text = "Cancel", DialogResult = DialogResult.Cancel };
            var okButton = new Button() { Left = 320, Top = 190, Width = 80, Text = "Ok" };
            typeListBox.SelectedIndexChanged += (sender, e) =>
            {
                type = typeListBox.SelectedItem as FileCreateInfo;
                if (type?.FileType == null) return;
                nameTextBox.Text = Path.GetFileNameWithoutExtension(nameTextBox.Text) + type.FileType.Extension;
            };
            browseButton.Click += (sender, e) =>
            {
                path = pathTextBox.Text;
                if (!string.IsNullOrEmpty(path)) FolderBrowserDialog.SelectedPath = path;
                if (FolderBrowserDialog.ShowDialog() == DialogResult.OK) pathTextBox.Text = FolderBrowserDialog.SelectedPath;
            };
            okButton.Click += (sender, e) =>
            {
                path = pathTextBox.Text;
                name = Path.GetFileNameWithoutExtension(nameTextBox.Text);
                var fp = Path.Combine(path, name + (type?.FileType?.Extension ?? ""));
                if (typeListBox.SelectedIndex < 0)
                {
                    MessageBoxEx.Show(form, "Please select a file type.");
                    typeListBox.Focus();
                }
                else if (Directory.Exists(path) == false)
                {
                    MessageBoxEx.Show(form, "Please select a valid folder.");
                    pathTextBox.Focus();
                }
                else if (string.IsNullOrEmpty(name))
                {
                    MessageBoxEx.Show(form, "Please enter a valid file name.");
                    nameTextBox.Focus();
                }
                else if (File.Exists(fp))
                {
                    MessageBoxEx.Show(form, "File already exists:\n" + fp + "\nPlease enter a different file name.");
                    nameTextBox.Focus();
                }
                else
                {
                    form.DialogResult = DialogResult.OK;
                    form.Close();
                }
            };
            foreach (var kvp in types) typeListBox.Items.Add(kvp.Value);
            typeListBox.SelectedIndex = 0;
            form.Controls.Add(label1);
            form.Controls.Add(typeListBox);
            form.Controls.Add(label2);
            form.Controls.Add(pathTextBox);
            form.Controls.Add(browseButton);
            form.Controls.Add(label3);
            form.Controls.Add(nameTextBox);
            form.Controls.Add(cancelButton);
            form.Controls.Add(okButton);
            form.AcceptButton = okButton;
            Theme.Apply(form);
            if (form.ShowDialog(SceneForm) != DialogResult.OK)
            {
                return;
            }

            var fileName = Path.GetFileNameWithoutExtension(nameTextBox.Text) + type.FileType.Extension;
            var filePath = Path.Combine(pathTextBox.Text, fileName);
            try
            {
                var fileData = type.Create(fileName);
                File.WriteAllBytes(filePath, fileData);
            }
            catch (Exception ex)
            {
                MessageBoxEx.Show(SceneForm, $"There was an error creating the file:\n{filePath}\n{ex}");
                return;
            }

            Open(filePath);

        }
        private void NewProject()
        {
            if (CloseProject() == false) return;
            if (ProjectMan.Project != null) return;
            ProjectMan.CreateProject();
            RefreshProjectUI();
        }

        private void RefreshProjectUI()
        {
            var project = ProjectMan.Project;
            ProjectTree.ClearNodes();
            ItemNodeLookup.Clear();
            FileCloseProjectMenu.Enabled = (project != null);
            ItemPropertyGrid.SelectedObject = null;

            var game = ProjectMan.Game;
            var fman = game?.FileManager;
            var newEnable = (fman?.CreateInfos.Count > 0);
            FileNewMenu.Enabled = newEnable;
            var toolbar = SceneForm?.MainToolbar;
            if (toolbar != null)
            {
                toolbar.SetNewEnabled(newEnable);
            }

            if (project == null) return;


            TreeNode createNode(object obj, string text, int imgidx)
            {
                var node = new TreeNode(text);
                node.Tag = obj;
                node.ImageIndex = imgidx;
                node.SelectedImageIndex = imgidx;
                if (obj != null) ItemNodeLookup[obj] = node;
                return node;
            }
            TreeNode createProjectNode(Project proj)
            {
                var imgidx = (int)((game != null) ? game.Icon : FileTypeIcon.Hotdog);
                return createNode(proj, proj.Name, imgidx);
            }
            TreeNode createFolderNode(string folderPath)
            {
                var folderName = Path.GetFileName(folderPath);
                var imgidx = (int)FileTypeIcon.Folder;
                var wrap = new FolderWrapper(folderPath, folderName);
                return createNode(wrap, folderName, imgidx);
            }
            TreeNode createItemNode(ProjectItem item)
            {
                var finf = fman?.GetFileType(item.Name);
                var imgidx = (int)((finf != null) ? finf.Icon : FileTypeIcon.File);
                var text = item.ChangesPending ? ("*" + item.Name) : item.Name;
                return createNode(item, text, imgidx);
            }


            var dirsep = Path.DirectorySeparatorChar;
            var root = createProjectNode(project);
            var rootPath = project.Path ?? "";
            if (rootPath.EndsWith(dirsep)) rootPath = rootPath.Substring(0, rootPath.Length - 1);
            var rootPathL = rootPath.ToLowerInvariant();
            var rootPathLS = rootPathL + dirsep;
            var expandNodes = new List<TreeNode>();
            var parentNodes = new Dictionary<string, TreeNode>();
            parentNodes[rootPathL] = root;
            ProjectTree.Nodes.Add(root);

            var list = new List<ProjectItem>();
            foreach (var item in project.Items)
            {
                if (item == null) continue;
                list.Add(item);
            }

            if (!string.IsNullOrEmpty(rootPath)) //ensure nodes for folder structure, if project has a folder
            {
                list.Sort((a, b) => string.Compare(a.FilePath, b.FilePath));
                foreach (var item in list)
                {
                    var filePath = item.FilePath;
                    if (string.IsNullOrEmpty(filePath)) continue;
                    if (filePath.ToLowerInvariant().StartsWith(rootPathLS))
                    {
                        //this folder is in the project's folder structure, so ensure the node structure exists
                        var folderPath = Path.GetDirectoryName(filePath);
                        parentNodes.TryGetValue(folderPath.ToLowerInvariant(), out var parent);
                        if (parent == null)
                        {
                            var subpath = folderPath.Substring(rootPathLS.Length);
                            var subparts = subpath.Split(dirsep, StringSplitOptions.RemoveEmptyEntries);
                            var curnode = root;
                            var curpath = rootPath;
                            for (int i = 0; i < subparts.Length; i++)//make sure the whole hierarchy exists
                            {
                                curpath += dirsep + subparts[i];
                                var curPathL = curpath.ToLowerInvariant();
                                if (parentNodes.TryGetValue(curPathL, out var pnode) == false)
                                {
                                    pnode = createFolderNode(curpath);
                                    parentNodes[curPathL] = pnode;
                                    curnode.Nodes.Add(pnode);
                                    if (FolderExpandStatus.TryGetValue(curPathL, out var expanded) && expanded)
                                    {
                                        expandNodes.Add(pnode);
                                    }
                                }
                                curnode = pnode;
                            }
                        }
                    }
                    else
                    {
                        //this folder is outside the project's folder structure, so display it separately
                        var folderPath = Path.GetDirectoryName(filePath);
                        var folderNode = createFolderNode(folderPath);
                        parentNodes[folderPath.ToLowerInvariant()] = folderNode;
                        ProjectTree.Nodes.Add(folderNode);
                    }

                }
            }

            list.Sort((a, b) => string.Compare(a.Name, b.Name));
            foreach (var item in list) //create nodes for items and add them to appropriate folder node
            {
                var coll = root.Nodes;
                var filePath = item.FilePath;
                var folderPath = Path.GetDirectoryName(filePath);
                if ((folderPath != null) && parentNodes.TryGetValue(folderPath.ToLowerInvariant(), out var pnode))
                {
                    coll = pnode.Nodes;
                }
                var node = createItemNode(item);
                coll.Add(node);
            }
            root.Expand();
            foreach (var enode in expandNodes)
            {
                enode.Expand();
            }

            if (SelectedItems != null)
            {
                SelectItems(SelectedItems);
            }
        }
        private void RefreshItemUI()
        {
            var selcount = ((SelectedItems != null) ? SelectedItems.Length : 0) + UnAddedItems.Count;
            var cansavesel = (selcount > 0);
            var cansaveall = (ProjectMan.Project != null);
            var itemtext = "";
            if (selcount == 1)
            {
                var item = (UnAddedItems.Count > 0) ? UnAddedItems[0] : SelectedItems[0];
                itemtext = item?.Name ?? "file";
            }
            else if (selcount > 1)
            {
                itemtext = $"{selcount} files";
            }
            var ite = string.IsNullOrEmpty(itemtext);
            var tbtext = ite ? "Save" : $"Save {itemtext}";
            var fstext = ite ? "Save File" : $"Save {itemtext}";
            var frtext = ite ? "Remove File" : $"Remove {itemtext} from project";//bug: this shouldn't include unadded items!
            FileSaveMenu.Text = fstext;
            FileSaveAsMenu.Text = fstext + " As...";
            FileSaveMenu.Enabled = cansavesel;
            FileSaveAsMenu.Enabled = cansavesel;
            FileSaveAllMenu.Enabled = cansaveall;
            FileRemoveMenu.Enabled = ((SelectedItems != null) && (SelectedItems.Length > 0));
            FileRemoveMenu.Text = frtext;
            var toolbar = SceneForm?.MainToolbar;
            if (toolbar != null)
            {
                toolbar.SetSaveEnabled(cansavesel, cansaveall, tbtext);
            }
        }

        private void SelectItems(params ProjectItem[] items)
        {
            UnAddedItems.Clear();
            SelectedNodesTemp.Clear();
            if (items != null)
            {
                foreach (var item in items)
                {
                    if (item == null) continue;
                    if (ItemNodeLookup.TryGetValue(item, out var node))
                    {
                        SelectedNodesTemp.Add(node);
                    }
                    else
                    {
                        UnAddedItems.Add(item);
                    }
                }
            }
            ProjectTree.SetSelectedNodes(SelectedNodesTemp);//this will end up triggering UpdateSelectedItems
            SelectedNodesTemp.Clear();//don't leak
            RefreshItemUI();//just in case the treenodes didn't change, but some UnAdded items changed
        }

        private void UpdateSelectedItems(params ProjectItem[] items)
        {
            SelectedItems = items;
            if (items == null) ItemPropertyGrid.SelectedObject = null;
            else if (items.Length == 1) ItemPropertyGrid.SelectedObject = items[0];
            else ItemPropertyGrid.SelectedObject = items;
            RefreshItemUI();
            ProjectMan?.RaiseSelectionUIChanged(SelectedItems);
        }
        private void UpdateSelectedObject(object obj)
        {
            SelectedItems = null;
            ItemPropertyGrid.SelectedObject = obj;
            RefreshItemUI();
        }

        private class FolderWrapper
        {
            //display item for when a folder is selected.
            public string Path { get; internal set; }
            public string Name { get; internal set; }
            public FolderWrapper(string path, string name)
            {
                Path = path;
                Name = name;
            }
            public override string ToString()
            {
                return Name;
            }
        }
        private void SetFolderExpandStatus(FolderWrapper folder, bool expanded)
        {
            if (folder == null) return;
            var path = folder.Path?.ToLowerInvariant() ?? "";
            FolderExpandStatus[path] = expanded;
        }

        private void FileNewMenu_Click(object sender, EventArgs e)
        {
            NewFile();
        }
        private void FileOpenMenu_Click(object sender, EventArgs e)
        {
            OpenFiles();
        }
        private void FileOpenFolderMenu_Click(object sender, EventArgs e)
        {
            OpenFolder();
        }
        private void FileSaveMenu_Click(object sender, EventArgs e)
        {
            SaveFiles(false);
        }
        private void FileSaveAsMenu_Click(object sender, EventArgs e)
        {
            SaveFiles(true);
        }
        private void FileSaveAllMenu_Click(object sender, EventArgs e)
        {
            SaveAll();
        }
        private void FileRemoveMenu_Click(object sender, EventArgs e)
        {
            RemoveSelectedItems();
        }
        private void FileCloseProjectMenu_Click(object sender, EventArgs e)
        {
            CloseProject();
        }
        private void ViewItemPropertiesMenu_Click(object sender, EventArgs e)
        {
            SplitContainer.Panel2Collapsed = !SplitContainer.Panel2Collapsed;
            ViewItemPropertiesMenu.Checked = !SplitContainer.Panel2Collapsed;
        }
        private void ProjectTree_AfterSelect(object sender, TreeViewEventArgs e)
        {
            var nodes = ProjectTree.SelectedNodes;
            if (nodes.Count == 0) UpdateSelectedItems(null);
            else if (nodes.Count == 1)
            {
                var obj = nodes[0]?.Tag;
                if (obj is ProjectItem item) UpdateSelectedItems(item);
                else UpdateSelectedObject(obj);
            }
            else
            {
                SelectedItemsTemp.Clear();
                for (int i = 0; i < nodes.Count; i++)
                {
                    var item = nodes[i]?.Tag as ProjectItem;
                    if (item != null) SelectedItemsTemp.Add(item);
                }
                UpdateSelectedItems(SelectedItemsTemp.ToArray());
                SelectedItemsTemp.Clear();//don't leak
            }
        }
        private void ProjectTree_AfterExpand(object sender, TreeViewEventArgs e)
        {
            SetFolderExpandStatus(e.Node?.Tag as FolderWrapper, true);
        }
        private void ProjectTree_AfterCollapse(object sender, TreeViewEventArgs e)
        {
            SetFolderExpandStatus(e.Node?.Tag as FolderWrapper, false);
        }

    }
}
