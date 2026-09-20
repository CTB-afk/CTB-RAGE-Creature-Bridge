using CodeX.Core;
using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Forms;
using CodeX.Forms.Explorer.Tools;
using CodeX.Forms.Themes;
using CodeX.Forms.Utilities;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;
using Clipboard = System.Windows.Forms.Clipboard;
using Console = CodeX.Core.Engine.Console;

namespace CodeX.Forms.Explorer
{
    public partial class ExploreForm : Form
    {
        private Console EngineConsole = new Console();
        public List<Game> Games;
        public List<FileManager> FileManagers;
        public Dictionary<Game, FileManager> GameFileManagers;

        private List<MainTreeFolder> RootFolders = new List<MainTreeFolder>();
        private List<MainTreeFolder> ExtraRootFolders = new List<MainTreeFolder>();
        private MainTreeFolder CurrentFolder;
        private List<MainListItem> CurrentFiles;
        private bool FirstRefreshed = false;
        private List<MainListItem> CopiedFiles = new List<MainListItem>();

        private Stack<MainTreeFolder> BackSteps = new Stack<MainTreeFolder>();
        private Stack<MainTreeFolder> ForwardSteps = new Stack<MainTreeFolder>();
        private bool HistoryNavigating = false;

        private int SortColumnIndex = 0;
        private SortOrder SortDirection = SortOrder.Ascending;
        private int PreviousPathColumnWidth = 0;

        public volatile bool Searching = false;
        private MainTreeFolder SearchResults;

        private volatile bool Ready = false;

        public bool EditMode { get; private set; } = false;

        private PreviewForm PreviewForm;



        public static Setting StartFolderSetting = Settings.Register("Explorer.StartFolder", SettingType.String, "");
        public static Setting StartInEditModeSetting = Settings.Register("Explorer.StartInEditMode", SettingType.Bool, false);
        public static Setting SelectedFolderSetting = Settings.Register("Explorer.SelectedFolder", SettingType.String, "");
        public static Setting ExtraFoldersSetting = Settings.Register("Explorer.ExtraFolders", SettingType.String, "");



        public ExploreForm()
        {
            InitializeComponent();
            MainTreeView.ImageList = FileIcons16.Icons;
            MainListView.SmallImageList = FileIcons16.Icons;

            EngineConsole.OnMessage += EngineConsole_OnMessage;

            Settings.Load();
            Theme.Apply(this);

            UpdateSettingsUI();
            ShowMainListViewPathColumn(false);

            InitGames();
        }

        public void InitGames()
        {
            Games = CodeXCore.GetGames();
            FileManagers = new List<FileManager>();
            GameFileManagers = new Dictionary<Game, FileManager>();
            foreach (var game in Games)
            {
                if (game.RequiresGameFolder && game.GameFolderOk)
                {
                    var fm = game.GetFileManager(false);
                    if (fm != null)
                    {
                        FileManagers.Add(fm);
                        GameFileManagers[game] = fm;
                    }
                }
            }
            LoadExtraFolders();
        }

        public void Init()
        {
            //called from ExploreForm_Load

            Task.Run(() =>
            {
                foreach (var fman in FileManagers)
                {
                    UpdateStatus("Initialising " + fman.Game.Name + "...");
                    if (fman.Init() == false)
                    {
                        //couldn't initialise loading game files... what to do now? probably errors will happen after this
                        MessageBoxEx.Show(this, "Unable to initialise game files for " + fman.Game.Name + ".\nPlease verify that your game files are all ok.");
                    }
                }


                RefreshMainTreeView();


            });

        }



        private void EngineConsole_OnMessage(object sender, ConsoleMessage e)
        {
            UpdateStatus(e.Message);
        }

        public void UpdateStatus(string text)
        {
            try
            {
                if (InvokeRequired)
                {
                    BeginInvoke(new Action(() => { UpdateStatus(text); }));
                }
                else
                {
                    StatusLabel.Text = text;
                }
            }
            catch { }
        }
        public void UpdateErrorLog(string text)
        {
            try
            {
                if (InvokeRequired)
                {
                    BeginInvoke(new Action(() => { UpdateErrorLog(text); }));
                }
                else
                {
                    //TODO.....
                }
            }
            catch { }
        }





        private void RefreshMainTreeView()
        {
            Ready = false;
            //AllArchives = null;

            ClearMainTreeView();

            UpdateStatus("Scanning...");


            RootFolders.Clear();
            foreach (var fman in FileManagers)
            {
                fman.Clear();
                var root = new MainTreeFolder();
                root.FullPath = fman.Folder + "\\";
                root.Path = fman.Game.GamePathPrefix;
                root.Name = fman.Game.GamePathPrefix.Replace("\\", "");// fman.Game.Name;
                root.Game = fman.Game;
                root.Icon = fman.Game.Icon;
                RootFolders.Add(root);

                RefreshMainTreeViewRoot(root);
            }


            var remFolders = new List<MainTreeFolder>();

            foreach (var extraroot in ExtraRootFolders)
            {
                extraroot.Clear();

                if (Directory.Exists(extraroot.FullPath))
                {
                    RefreshMainTreeViewRoot(extraroot);
                }
                else
                {
                    remFolders.Add(extraroot);
                }
            }

            foreach (var remFolder in remFolders)
            {
                ExtraRootFolders.Remove(remFolder);
            }


            Ready = true;

            MainTreeViewRefreshComplete();


            foreach (var fman in FileManagers)
            {
                fman.InitArchivesComplete();
            }


            UpdateStatus("Scan complete.");

        }
        private void RefreshMainTreeViewRoot(MainTreeFolder f)
        {
            var fullPath = f.FullPath;
            var subPath = f.Path;
            var allpaths = Directory.GetFileSystemEntries(fullPath, "*", SearchOption.AllDirectories);
            var nodes = new Dictionary<string, MainTreeFolder>();

            var fman = GetFileManager(f);

            foreach (var path in allpaths)
            {
                var relpath = path.Replace(fullPath, "");
                var filepathl = path.ToLowerInvariant();

                var isFile = File.Exists(path); //could be a folder

                UpdateStatus(fman.Game.GamePathPrefix + relpath + "...");

                MainTreeFolder parentnode = null, prevnode = null, node = null;
                var prevnodepath = "";
                var idx = isFile ? relpath.LastIndexOf('\\') : relpath.Length;
                while (idx > 0) //create the folder tree nodes and build up the hierarchy
                {
                    var parentpath = relpath.Substring(0, idx);
                    var parentidx = parentpath.LastIndexOf('\\');
                    var parentname = parentpath.Substring(parentidx + 1);
                    var exists = nodes.TryGetValue(parentpath, out node);
                    if (!exists)
                    {
                        node = CreateRootDirTreeFolder(f.Game, parentname, subPath + parentpath, fullPath + parentpath);
                        nodes[parentpath] = node;
                    }
                    if (parentnode == null)
                    {
                        parentnode = node;
                    }
                    if (prevnode != null)
                    {
                        node.AddChild(prevnode);
                    }
                    prevnode = node;
                    prevnodepath = parentpath;
                    idx = relpath.LastIndexOf('\\', idx - 1);
                    if (exists) break;
                    if (idx < 0)
                    {
                        f.AddChild(node);
                    }
                }

                if (isFile)
                {
                    if (fman?.IsArchive(filepathl) ?? false)
                    {
                        var archive = fman.GetArchive(path, relpath);
                        if (archive?.AllEntries == null)
                        {
                            continue;
                        }

                        fman.RootArchives.Add(archive);

                        node = CreateArchiveTreeFolder(f.Game, archive, relpath, path);

                        RecurseMainTreeViewArchive(fman, node, fman.AllArchives);

                        if (parentnode != null)
                        {
                            parentnode.AddChild(node);
                        }
                        else
                        {
                            f.AddChild(node);
                        }
                    }
                    else
                    {
                        if (parentnode != null)
                        {
                            parentnode.AddFile(path);
                        }
                        else
                        {
                            f.AddFile(path);
                        }
                    }
                }
            }


            AddMainTreeViewRoot(f);

            if (f.Children != null)
            {
                f.Children.Sort((n1, n2) => n1.Name.CompareTo(n2.Name));

                foreach (var node in f.Children)
                {
                    AddMainTreeViewNode(node);
                }
            }


        }
        private void RecurseMainTreeViewArchive(FileManager fman, MainTreeFolder f, List<GameArchive> allarchives)
        {
            var rootpath = f.Game.GameFolder + "\\";

            var fld = f.ArchiveFolder;
            if (fld != null)
            {
                if (fld.Directories != null)
                {
                    foreach (var dir in fld.Directories)
                    {
                        var dtnf = CreateArchiveDirTreeFolder(f.Game, dir, dir.Path, rootpath + dir.Path);
                        f.AddChild(dtnf);
                        RecurseMainTreeViewArchive(fman, dtnf, allarchives);
                    }
                }
            }

            var archive = f.Archive;
            if (archive != null)
            {
                allarchives.Add(archive);

                if (archive.Children != null)
                {
                    foreach (var child in archive.Children)
                    {
                        var ctnf = CreateArchiveTreeFolder(f.Game, child, child.Path, rootpath + child.Path);
                        f.AddChildToHierarchy(ctnf);
                        RecurseMainTreeViewArchive(fman, ctnf, allarchives);
                    }
                }

            }
        }
        private void ClearMainTreeView()
        {
            try
            {
                if (InvokeRequired)
                {
                    Invoke(new Action(() => { ClearMainTreeView(); }));
                }
                else
                {
                    GoButton.Enabled = false;
                    UpButton.Enabled = false;
                    BackButton.Enabled = false;
                    ForwardButton.Enabled = false;
                    RefreshButton.Enabled = false;
                    SearchButton.Enabled = false;
                    EditModeButton.Enabled = false;
                    MainTreeView.Nodes.Clear();
                    MainListView.VirtualListSize = 0; //also clear the list view...
                }
            }
            catch { }
        }
        private void AddMainTreeViewRoot(MainTreeFolder f)
        {
            try
            {
                if (InvokeRequired)
                {
                    Invoke(new Action(() => { AddMainTreeViewRoot(f); }));
                }
                else
                {
                    int imgIndex = (int)f.Icon;
                    var rn = MainTreeView.Nodes.Add(f.Path, f.Name, imgIndex, imgIndex);
                    rn.ToolTipText = f.FullPath;
                    rn.Tag = f;
                    f.TreeNode = rn;
                }
            }
            catch { }
        }
        private void AddMainTreeViewNode(MainTreeFolder f)
        {
            try
            {
                if (InvokeRequired)
                {
                    Invoke(new Action(() => { AddMainTreeViewNode(f); }));
                }
                else
                {
                    string n = f.Name;
                    var root = f.Parent?.TreeNode;

                    RecurseAddMainTreeViewNodes(f, root);

                    root.Expand();
                }
            }
            catch { }
        }
        private void RecurseAddMainTreeViewNodes(MainTreeFolder f, TreeNode parent)
        {
            int imgIndex = (int)f.Icon;

            var nc = (parent != null) ? parent.Nodes : MainTreeView.Nodes;

            var tn = nc.Add(f.Path, f.Name, imgIndex, imgIndex);

            tn.ToolTipText = f.Path;
            tn.Tag = f;

            f.TreeNode = tn;

            if (f.Children != null)
            {
                f.Children.Sort((n1, n2) => n1.Name.CompareTo(n2.Name));

                foreach (var child in f.Children)
                {
                    RecurseAddMainTreeViewNodes(child, tn);
                }
            }
        }
        private void MainTreeViewRefreshComplete()
        {
            try
            {
                if (InvokeRequired)
                {
                    Invoke(new Action(() => { MainTreeViewRefreshComplete(); }));
                }
                else
                {
                    var startFld = StartFolderSetting.GetString();
                    if (!FirstRefreshed && !string.IsNullOrEmpty(startFld))
                    {
                        Navigate(startFld);
                    }
                    else if (CurrentFolder != null)
                    {
                        if (CurrentFolder.IsSearchResults)
                        {
                            Search(CurrentFolder.SearchTerm);
                        }
                        else
                        {
                            var path = CurrentFolder.Path;
                            CurrentFolder = null;
                            Navigate(path);
                        }
                    }
                    else
                    {
                        if (RootFolders.Count > 0)
                        {
                            Navigate(RootFolders[0]);//TODO: navigate to a better place?
                        }
                    }


                    if (!FirstRefreshed && StartInEditModeSetting.GetBool())
                    {
                        EnableEditMode(true, false);
                    }
                    FirstRefreshed = true;
                }
            }
            catch { }
        }
        private void AddNewFolderTreeNode(MainTreeFolder f)
        {
            if (CurrentFolder == null) return;

            RecurseAddMainTreeViewNodes(f, CurrentFolder.TreeNode);

            CurrentFolder.AddChild(f);

            RefreshMainListView();
        }
        private MainTreeFolder CreateArchiveTreeFolder(Game game, GameArchive archive, string relpath, string fullpath)
        {
            var node = new MainTreeFolder();
            node.Archive = archive;
            node.ArchiveFolder = archive.Root;
            node.Name = archive.Name;
            node.Path = game.GamePathPrefix + relpath;
            node.FullPath = fullpath;
            node.Game = game;
            node.Icon = FileTypeIcon.Archive;
            return node;
        }
        private MainTreeFolder CreateArchiveDirTreeFolder(Game game, GameArchiveDirectory dir, string relpath, string fullpath)
        {
            var node = new MainTreeFolder();
            node.ArchiveFolder = dir;
            node.Name = dir.Name;
            node.Path = game.GamePathPrefix + relpath;
            node.FullPath = fullpath;
            node.Game = game;
            node.Icon = FileTypeIcon.Folder;
            return node;
        }
        private MainTreeFolder CreateRootDirTreeFolder(Game game, string name, string path, string fullpath)
        {
            var node = new MainTreeFolder();
            node.Name = name;
            node.Path = path;
            node.FullPath = fullpath;
            node.Game = game;
            node.Icon = FileTypeIcon.Folder;
            return node;
        }
        private void RenameTreeFolder(MainTreeFolder f, string newname)
        {
            if (f.Parent == null) return;
            f.Name = newname;
            f.Path = f.Parent.Path + "\\" + newname.ToLowerInvariant();
            f.FullPath = f.Parent.FullPath + "\\" + newname;
            if (f.TreeNode != null)
            {
                f.TreeNode.Text = newname;
            }
            if (f.Children != null)
            {
                foreach (var item in f.Children)
                {
                    RenameTreeFolder(item, item.Name);//just to make sure the all the paths are correct...
                }
            }
            if (f.ListItems != null)
            {
                foreach (var item in f.ListItems)
                {
                    RenameListItem(item, item.Name);
                }
            }
        }
        private void RenameListItem(MainListItem i, string newname)
        {
            if (i.Parent == null) return;
            i.Name = newname;
            i.Path = i.Parent.Path + "\\" + newname.ToLowerInvariant();
            i.FullPath = i.Parent.FullPath + "\\" + newname;

            if (i.Parent == CurrentFolder)
            {
                int idx = CurrentFiles.IndexOf(i);
                if (idx >= 0)
                {
                    MainListView.RedrawItems(idx, idx, false);
                }
            }
        }
        private void RemoveTreeFolder(MainTreeFolder f)
        {
            if (f.Parent == null) return;

            f.Parent.Children?.Remove(f);

            if (f.TreeNode != null)
            {
                f.TreeNode.Remove();
            }
        }
        private void RemoveListItem(MainListItem i)
        {
            if (i.Parent == null) return;

            MainListView.VirtualListSize = 0;

            i.Parent.ListItems?.Remove(i);

            if (i.Parent == CurrentFolder)
            {
                CurrentFiles.Remove(i);//should really be the same list as above, but just in case...
            }

            MainListView.VirtualListSize = CurrentFiles.Count;
        }
        private void EnsureImportedArchive(Game game, GameArchiveEntry entry, GameArchiveDirectory parentfldr)
        {
            if ((entry == null) || (parentfldr == null)) return;
            var newarch = parentfldr.Archive?.FindChildArchive(entry);
            if (newarch == null) return;

            if (GameFileManagers.TryGetValue(game, out var fman))
            {
                //an archive file was imported. add its structure to the UI!
                var rootpath = game.GameFolder + "\\";
                var tnf = CreateArchiveTreeFolder(game, newarch, newarch.Path, rootpath + newarch.Path);
                CurrentFolder.AddChildToHierarchy(tnf);
                var pfolder = tnf.Parent;
                if (pfolder.Children != null)
                {
                    //make sure any existing (replaced!) one is removed first!
                    foreach (var child in pfolder.Children)
                    {
                        if ((child != tnf) && (child.Path == tnf.Path))
                        {
                            pfolder.Children.Remove(child);
                            child.TreeNode.Remove();
                            break;
                        }
                    }
                }

                RecurseMainTreeViewArchive(fman, tnf, fman.AllArchives);
                RecurseAddMainTreeViewNodes(tnf, pfolder.TreeNode);
            }
        }
        private void EnsureImportedFolder(Game game, GameArchiveDirectory entry, GameArchiveDirectory parentfldr)
        {
            if ((entry == null) || (parentfldr == null)) return;

            var rootpath = game.GameFolder + "\\";
            if (GameFileManagers.TryGetValue(game, out var fman))
            {
                var tnf = CreateArchiveDirTreeFolder(game, entry, entry.Path, rootpath + entry.Path);
                CurrentFolder.AddChildToHierarchy(tnf);

                if (tnf.Parent.TreeNode != null)
                {
                    RecurseAddMainTreeViewNodes(tnf, tnf.Parent.TreeNode);
                }

                foreach (var subdir in entry.Directories)
                {
                    EnsureImportedFolder(game, subdir, entry);
                }
                foreach (var subfile in entry.Files)
                {
                    EnsureImportedArchive(game, subfile, entry);
                }
            }

        }

        public void RefreshMainListViewInvoke()
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => { RefreshMainListView(); }));
            }
            else
            {
                RefreshMainListView();
            }
        }
        private void RefreshMainListView()
        {
            MainListView.VirtualListSize = 0;
            if (CurrentFolder != null)
            {
                if (!CurrentFolder.IsSearchResults)
                {
                    CurrentFolder.ListItems = null; //makes sure to rebuild the current files list
                }
                CurrentFiles = CurrentFolder.GetListItems();

                if (CurrentFolder.Game != null)
                {
                    if (GameFileManagers.TryGetValue(CurrentFolder.Game, out var fman))
                    {
                        foreach (var file in CurrentFiles) //cache all the data for use by the list view.
                        {
                            file.CacheDetails(this, fman);
                        }
                    }
                }

                SortMainListView(SortColumnIndex, SortDirection); //sorts CurrentItems and sets VirtualListSize

                ShowMainListViewPathColumn(CurrentFolder.IsSearchResults);
            }
            else
            {
                UpdateSelectionUI();

                ShowMainListViewPathColumn(false);
            }
        }
        private void SortMainListView(int col, SortOrder dir)
        {
            if (dir == SortOrder.None) dir = SortOrder.Ascending; //none not supported for actual sorting!

            SortColumnIndex = col;
            SortDirection = dir;

            MainListView.SetSortIcon(col, dir);

            MainListView.VirtualListSize = 0;

            if (CurrentFiles == null) return;

            CurrentFiles.Sort((i1, i2) => i1.SortCompare(i2, col, dir));

            MainListView.VirtualListSize = CurrentFiles.Count;

            UpdateSelectionUI();
        }
        private void ShowMainListViewPathColumn(bool show)
        {
            bool visible = (MainPathColumnHeader.Width > 0);
            if (show && !visible)
            {
                MainPathColumnHeader.Width = PreviousPathColumnWidth;
            }
            else if (!show && visible)
            {
                PreviousPathColumnWidth = MainPathColumnHeader.Width;
                MainPathColumnHeader.Width = 0;
                if (SortColumnIndex == 4)//path col
                {
                    SortMainListView(0, SortDirection);//switch sort to name col
                }
            }
        }


        public Game GetOrSelectGame()
        {
            if (GameFileManagers.Count == 1)
            {
                foreach (var kvp in GameFileManagers)
                {
                    return kvp.Key;
                }
            }

            var frm = new Form();
            frm.Text = "Select Game";
            frm.Size = new Size(300, 160);
            frm.FormBorderStyle = FormBorderStyle.FixedDialog;
            frm.MinimizeBox = false;
            frm.MaximizeBox = false;
            frm.StartPosition = FormStartPosition.CenterParent;
            var lbl1 = new Label() { AutoSize = true, Text = "Please select the game to open a folder for:", Location = new Point(10, 10) };
            var gamedd = new ComboBox() { Width = 240, Location = new Point(20, 37), DropDownStyle = ComboBoxStyle.DropDownList, };
            foreach (var kvp in GameFileManagers)
            {
                gamedd.Items.Add(kvp.Key);
            }
            var curgame = GetCurrentGame();
            if (curgame != null) gamedd.SelectedItem = curgame;
            else gamedd.SelectedIndex = 0;
            var okbut = new Button() { Width = 80, Height = 23, Text = "Ok", Location = new Point(190, 90) };
            var canbut = new Button() { Width = 80, Height = 23, Text = "Cancel", Location = new Point(15, 90) };
            frm.Controls.Add(lbl1);
            frm.Controls.Add(gamedd);
            frm.Controls.Add(okbut);
            frm.Controls.Add(canbut);
            frm.CancelButton = canbut;
            okbut.Select();
            okbut.Click += new EventHandler((obj, e) => { frm.DialogResult = DialogResult.OK; frm.Close(); });
            if (frm.ShowDialog(this) == DialogResult.Cancel) return null;

            return gamedd.SelectedItem as Game;
        }
        public Game GetCurrentGame()
        {
            if (CurrentFolder == null) return null;
            if (CurrentFolder.Game != null) return CurrentFolder.Game;
            //if (Games.Count > 0) return Games[0];
            return null;
        }
        public Game GetFileGame(GameArchiveEntry file)
        {
            if ((file.Parent == CurrentFolder.ArchiveFolder) && (CurrentFolder.Game != null))
            {
                return CurrentFolder.Game;
            }
            if (file.Archive != null)
            {
                var arpath = file.Archive.GetPhysicalFilePath().ToLowerInvariant();
                foreach (var game in Games)
                {
                    if (game.RequiresGameFolder && (game.GameFolder != null))
                    {
                        if (arpath.StartsWith(game.GameFolder, StringComparison.InvariantCultureIgnoreCase))
                        {
                            return game;
                        }
                    }
                }
            }
            //if (Games.Count > 0)
            //{
            //    return Games[0];//this probably is wrong
            //}
            return null;
        }
        public FileManager GetFileManager(Game game)
        {
            if (game != null)
            {
                if (GameFileManagers.TryGetValue(game, out var fman))
                {
                    return fman;
                }
            }
            return null;
        }
        public FileManager GetFileManager(GameArchiveEntry file)
        {
            return GetFileManager(GetFileGame(file));
        }
        public FileManager GetFileManager(MainListItem item)
        {
            if (item?.Parent?.Game != null)
            {
                return GetFileManager(item.Parent.Game);
            }
            return GetFileManager(item.File);
        }
        public FileManager GetFileManager(MainTreeFolder folder)
        {
            return GetFileManager(folder.Game);
        }
        public FileManager GetCurrentFileManager()
        {
            return GetFileManager(GetCurrentGame());
        }


        public void Navigate(MainTreeFolder f)
        {
            if (!Ready) return;
            if (f == CurrentFolder) return; //already there!
            if (f.IsSearchResults)
            {
                AddMainTreeViewRoot(f); //add the current search result node

                TreeNode sr = FindTreeNode(f, null);
                if (sr != null)
                {
                    MainTreeView.SelectedNode = sr; //navigate to the new search results node
                }

                foreach (TreeNode tn in MainTreeView.Nodes)
                {
                    var tnf = tn.Tag as MainTreeFolder;
                    if ((tn != sr) && (tnf != null) && (tnf.IsSearchResults))
                    {
                        MainTreeView.Nodes.Remove(tn); //remove existing search result node
                        break;
                    }
                }

                return;
            }
            List<MainTreeFolder> hierarchy = new List<MainTreeFolder>();
            var pf = f;
            while (pf != null)
            {
                hierarchy.Add(pf);
                pf = pf.Parent;
            }
            TreeNode n = null;
            for (int i = hierarchy.Count - 1; i >= 0; i--)
            {
                n = FindTreeNode(hierarchy[i], n);
            }
            if (n != null)
            {
                if (MainTreeView.SelectedNode != n)
                {
                    MainTreeView.SelectedNode = n; //this will trigger everything else
                }
            }
            else
            {
                Navigate(f.Path); //try again using the path string...
                //NavigateFailed(f.Path); //unable to navigate...
            }
        }
        public void Navigate(string path)
        {
            if (!Ready) return;
            var pathl = path.ToLowerInvariant().Replace('/', '\\');
            if ((CurrentFolder != null) && (CurrentFolder.Path.ToLowerInvariant() == pathl)) return; //already there

            foreach (var extraroot in ExtraRootFolders)
            {
                var folder = extraroot.TryFindSubFolder(pathl);
                if (folder != null)
                {
                    Navigate(folder);
                    return;
                }
            }

            var hierarchy = pathl.Split(new[] { '\\' }, StringSplitOptions.RemoveEmptyEntries);

            var n = MainTreeView.Nodes[0];
            if (!string.IsNullOrEmpty(path))
            {
                var root = hierarchy[0];
                for (int r = 0; r < MainTreeView.Nodes.Count; r++)
                {
                    n = MainTreeView.Nodes[r];
                    if (n.Text.ToLowerInvariant() == root) break;
                }
                for (int i = 1; i < hierarchy.Length; i++)
                {
                    n = FindTreeNode(hierarchy[i], n);
                }
            }
            if (n != null)
            {
                if (MainTreeView.SelectedNode != n)
                {
                    MainTreeView.SelectedNode = n; //this will trigger everything else
                }
            }
            else
            {
                NavigateFailed(path); //unable to navigate...
            }
        }
        private void NavigateFailed(string path)
        {
            MessageBoxEx.Show(this, "Unable to navigate to \"" + path + "\".");
        }
        private void NavigateComplete(MainTreeFolder prevFolder)
        {
            //called after the CurrentFolder and CurrentFiles have changed. 

            UpdateNavigateUI();
            EnsureEditModeWarning();

            if (!HistoryNavigating) //only do this if not currently navigating forward or back
            {
                if (prevFolder != null)
                {
                    ForwardSteps.Clear();
                    BackSteps.Push(prevFolder);
                }
                UpdateHistoryUI();
            }

            GoButton.Enabled = true;
            RefreshButton.Enabled = true;
            SearchButton.Enabled = true;
            SearchButton.Checked = false;
            SearchFilterButton.Checked = false;
            EditModeButton.Enabled = true;
        }

        public void GoUp(MainTreeFolder toFolder = null)
        {
            var fld = (toFolder == null) ? CurrentFolder?.Parent : toFolder;
            if (fld == null) return;
            Navigate(fld);
        }
        public void GoBack(MainTreeFolder toFolder = null)
        {
            if (BackSteps.Count == 0) return;
            var s = BackSteps.Pop();
            ForwardSteps.Push(CurrentFolder);
            while ((toFolder != null) && (s != toFolder) && (BackSteps.Count > 0))
            {
                ForwardSteps.Push(s);
                s = BackSteps.Pop();
            }
            HistoryNavigating = true;
            Navigate(s);
            HistoryNavigating = false;
            UpdateHistoryUI();
        }
        public void GoForward(MainTreeFolder toFolder = null)
        {
            if (ForwardSteps.Count == 0) return;
            var s = ForwardSteps.Pop();
            BackSteps.Push(CurrentFolder);
            while ((toFolder != null) && (s != toFolder) && (ForwardSteps.Count > 0))
            {
                BackSteps.Push(s);
                s = ForwardSteps.Pop();
            }
            HistoryNavigating = true;
            Navigate(s);
            HistoryNavigating = false;
            UpdateHistoryUI();
        }

        private void UpdateNavigateUI()
        {
            UpButton.DropDownItems.Clear();
            var pf = CurrentFolder?.Parent;
            int i = 0;
            while (pf != null)
            {
                var button = UpButton.DropDownItems.Add(pf.GetToolText());
                button.Tag = pf;
                button.Click += UpListButton_Click;
                pf = pf.Parent;
                if (i >= 10) break;
            }
            UpButton.Enabled = (UpButton.DropDownItems.Count > 0);
        }
        private void UpdateHistoryUI()
        {
            BackButton.DropDownItems.Clear();
            ForwardButton.DropDownItems.Clear();
            int i = 0;
            foreach (var step in BackSteps)
            {
                var button = BackButton.DropDownItems.Add(step.GetToolText());
                button.Tag = step;
                button.Click += BackListButton_Click;
                i++;
                if (i >= 10) break;
            }
            i = 0;
            foreach (var step in ForwardSteps)
            {
                var button = ForwardButton.DropDownItems.Add(step.GetToolText());
                button.Tag = step;
                button.Click += ForwardListButton_Click;
                i++;
                if (i >= 10) break;
            }
            BackButton.Enabled = (BackSteps.Count > 0);
            ForwardButton.Enabled = (ForwardSteps.Count > 0);
        }
        private void UpdateSelectionUI()
        {
            var ic = MainListView.VirtualListSize;
            var sc = MainListView.SelectedIndices.Count;
            var str = ic.ToString() + " item" + ((ic != 1) ? "s" : "") + " shown";
            bool isitem = false;
            bool isfile = false;
            bool issearch = CurrentFolder?.IsSearchResults ?? false;
            bool canview = false;
            bool canedit = false;
            bool cananalyze = false;
            bool canexportxml = false;
            bool canimport = EditMode && !issearch;// && (CurrentFolder?.RpfFolder != null);
            bool canpaste = EditMode && (CopiedFiles.Count > 0);

            if (sc != 0)
            {
                long bc = 0;
                if (CurrentFiles != null)
                {
                    foreach (int idx in MainListView.SelectedIndices)
                    {
                        if ((idx < 0) || (idx >= CurrentFiles.Count)) continue;
                        var file = CurrentFiles[idx];
                        if ((file.Folder == null) || (file.Folder.Archive != null))
                        {
                            bc += file.FileSize;
                        }

                        isitem = true;
                        isfile = isfile || (file.Folder == null);
                        canview = canview || CanViewFile(file);
                        cananalyze = cananalyze || CanAnalyze(file);
                        canexportxml = canexportxml || CanExportXml(file);
                        canedit = EditMode && !issearch;
                    }
                }
                str += ", " + sc.ToString() + " selected";
                if (bc > 0)
                {
                    str += ", " + TextUtil.GetBytesReadable(bc);
                }
            }
            UpdateStatus(str);



            EditViewMenu.Enabled = canview;
            EditViewHexMenu.Enabled = isfile;
            EditViewAnalysisMenu.Visible = cananalyze;

            EditExportXmlMenu.Enabled = canexportxml;
            EditExtractRawMenu.Enabled = isfile;

            EditImportRawMenu.Visible = canimport;
            EditImportXmlMenu.Visible = canimport;
            EditImportMenuSeparator.Visible = canimport;

            EditCopyMenu.Enabled = isfile;
            EditCopyPathMenu.Enabled = isitem;
            EditPasteMenu.Enabled = canpaste;
            EditPasteMenu.Visible = EditMode;

            EditRenameMenu.Visible = canedit;
            EditDeleteMenu.Visible = canedit;
            EditEditModeMenuSeparator.Visible = canedit;

        }

        private TreeNode FindTreeNode(MainTreeFolder f, TreeNode parent)
        {
            var tnc = (parent != null) ? parent.Nodes : MainTreeView.Nodes;
            foreach (TreeNode node in tnc)
            {
                if (node.Tag == f)
                {
                    return node;
                }
            }
            return null;
        }
        private TreeNode FindTreeNode(string text, TreeNode parent)
        {
            var tnc = (parent != null) ? parent.Nodes : MainTreeView.Nodes;
            foreach (TreeNode node in tnc)
            {
                if (node.Text.ToLowerInvariant() == text)
                {
                    return node;
                }
            }
            return null;
        }

        private Form FindExistingForm(GameArchiveFileInfo e)
        {
            if (e == null) return null;
            var allforms = Application.OpenForms;
            var path = e.Path.ToLowerInvariant();
            foreach (var form in allforms)
            {
                var hexform = form as HexForm;
                if (hexform?.FileEntry == e) return hexform;

                var metaform = form as MetaForm;
                if (metaform?.FileEntry == e) return metaform;
                if (metaform?.FileEntry?.Path?.ToLowerInvariant() == path)
                    return metaform; //need to test the path as well since the file entry may have been replaced by a new version..!

                var pieceform = form as PreviewForm;
                if (pieceform?.PreviewMode ?? false) continue;
                if (pieceform?.FileEntry == e) return pieceform;

                var texform = form as TextureForm;
                if (texform?.FileEntry == e) return texform;

            }
            return null;
        }



        private bool CanViewFile(MainListItem item)
        {
            if (item == null) return false;
            if (item.FileType == null) return false;
            switch (item.FileType.DefaultAction)
            {
                case FileTypeAction.ViewText:
                case FileTypeAction.ViewXml:
                case FileTypeAction.ViewModels:
                case FileTypeAction.ViewTextures:
                case FileTypeAction.ViewAudio:
                    return true;
                case FileTypeAction.ViewHex:
                default:
                    return false;
            }
        }
        private bool CanAnalyze(MainListItem item)
        {
            if (item == null) return false;
            if (item.FileType == null) return false;
            return item.FileType.CanAnalyze;
        }
        private bool CanExportXml(MainListItem item)
        {
            if (item == null) return false;
            if (item.FileType == null) return false;
            return item.FileType.XmlConvertible;
        }
        private bool ExportXmlNeedsFolder(MainListItem item)
        {
            if (item == null) return false;
            if (item.FileType == null) return false;
            return item.FileType.XmlExportNeedsFolder;
        }

        private void ViewSelected()
        {
            for (int i = 0; i < MainListView.SelectedIndices.Count; i++)
            {
                var idx = MainListView.SelectedIndices[i];
                if ((idx < 0) || (idx >= CurrentFiles.Count)) continue;
                var file = CurrentFiles[idx];
                if (file.Folder == null)
                {
                    View(file);
                }
            }
        }
        private void ViewSelectedHex()
        {
            for (int i = 0; i < MainListView.SelectedIndices.Count; i++)
            {
                var idx = MainListView.SelectedIndices[i];
                if ((idx < 0) || (idx >= CurrentFiles.Count)) continue;
                var file = CurrentFiles[idx];
                if (file.Folder == null)
                {
                    ViewHex(file);
                }
            }
        }
        private void ViewSelectedAnalysis()
        {
            for (int i = 0; i < MainListView.SelectedIndices.Count; i++)
            {
                var idx = MainListView.SelectedIndices[i];
                if ((idx < 0) || (idx >= CurrentFiles.Count)) continue;
                var file = CurrentFiles[idx];
                if (file.Folder == null)
                {
                    ViewAnalysis(file);
                }
            }
        }
        public void View(MainListItem item)
        {
#if !DEBUG
            try
#endif
            {
                var exform = FindExistingForm(item?.File);
                if (exform != null)
                {
                    exform.Focus();
                    return;
                }

                byte[] data = null;
                string name = "";
                string path = "";
                if (item.File != null)
                {
                    //load file from archive
                    if (item.File.Archive == null) return; //no archive? go no further
                    data = item.File.Archive.ExtractFile(item.File);
                    name = item.Name;
                    path = item.FullPath;
                }
                else if (!string.IsNullOrEmpty(item.FullPath))
                {
                    //load file from filesystem
                    data = File.ReadAllBytes(item.FullPath);
                    name = new FileInfo(item.FullPath).Name;
                    path = item.FullPath;
                }

                if (data == null) return;

                var ft = item.FileType;
                var fe = item.File;
                if (fe == null)
                {
                    //this should only happen when opening a file from filesystem...
                    fe = CreateFileEntry(item, name, path, ref data);
                }

                switch (ft.DefaultAction)
                {
                    case FileTypeAction.ViewText:
                        ViewText(item, name, path, data, fe);
                        break;
                    case FileTypeAction.ViewXml:
                        ViewXml(item, name, path, data, fe);
                        break;
                    case FileTypeAction.ViewModels:
                        ViewModels(item, name, path, data, fe);
                        break;
                    case FileTypeAction.ViewTextures:
                        ViewTextures(item, name, path, data, fe);
                        break;
                    case FileTypeAction.ViewAudio:
                        ViewAudio(item, name, path, data, fe);
                        break;
                    case FileTypeAction.ViewHex:
                    default:
                        ViewHex(item, name, path, data, fe);
                        break;
                }
            }
#if !DEBUG
            catch (Exception ex)
            {
                UpdateErrorLog(ex.ToString());
                return;
            }
#endif
        }
        private void ViewHex(MainListItem item)
        {
            try
            {
                byte[] data = null;
                string name = "";
                string path = "";
                if (item.File != null)
                {
                    //load file from archive
                    if (item.File.Archive == null) return; //no archive? go no further
                    data = item.File.Archive.ExtractFile(item.File);
                    name = item.Name;
                    path = item.FullPath;
                }
                else if (!string.IsNullOrEmpty(item.FullPath))
                {
                    //load file from filesystem
                    data = File.ReadAllBytes(item.FullPath);
                    name = new FileInfo(item.FullPath).Name;
                    path = item.FullPath;
                }

                if (data == null) return;

                ViewHex(item, name, path, data, item.File);
            }
            catch (Exception ex)
            {
                UpdateErrorLog(ex.ToString());
                return;
            }
        }
        private void ViewHex(MainListItem item, string name, string path, byte[] data, GameArchiveFileInfo e)
        {
            var f = new HexForm();
            f.Show();
            f.LoadData(name, path, data, e);
        }
        private void ViewXml(MainListItem item, string name, string path, byte[] data, GameArchiveFileInfo e)
        {
            try
            {
                var fman = GetFileManager(item);
                var xml = fman.ConvertToXml(e, data, out var newname, out var infoObject);
                var f = new MetaForm(this);
                f.Show();
                f.LoadXml(e, xml, newname, fman, infoObject);
            }
            catch (Exception ex)
            {
                MessageBoxEx.Show(this, ex.ToString());
            }
        }
        private void ViewText(MainListItem item, string name, string path, byte[] data, GameArchiveFileInfo e)
        {
            try
            {
                var fman = GetFileManager(item);
                var txt = fman.ConvertToText(e, data, out var newname);
                var f = new MetaForm(this);
                f.Show();
                f.LoadText(e, txt, newname, fman);
            }
            catch (Exception ex)
            {
                MessageBoxEx.Show(this, ex.ToString());
            }
        }
        private void ViewModels(MainListItem item, string name, string path, byte[] data, GameArchiveFileInfo e)
        {
            try
            {
                var fman = GetFileManager(item);
                var pcp = fman.LoadPiecePack(e, data, true);
                if (pcp != null)
                {
                    var f = new PreviewForm(this, false);
                    f.Show();
                    f.LoadPiecePack(pcp, fman);
                }
                else if (item.FileType?.XmlConvertible ?? false)
                {
                    ViewXml(item, name, path, data, e);
                }
                else
                {
                    ViewHex(item, name, path, data, e);//fallback to hex, is this good or not?
                }
            }
            catch (Exception ex)
            {
                MessageBoxEx.Show(this, ex.ToString());
            }
        }
        private void ViewTextures(MainListItem item, string name, string path, byte[] data, GameArchiveFileInfo e)
        {
            try
            {
                var fman = GetFileManager(item);
                var txp = fman.LoadTexturePack(e, data);
                var f = new TextureForm(this);
                if (txp != null)
                {
                    f.Show();
                    f.LoadTexturePack(txp, fman);
                }
                else if (item.FileType?.XmlConvertible ?? false)
                {
                    ViewXml(item, name, path, data, e);
                }
                else
                {
                    ViewHex(item, name, path, data, e);//fallback to hex, is this good or not?
                }
            }
            catch (Exception ex)
            {
                MessageBoxEx.Show(this, ex.ToString());
            }
        }
        private void ViewAudio(MainListItem item, string name, string path, byte[] data, GameArchiveFileInfo e) //TODO
        {
            try
            {
                var fman = GetFileManager(item);
                var aup = fman.LoadAudioPack(e, data);
                if (aup != null)
                {
                    //var f = new AudioForm();
                    //f.Show();
                    //f.LoadAudios(e, data);
                }
                else
                {
                    ViewHex(item, name, path, data, e);//fallback to hex, is this good or not?
                }
            }
            catch (Exception ex)
            {
                MessageBoxEx.Show(this, ex.ToString());
            }
        }
        private void ViewAnalysis(MainListItem item)
        {
            try
            {
                var fman = GetFileManager(item);
                var file = item.File;
                byte[] data = null;
                string name = "";
                if (item.File != null)
                {
                    //load file from archive
                    if (item.File.Archive == null) return; //no archive? go no further
                    data = item.File.Archive.ExtractFile(item.File);
                    name = item.Name;
                }
                else if (!string.IsNullOrEmpty(item.FullPath))
                {
                    //load file from filesystem
                    data = File.ReadAllBytes(item.FullPath);
                    name = new FileInfo(item.FullPath).Name;
                    file = fman.CreateFileEntry(name, item.FullPath, ref data);
                }

                var info = fman.AnalyzeFile(file, data);

                var f = new InfoForm();
                f.Show();
                f.LoadInfo(name, info, "Analysis");
            }
            catch (Exception ex)
            {
                MessageBoxEx.Show(this, ex.ToString());
            }
        }



        private void ExportXml()
        {
            bool needfolder = false;//need a folder to output resource XML to, for the embedded files
            if (MainListView.SelectedIndices.Count == 1)
            {
                var idx = MainListView.SelectedIndices[0];
                if ((idx < 0) || (idx >= CurrentFiles.Count)) return;
                var file = CurrentFiles[idx];
                needfolder = ExportXmlNeedsFolder(file);
            }

            void doExport(MainListItem file, string folderpath, Action<string> errorAction)
            {
                if (CanExportXml(file) == false) return;

                byte[] data = GetFileData(file);
                if (data == null)
                {
                    errorAction("Unable to extract file: " + file.Path);
                    return;
                }

                string newfn = null;
                var fentry = file?.File;
                if (fentry == null)
                {
                    //this should only happen when opening a file from filesystem...
                    var name = new FileInfo(file.FullPath).Name;
                    fentry = CreateFileEntry(file, name, file.FullPath, ref data);
                }
                var fman = GetFileManager(file);

                string xml;
                try
                {
                    xml = fman.ConvertToXml(fentry, data, out newfn, out _, folderpath);
                }
                catch (Exception ex)
                {
                    errorAction("Unable to convert file to XML: " + file.Path + "\n" + ex.Message);
                    return;
                }
                if (string.IsNullOrEmpty(xml))
                {
                    errorAction("Unable to convert file to XML: " + file.Path);
                    return;
                }

                if (string.IsNullOrEmpty(folderpath))
                {
                    SaveFileDialog.FileName = newfn;
                    if (SaveFileDialog.ShowDialog() == DialogResult.OK)
                    {
                        string path = SaveFileDialog.FileName;
                        try
                        {
                            File.WriteAllText(path, xml);
                        }
                        catch (Exception ex)
                        {
                            errorAction("Error saving file " + path + ":\n" + ex.ToString());
                        }
                    }
                }
                else
                {
                    var path = folderpath + newfn;
                    try
                    {
                        File.WriteAllText(path, xml);
                    }
                    catch (Exception ex)
                    {
                        errorAction("Error saving file " + path + ":\n" + ex.ToString());
                    }
                }
            }

            if ((MainListView.SelectedIndices.Count == 1) && (!needfolder))
            {
                var idx = MainListView.SelectedIndices[0];
                if ((idx < 0) || (idx >= CurrentFiles.Count)) return;
                var file = CurrentFiles[idx];
                if (file.Folder == null)
                {
                    doExport(file, "", error => MessageBoxEx.Show(this, error));
                }
            }
            else
            {
                var folderpath = SelectFolder();
                if (string.IsNullOrEmpty(folderpath)) return;

                StringBuilder errors = new StringBuilder();

                for (int i = 0; i < MainListView.SelectedIndices.Count; i++)
                {
                    var idx = MainListView.SelectedIndices[i];
                    if ((idx < 0) || (idx >= CurrentFiles.Count)) continue;
                    var file = CurrentFiles[idx];
                    if (file.Folder == null)
                    {
                        doExport(file, folderpath, error => errors.AppendLine(error));
                    }
                }

                string errstr = errors.ToString();
                if (!string.IsNullOrEmpty(errstr))
                {
                    MessageBoxEx.Show(this, "Errors were encountered:\n" + errstr);
                }
            }
        }
        private void ExtractRaw()
        {
            if (MainListView.SelectedIndices.Count == 1)
            {
                var idx = MainListView.SelectedIndices[0];
                if ((idx < 0) || (idx >= CurrentFiles.Count)) return;
                var file = CurrentFiles[idx];

                if ((file.Folder == null) || (file.Folder.Archive != null))
                {
                    byte[] data = GetFileData(file, true);
                    if (data == null)
                    {
                        MessageBoxEx.Show(this, "Unable to extract file: " + file.Path);
                        return;
                    }

                    SaveFileDialog.FileName = file.Name;
                    if (SaveFileDialog.ShowDialog() == DialogResult.OK)
                    {
                        string path = SaveFileDialog.FileName;
                        try
                        {
                            File.WriteAllBytes(path, data);
                        }
                        catch (Exception ex)
                        {
                            MessageBoxEx.Show(this, "Error saving file " + path + ":\n" + ex.ToString());
                        }
                    }
                }
            }
            else
            {
                var folderpath = SelectFolder();
                if (string.IsNullOrEmpty(folderpath)) return;

                StringBuilder errors = new StringBuilder();

                for (int i = 0; i < MainListView.SelectedIndices.Count; i++)
                {
                    var idx = MainListView.SelectedIndices[i];
                    if ((idx < 0) || (idx >= CurrentFiles.Count)) continue;
                    var file = CurrentFiles[idx];
                    if ((file.Folder == null) || (file.Folder.Archive != null))
                    {
                        var path = folderpath + file.Name;
                        try
                        {
                            var data = GetFileData(file, true);
                            if (data == null)
                            {
                                errors.AppendLine("Unable to extract file: " + file.Path);
                                continue;
                            }

                            File.WriteAllBytes(path, data);
                        }
                        catch (Exception ex)
                        {
                            errors.AppendLine("Error saving file " + path + ":\n" + ex.ToString());
                        }
                    }
                }

                string errstr = errors.ToString();
                if (!string.IsNullOrEmpty(errstr))
                {
                    MessageBoxEx.Show(this, "Errors were encountered:\n" + errstr);
                }
            }
        }
        private void ExtractUncompressed()
        {
            if (MainListView.SelectedIndices.Count == 1)
            {
                var idx = MainListView.SelectedIndices[0];
                if ((idx < 0) || (idx >= CurrentFiles.Count)) return;
                var file = CurrentFiles[idx];
                if (file.Folder == null)
                {
                    byte[] data = GetFileData(file);
                    if (data == null)
                    {
                        MessageBoxEx.Show(this, "Unable to extract file: " + file.Path);
                        return;
                    }

                    SaveFileDialog.FileName = file.Name;
                    if (SaveFileDialog.ShowDialog() == DialogResult.OK)
                    {
                        string path = SaveFileDialog.FileName;
                        try
                        {
                            File.WriteAllBytes(path, data);
                        }
                        catch (Exception ex)
                        {
                            MessageBoxEx.Show(this, "Error saving file " + path + ":\n" + ex.ToString());
                        }
                    }
                }
            }
            else
            {
                var folderpath = SelectFolder();
                if (string.IsNullOrEmpty(folderpath)) return;

                StringBuilder errors = new StringBuilder();

                for (int i = 0; i < MainListView.SelectedIndices.Count; i++)
                {
                    var idx = MainListView.SelectedIndices[i];
                    if ((idx < 0) || (idx >= CurrentFiles.Count)) continue;
                    var file = CurrentFiles[idx];
                    if (file.Folder == null)
                    {
                        var path = folderpath + file.Name;
                        var data = GetFileData(file);
                        if (data == null)
                        {
                            errors.AppendLine("Unable to extract file: " + file.Path);
                            continue;
                        }
                        try
                        {
                            File.WriteAllBytes(path, data);
                        }
                        catch (Exception ex)
                        {
                            errors.AppendLine("Error saving file " + path + ":\n" + ex.ToString());
                        }
                    }
                }

                string errstr = errors.ToString();
                if (!string.IsNullOrEmpty(errstr))
                {
                    MessageBoxEx.Show(this, "Errors were encountered:\n" + errstr);
                }
            }
        }
        private void ExtractAll()
        {
            if (CurrentFiles == null) return;

            var folderpath = SelectFolder();
            if (string.IsNullOrEmpty(folderpath)) return;

            StringBuilder errors = new StringBuilder();

            foreach (var file in CurrentFiles)
            {
                if ((file.Folder == null) || (file.Folder.Archive != null))
                {
                    var path = folderpath + file.Name;
                    try
                    {
                        var data = GetFileData(file, true);
                        if (data == null)
                        {
                            errors.AppendLine("Unable to extract file: " + file.Path);
                            continue;
                        }

                        File.WriteAllBytes(path, data);
                    }
                    catch (Exception ex)
                    {
                        errors.AppendLine("Error saving file " + path + ":\n" + ex.ToString());
                    }
                }
            }

            string errstr = errors.ToString();
            if (!string.IsNullOrEmpty(errstr))
            {
                MessageBoxEx.Show(this, "Errors were encountered:\n" + errstr);
            }
        }
        private void NewFolder()
        {
            if (CurrentFolder == null) return;//shouldn't happen
            if (CurrentFolder?.IsSearchResults ?? false) return;

            var game = GetCurrentGame();
            var fman = GetFileManager(game);
            if (fman == null) return;

            string fname = Prompt.ShowDialog(this, "Enter a name for the new folder:", "Create folder", "folder");
            if (string.IsNullOrEmpty(fname))
            {
                return;//no name was provided.
            }

            var fnames = fname.Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries);

            GameArchiveDirectory newdir = null;
            MainTreeFolder node = null;
            MainTreeFolder cnode = null;
            var rootpath = fman.Folder + "\\";
            var csubpath = "";
            var isextra = false;
            var cpath = CurrentFolder.FullPath;
            if (string.IsNullOrEmpty(cpath)) cpath = "";
            if (!cpath.EndsWith("\\")) cpath = cpath + "\\";
            if (cpath.StartsWith(rootpath, StringComparison.InvariantCultureIgnoreCase))
            {
                cpath = cpath.Substring(rootpath.Length);
            }
            else
            {
                var found = false;
                foreach (var extraroot in ExtraRootFolders)
                {
                    var folder = extraroot.TryFindSubFolder(cpath);
                    if (folder != null)
                    {
                        rootpath = extraroot.Path;
                        cpath = cpath.Substring(rootpath.Length);
                        found = true;
                        isextra = true;
                        break;
                    }
                }
                if (found == false)
                {
                    MessageBoxEx.Show(this, "Error: Couldn't determine new folder path!");
                    return;
                }
            }

            foreach (var name in fnames)
            {
                if (!IsFilenameOk(name)) break; //new name contains invalid char(s). don't continue

                csubpath += name;

                string relpath = cpath + csubpath.ToLowerInvariant();
                string fullpath = rootpath + relpath;

                try
                {
                    if (CurrentFolder.ArchiveFolder != null)
                    {
                        if (!EnsureArchiveEditable()) return;

                        //create new directory entry in the RPF.

                        newdir = fman.CreateDirectory(newdir ?? CurrentFolder.ArchiveFolder, name);

                        var newnode = CreateArchiveDirTreeFolder(game, newdir, relpath, fullpath);

                        if (node == null)
                        {
                            node = newnode;
                            cnode = newnode;
                        }
                        else
                        {
                            cnode.AddChild(newnode);
                            cnode = newnode;
                        }
                    }
                    else
                    {
                        //create a folder in the filesystem.
                        if (Directory.Exists(fullpath))
                        {
                            throw new Exception("Folder " + fullpath + " already exists!");
                        }
                        Directory.CreateDirectory(fullpath);

                        var path = isextra ? fullpath : game.GamePathPrefix + relpath;
                        var newnode = CreateRootDirTreeFolder(game, name, path, fullpath);
                        if (node == null)
                        {
                            node = newnode;
                            cnode = newnode;
                        }
                        else
                        {
                            cnode.AddChild(newnode);
                            cnode = newnode;
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBoxEx.Show(this, "Error creating new folder: " + ex.Message, "Unable to create new folder");
                    return;
                }

                csubpath += "\\";
            }


            if (node != null)
            {
                AddNewFolderTreeNode(node);
            }

        }
        private void NewArchive()
        {
            if (CurrentFolder == null) return;//shouldn't happen
            if (CurrentFolder?.IsSearchResults ?? false) return;

            var game = GetCurrentGame();
            var fman = GetFileManager(game);
            if (fman == null) return;


            var archivetypename = fman.ArchiveTypeName;
            var archiveextension = fman.ArchiveExtension;

            string fname = Prompt.ShowDialog(this, "Enter a name for the new archive:", "Create " + archivetypename + " archive", "new");
            if (string.IsNullOrEmpty(fname))
            {
                return;//no name was provided.
            }
            if (!IsFilenameOk(fname)) return; //new name contains invalid char(s). don't do anything
            if (!fname.ToLowerInvariant().EndsWith(archiveextension))
            {
                fname = fname + archiveextension;//make sure it ends with the correct extension
            }

            GameArchive archive;

            try
            {
                if (CurrentFolder.ArchiveFolder != null)
                {
                    if (!EnsureArchiveEditable()) return;

                    //adding a new archive as a child of another
                    archive = fman.CreateArchive(CurrentFolder.ArchiveFolder, fname);
                }
                else
                {
                    var cpath = (string.IsNullOrEmpty(CurrentFolder.FullPath) ? "" : CurrentFolder.FullPath + "\\");
                    var relpath = fname.ToLowerInvariant();
                    var rootpath = fman.Folder + "\\";
                    if (cpath.StartsWith(rootpath, StringComparison.InvariantCultureIgnoreCase))
                    {
                        relpath = cpath.Substring(rootpath.Length) + relpath;
                    }
                    else
                    {
                        var root = CurrentFolder;
                        while (root.Parent != null)
                        {
                            relpath = root.Name + "\\" + relpath;
                            root = root.Parent;
                        }
                        if (root == null) throw new Exception("Unable to find root for new archive! BUG!");
                        rootpath = root.FullPath;
                    }

                    //adding a new archive in the filesystem
                    archive = fman.CreateArchive(rootpath, relpath);
                }
            }
            catch (Exception ex)
            {
                MessageBoxEx.Show(this, "Error creating archive: " + ex.Message, "Unable to create new archive");
                return;
            }


            if (archive != null)
            {
                var node = CreateArchiveTreeFolder(game, archive, archive.Path, fman.Folder + "\\" + archive.Path);
                RecurseMainTreeViewArchive(fman, node, fman.AllArchives);
                AddNewFolderTreeNode(node);
            }

        }
        private void NewFile(FileCreateInfo info)
        {
            if (CurrentFolder == null) return;//shouldn't happen
            if (CurrentFolder?.IsSearchResults ?? false) return;

            var game = GetCurrentGame();
            var fman = GetFileManager(game);
            if (fman == null) return;

            var filetypename = info.TypeName;
            var filetypedesc = info.FileType.Name;
            var fileextension = info.FileType.Extension;

            if (info.Create == null) return;

            string fname = Prompt.ShowDialog(this, "Enter a name for the new " + filetypename + " file:", "Create " + filetypename + " (" + filetypedesc + ")", "new");
            if (string.IsNullOrEmpty(fname))
            {
                return;//no name was provided.
            }
            if (!IsFilenameOk(fname)) return; //new name contains invalid char(s). don't do anything
            if (!fname.ToLowerInvariant().EndsWith(fileextension))
            {
                fname = fname + fileextension;//make sure it ends with the correct extension
            }

            var data = info.Create(fname);
            if (data == null) return;

            if (CurrentFolder.ArchiveFolder != null) //create in archive
            {
                fman.CreateFile(CurrentFolder.ArchiveFolder, fname, data);
            }
            else //create in filesystem
            {
                var outfpath = Path.Combine(CurrentFolder.FullPath, fname);
                if (File.Exists(outfpath))
                {
                    if (MessageBoxEx.Show(this, $"File {outfpath} already exists.\nWould you like to replace it?", "Confirm overwrite file", MessageBoxButtons.YesNo) == DialogResult.No)
                    {
                        return;
                    }
                }
                File.WriteAllBytes(outfpath, data);
                CurrentFolder.EnsureFile(outfpath);
            }

            RefreshMainListView();
        }
        private void ImportXmlDialog()
        {
            if (!EditMode) return;
            if (CurrentFolder?.IsSearchResults ?? false) return;

            if (!EnsureCurrentFolderEditable()) return;

            if (!EnsureArchiveEditable() && (CurrentFolder.ArchiveFolder != null)) return;

            OpenFileDialog.Filter = "XML Files|*.xml";
            if (OpenFileDialog.ShowDialog(this) != DialogResult.OK) return;
            ImportXml(OpenFileDialog.FileNames);
        }
        private void ImportXml(string[] fpaths)
        {
            var game = GetCurrentGame();
            var fman = GetFileManager(game);
            if (fman == null) return;

            foreach (var fpath in fpaths)
            {
#if !DEBUG
                try
#endif
                {
                    if (!File.Exists(fpath))
                    {
                        continue;//this shouldn't happen...
                    }

                    var fi = new FileInfo(fpath);
                    var fname = fi.Name;
                    var fnamel = fname.ToLowerInvariant();
                    var fnameo = fnamel;
                    var fpathin = fpath;

                    if (!fnamel.EndsWith(".xml"))
                    {
                        MessageBoxEx.Show(this, fname + ": Not an XML file!", "Cannot import XML");
                        continue;
                    }

                    var trimlength = 4;
                    var fmtname = fman.GetXmlFormatName(fnamel, out trimlength);

                    fname = fname.Substring(0, fname.Length - trimlength);
                    fnamel = fnamel.Substring(0, fnamel.Length - trimlength);
                    fpathin = fpathin.Substring(0, fpathin.Length - trimlength);
                    fpathin = Path.Combine(Path.GetDirectoryName(fpathin), Path.GetFileNameWithoutExtension(fpathin));

                    string text = File.ReadAllText(fpath);

                    byte[] data = fman.ConvertFromXml(text, fnameo, fpathin);

                    if (data != null)
                    {
                        if (CurrentFolder.ArchiveFolder != null)
                        {
                            fman.CreateFile(CurrentFolder.ArchiveFolder, fname, data);
                        }
                        else if (!string.IsNullOrEmpty(CurrentFolder.FullPath))
                        {
                            var outfpath = Path.Combine(CurrentFolder.FullPath, fname);
                            File.WriteAllBytes(outfpath, data);
                            CurrentFolder.EnsureFile(outfpath);
                        }
                    }
                    else
                    {
                        MessageBoxEx.Show(this, fname + ": Schema not supported.", "Cannot import " + fmtname);
                    }

                }
#if !DEBUG
                catch (Exception ex)
                {
                    MessageBoxEx.Show(this, ex.Message, "Unable to import file");
                }
#endif

            }

            RefreshMainListView();

        }
        private void ImportRaw()
        {
            if (!EditMode) return;
            if (CurrentFolder?.IsSearchResults ?? false) return;

            if (!EnsureArchiveEditable() && (CurrentFolder.ArchiveFolder != null)) return;

            OpenFileDialog.Filter = string.Empty;
            if (OpenFileDialog.ShowDialog(this) != DialogResult.OK)
            {
                return;//canceled
            }

            var fpaths = OpenFileDialog.FileNames;

            ImportRaw(fpaths, false);//already checked editable before the file dialog...
        }
        private void ImportRaw(string[] fpaths, bool checkEditable = true)
        {
            if (!EditMode) return;
            if (CurrentFolder?.IsSearchResults ?? false) return;

            var game = GetCurrentGame();
            var fman = GetFileManager(game);
            if (fman == null) return;

            if (!EnsureCurrentFolderEditable()) return;

            if (checkEditable)
            {
                if (!EnsureArchiveEditable() && (CurrentFolder.ArchiveFolder != null)) return;
            }

            var filelist = new List<string>();
            var dirdict = new Dictionary<string, GameArchiveDirectory>();
            foreach (var fpath in fpaths)
            {
                try
                {
                    if (File.Exists(fpath))
                    {
                        filelist.Add(fpath);
                    }
                    else if (Directory.Exists(fpath) && (CurrentFolder.ArchiveFolder != null)) //create imported directory structure in the archive.
                    {
                        //create the first directory entry.
                        var fdi = new DirectoryInfo(fpath);
                        var direntry = fman.CreateDirectory(CurrentFolder.ArchiveFolder, fdi.Name);
                        dirdict[fpath] = direntry;
                        var dirpaths = Directory.GetFileSystemEntries(fpath, "*", SearchOption.AllDirectories);
                        var newfiles = new List<string>();
                        foreach (var dirpath in dirpaths)
                        {
                            if (File.Exists(dirpath))
                            {
                                newfiles.Add(dirpath);
                            }
                            else if (Directory.Exists(dirpath))
                            {
                                var cdi = new DirectoryInfo(dirpath);
                                GameArchiveDirectory pdirentry;
                                if (!dirdict.TryGetValue(cdi.Parent.FullName, out pdirentry))
                                {
                                    pdirentry = direntry;//fallback, shouldn't get here
                                }
                                if (pdirentry != null)
                                {
                                    var cdirentry = fman.CreateDirectory(pdirentry, cdi.Name);
                                    dirdict[dirpath] = cdirentry;
                                }
                            }
                        }
                        foreach (var newfile in newfiles)
                        {
                            var nfi = new FileInfo(newfile);
                            GameArchiveDirectory ndirentry;
                            if (!dirdict.TryGetValue(nfi.DirectoryName, out ndirentry))
                            {
                                ndirentry = direntry;//fallback, shouldn't get here
                            }
                            filelist.Add(newfile);
                            dirdict[newfile] = ndirentry;
                        }

                        EnsureImportedFolder(game, direntry, CurrentFolder.ArchiveFolder);
                    }
                    else
                    { } //nothing to see here!
                }
                catch (Exception ex)
                {
                    MessageBoxEx.Show(this, ex.Message, "Unable to import folder");
                }
            }


            foreach (var fpath in filelist)
            {
                try
                {
                    if (!File.Exists(fpath))
                    {
                        continue;//this shouldn't happen...
                    }

                    var fi = new FileInfo(fpath);
                    var fname = fi.Name;

                    if (fi.Length > 0x3FFFFFFF)
                    {
                        MessageBoxEx.Show(this, "File " + fname + " is too big! Max 1GB supported.", "Unable to import file");
                        continue;
                    }

                    Cursor = Cursors.WaitCursor;

                    byte[] data = File.ReadAllBytes(fpath);

                    if (CurrentFolder.ArchiveFolder != null)
                    {
                        var archfldr = CurrentFolder.ArchiveFolder;
                        if (dirdict.ContainsKey(fpath))
                        {
                            archfldr = dirdict[fpath];
                        }

                        var entry = fman.CreateFile(archfldr, fname, data);

                        EnsureImportedArchive(game, entry, archfldr); //make sure structure is created if an archive was imported
                    }
                    else
                    {

                        var outfpath = Path.Combine(CurrentFolder.FullPath, fname);
                        File.WriteAllBytes(outfpath, data);
                        CurrentFolder.EnsureFile(outfpath);

                        //TODO: folders...
                    }

                    Cursor = Cursors.Default;
                }
                catch (Exception ex)
                {
                    MessageBoxEx.Show(this, ex.Message, "Unable to import file");
                }
            }

            RefreshMainListView();
        }
        private void CopySelected()
        {
            CopiedFiles.Clear();
            if (MainListView.SelectedIndices.Count <= 0) return;
            var fnames = new StringBuilder();
            foreach (int idx in MainListView.SelectedIndices)
            {
                if ((idx < 0) || (idx >= CurrentFiles.Count)) continue;
                var f = CurrentFiles[idx];
                CopiedFiles.Add(f);
                if (fnames.Length > 0) fnames.AppendLine();
                fnames.Append(f.Name);
            }
            if (fnames.Length > 0)
            {
                Clipboard.SetText(fnames.ToString());
            }
            UpdateStatus(CopiedFiles.Count.ToString() + " item" + ((CopiedFiles.Count != 1) ? "s" : "") + " copied");
        }
        private void CopyPath()
        {
            var game = CurrentFolder?.Game;

            if (MainListView.SelectedIndices.Count == 0)
            {
                Clipboard.SetText(CurrentFolder?.FullPath ?? game.GameFolder + "\\");
            }
            else if (MainListView.SelectedIndices.Count == 1)
            {
                var idx = MainListView.SelectedIndices[0];
                if ((idx < 0) || (idx >= CurrentFiles.Count)) return;
                var f = CurrentFiles[idx];
                if (f.FullPath != null)
                {
                    Clipboard.SetText(f.FullPath);
                }
            }
            else
            {
                StringBuilder sb = new StringBuilder();
                foreach (int idx in MainListView.SelectedIndices)
                {
                    if ((idx < 0) || (idx >= CurrentFiles.Count)) return;
                    var f = CurrentFiles[idx];
                    if (f.FullPath != null)
                    {
                        sb.AppendLine(f.FullPath);
                    }
                }
                Clipboard.SetText(sb.ToString());
            }
        }
        private void CopyPath(string path)
        {
            Clipboard.SetText(path);
        }
        private void CopyFileList()
        {
            StringBuilder sb = new StringBuilder();
            if (CurrentFiles != null)
            {
                foreach (var file in CurrentFiles)
                {
                    sb.AppendLine(file.Name);
                }
            }
            Clipboard.SetText(sb.ToString());
        }
        private void RenameSelected()
        {
            if (!EditMode) return;
            if (CurrentFolder?.IsSearchResults ?? false) return;
            if (MainListView.SelectedIndices.Count != 1) return;
            var idx = MainListView.SelectedIndices[0];
            if ((CurrentFiles != null) && (CurrentFiles.Count > idx))
            {
                var item = CurrentFiles[idx];
                string newname = Prompt.ShowDialog(this, "Enter the new name for this item:", "Rename item", item.Name);
                if (!string.IsNullOrEmpty(newname))
                {
                    RenameItem(item, newname);
                }
            }
        }
        private void RenameItem(MainListItem item, string newname)
        {
            if (!EditMode) return;
            if (item.Name == newname) return;
            if (CurrentFolder?.IsSearchResults ?? false) return;
            if (!IsFilenameOk(newname)) return; //new name contains invalid char(s). don't do anything

            var game = GetCurrentGame();
            var fman = GetFileManager(game);
            if (fman == null) return;

            var file = item.Folder?.Archive;
            var entry = item.GetGameArchiveEntry();

            try
            {
                if (file != null)
                {
                    //updates all items in the RPF with the new path - no actual file changes made here
                    fman.RenameArchive(file, newname);
                }
                if (entry != null)
                {
                    if (!EnsureArchiveEditable()) return;

                    //renaming an entry in an RPF
                    fman.RenameEntry(entry, newname);
                }
                else
                {
                    //renaming a filesystem item...
                    var dirinfo = new DirectoryInfo(item.FullPath);
                    var newpath = Path.Combine(dirinfo.Parent.FullName, newname);
                    if (item.FullPath.ToLowerInvariant() == newpath.ToLowerInvariant())
                    {
                        return;//filesystem tends to be case-insensitive... paths are the same
                    }
                    if ((item.Folder != null) && (item.Folder.Archive == null))
                    {
                        //renaming a filesystem folder...
                        Directory.Move(item.FullPath, newpath);
                    }
                    else
                    {
                        //renaming a filesystem file...
                        File.Move(item.FullPath, newpath);
                    }
                }

                if (item.Folder != null)
                {
                    RenameTreeFolder(item.Folder, newname);
                }

                RenameListItem(item, newname);

            }
            catch (Exception ex)
            {
                MessageBoxEx.Show(this, "Error renaming " + item.Path + ": " + ex.Message, "Unable to rename item");
                return;
            }

        }
        private void DeleteSelected()
        {
            if (!EditMode) return;
            if (CurrentFolder?.IsSearchResults ?? false) return;
            if (MainListView.SelectedIndices.Count <= 0) return;
            //if (MainListView.SelectedIndices.Count == 1) //is confirmation always really necessary?
            //{
            //    var item = CurrentFiles[MainListView.SelectedIndices[0]];
            //    if (MessageBox.Show("Are you sure you want to permantly delete " + item.Name + "?\nThis cannot be undone.", "Confirm delete", MessageBoxButtons.YesNo) != DialogResult.Yes)
            //    {
            //        return;
            //    }
            //}
            //else
            //{
            //    if (MessageBox.Show("Are you sure you want to permantly delete " + MainListView.SelectedIndices.Count.ToString() + " items?\nThis cannot be undone.", "Confirm delete", MessageBoxButtons.YesNo) != DialogResult.Yes)
            //    {
            //        return;
            //    }
            //}
            var delitems = new List<MainListItem>();
            foreach (int idx in MainListView.SelectedIndices)
            {
                if ((idx < 0) || (idx >= CurrentFiles.Count)) return;
                var f = CurrentFiles[idx];//this could change when deleting.. so need to use the temp list
                delitems.Add(f);
            }
            foreach (var f in delitems)
            {
                DeleteItem(f);
            }
        }
        private void DeleteItem(MainListItem item)
        {
            var fman = GetCurrentFileManager();
            if (fman == null) return;

            try
            {
                if (item.Folder?.Archive != null)
                {
                    //confirm deletion of RPF archives, just to be friendly.
                    if (MessageBoxEx.Show(this, "Are you sure you want to delete this archive?\n" + item.Path, "Confirm delete archive", MessageBoxButtons.YesNo) != DialogResult.Yes)
                    {
                        return;
                    }
                }
                else if ((item.Folder?.GetItemCount() ?? 0) > 0)
                {
                    //confirm deletion of non-empty folders, just to be friendly.
                    if (MessageBoxEx.Show(this, "Are you sure you want to delete this folder and all its contents?\n" + item.Path, "Confirm delete folder", MessageBoxButtons.YesNo) != DialogResult.Yes)
                    {
                        return;
                    }
                }

                var parent = item.Parent;
                if (parent.ArchiveFolder != null)
                {
                    //delete an item in an archive.
                    if (!EnsureArchiveEditable()) return;

                    var entry = item.GetGameArchiveEntry();

                    fman.DeleteEntry(entry);
                }
                else
                {
                    //delete an item in the filesystem.
                    if ((item.Folder != null) && (item.Folder.Archive == null))
                    {
                        Directory.Delete(item.FullPath);
                    }
                    else
                    {
                        File.Delete(item.FullPath);

                        item.Parent?.RemoveFile(item.FullPath);
                    }
                }


                if (item.Folder != null)
                {
                    RemoveTreeFolder(item.Folder);
                }

                RemoveListItem(item);

            }
            catch (Exception ex)
            {
                MessageBoxEx.Show(this, "Error deleting " + item.Path + ": " + ex.Message, "Unable to delete " + item.Name);
                return;
            }
        }
        private void DefragmentSelected()
        {
            if (!EditMode) return;
            if (CurrentFolder?.IsSearchResults ?? false) return;

            var fman = GetCurrentFileManager();
            if (fman == null) return;

            if (MainListView.SelectedIndices.Count != 1)
            {
                MessageBoxEx.Show(this, "Can only defragment one item at a time. Please have only one item selected.");
                return;
            }
            var idx = MainListView.SelectedIndices[0];
            if ((CurrentFiles == null) || (CurrentFiles.Count <= idx))
            {
                return;
            }

            var item = CurrentFiles[idx];
            var archive = item.Folder?.Archive;
            if (archive == null)
            {
                MessageBoxEx.Show(this, "Can only defragment archives!");
                return;
            }

            Form form = new Form()
            {
                Width = 450,
                Height = 250,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                Text = "Defragment Archive - CodeWalker by dexyfex",
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false
            };
            var addCtrl = new Func<Control, Control>(c => { form.Controls.Add(c); return c; });
            var addLabel = new Func<int, string, Control>((y, t) =>
            {
                return addCtrl(new Label() { Left = 30, Top = y, Width = 370, Height = 20, Text = t });
            });
            var rpfNameLabel = addLabel(20, "Archive: " + archive.Path);
            var curSizeLabel = addLabel(40, string.Empty);
            var newSizeLabel = addLabel(60, string.Empty);
            var redSizeLabel = addLabel(80, string.Empty);
            var statusLabel = addLabel(110, string.Empty);
            var progressBar = addCtrl(new ProgressBar() { Left = 30, Top = 130, Width = 370, Height = 20, Minimum = 0, Maximum = 1000, MarqueeAnimationSpeed = 50 }) as ProgressBar;
            var beginButton = addCtrl(new Button() { Text = "Begin Defragment", Left = 30, Top = 170, Width = 120 }) as Button;
            var closeButton = addCtrl(new Button() { Text = "Close", Left = 320, Top = 170, Width = 80 }) as Button;
            var inProgress = false;
            var updateProgress = new Action<string, float>((s, p) =>
            {
                form.Invoke(new Action(() =>
                {
                    statusLabel.Text = s;
                    progressBar.Value = Math.Max(0, Math.Min((int)(p * 1000), 1000));//p in range 0..1
                }));
            });
            var updateSizeLabels = new Action<bool>((init) =>
            {
                var curSize = archive.Size;
                var newSize = archive.GetDefragmentedSize();
                var redSize = curSize - newSize;
                curSizeLabel.Text = "Archive current size: " + TextUtil.GetBytesReadable(curSize);
                newSizeLabel.Text = "Defragmented size: " + TextUtil.GetBytesReadable(newSize);
                redSizeLabel.Text = "Size reduction: " + TextUtil.GetBytesReadable(redSize);
                if (init) statusLabel.Text = (redSize <= 0) ? "Defragmentation not required." : "Ready to defragment.";
            });
            var enableUi = new Action<bool>(enable =>
            {
                form.Invoke(new Action(() =>
                {
                    beginButton.Enabled = enable;
                    closeButton.Enabled = enable;
                }));
            });
            var defragment = new Action(() =>
            {
                Task.Run(() =>
                {
                    if (inProgress) return;
                    if (!EnsureArchiveEditable(archive)) return;
                    inProgress = true;
                    enableUi(false);
                    fman.Defragment(archive, updateProgress);
                    updateProgress("Defragment complete.", 1.0f);
                    enableUi(true);
                    form.Invoke(new Action(() => { updateSizeLabels(false); }));
                    inProgress = false;
                });
            });
            updateSizeLabels(true);
            beginButton.Click += (sender, e) => { defragment(); };
            closeButton.Click += (sender, e) => { form.Close(); };
            form.FormClosing += (s, e) => { e.Cancel = inProgress; };
            form.ShowDialog(this);
            RefreshMainListView();
        }
        private void SelectAll()
        {
            MainListView.SelectAllItems();
            UpdateSelectionUI();
        }
        private void ShowInExplorer(string path)
        {
            try
            {
                Process.Start("explorer", "/select, \"" + path + "\"");
            }
            catch (Exception ex)
            {
                UpdateErrorLog(ex.ToString());
            }
        }
        private void OpenFileLocation()
        {
            var ind = -1;
            if (MainListView.SelectedIndices.Count == 1)
            {
                ind = MainListView.SelectedIndices[0];
            }
            if (ind < 0) return;
            if ((CurrentFiles != null) && (CurrentFiles.Count > ind))
            {
                var file = CurrentFiles[ind];
                var path = file.Path.Replace('/', '\\');
                var bsind = path.LastIndexOf('\\');
                if (bsind > 0)
                {
                    path = path.Substring(0, bsind);
                }
                Navigate(path);
            }
        }
        private void OpenFolder()
        {
            var game = GetOrSelectGame();
            if (game == null) return;

            var folderPath = SelectFolder();
            if (string.IsNullOrEmpty(folderPath)) return;
            if (!Directory.Exists(folderPath)) return;

            foreach (var folder in ExtraRootFolders)
            {
                if (folder.FullPath == folderPath)
                {
                    Navigate(folder);
                    return;
                }
            }

            var root = new MainTreeFolder();
            root.FullPath = folderPath;
            root.Path = folderPath;
            root.Name = Path.GetFileName(Path.GetDirectoryName(folderPath));
            root.IsExtraFolder = true;
            root.Icon = FileTypeIcon.Folder;
            root.Game = game;
            ExtraRootFolders.Add(root);

            SaveExtraFolders();

            Task.Run(() =>
            {
                RefreshMainTreeViewRoot(root);

                Invoke(new Action(() =>
                {
                    MainTreeView.SelectedNode = root.TreeNode;
                }));
            });
        }
        private void CloseFolder(MainTreeFolder folder)
        {
            if (folder == null) return;
            if (folder.IsExtraFolder == false) return;

            folder.TreeNode.Remove();
            ExtraRootFolders.Remove(folder);

            SaveExtraFolders();
        }
        private void Paste()
        {
            if (!EditMode) return;
            if (CopiedFiles.Count == 0) return;
            if (CurrentFolder?.IsSearchResults ?? false) return;

            var game = GetCurrentGame();
            var fman = GetFileManager(game);
            if (fman == null) return;

            if (!EnsureCurrentFolderEditable()) return;

            if (!EnsureArchiveEditable() && (CurrentFolder.ArchiveFolder != null)) return;

            foreach (var file in CopiedFiles)
            {
                if (file.Parent?.FullPath == CurrentFolder?.FullPath) continue; //don't try to paste into the same folder
                if ((file.Folder == null) || (file.Folder.Archive != null)) //it's a file (not a folder) [todo: copy/paste folders..]
                {
                    var data = GetFileData(file, true);
                    if (data != null)
                    {
                        var fname = file.Name;
                        if (CurrentFolder.ArchiveFolder != null)
                        {
                            var archfldr = CurrentFolder.ArchiveFolder;
                            var entry = fman.CreateFile(archfldr, fname, data);

                            EnsureImportedArchive(game, entry, archfldr); //make sure structure is created if an archive was imported
                        }
                        else
                        {
                            var outfpath = Path.Combine(CurrentFolder.FullPath, fname);
                            File.WriteAllBytes(outfpath, data);
                            CurrentFolder.EnsureFile(outfpath);

                            //TODO: folders...
                        }

                    }
                }
            }


            RefreshMainListView();


        }






        private byte[] GetFileData(MainListItem file, bool compressed = false)
        {
            byte[] data = null;
            if (file.Folder != null)
            {
                var entry = file.Folder.Archive?.ParentFileInfo;
                if (entry != null)
                {
                    data = entry.Archive.ExtractFile(entry);//extract an archive from another.
                }
                else if (!string.IsNullOrEmpty(file.FullPath) && (file.Folder.Archive != null))
                {
                    data = File.ReadAllBytes(file.FullPath); //load archive file from filesystem
                }
            }
            else if (file.File != null) //load file from archive
            {
                if (file.File.Archive != null) //need the reference to the archive
                {
                    data = file.File.Archive.ExtractFile(file.File, compressed);
                }
                else
                { }
            }
            else if (!string.IsNullOrEmpty(file.FullPath))
            {
                data = File.ReadAllBytes(file.FullPath); //load file from filesystem
            }
            else
            { }
            return data;
        }


        private GameArchiveFileInfo CreateFileEntry(MainListItem item, string name, string path, ref byte[] data)
        {
            //this should only really be used when loading a file from the filesystem.
            var fman = GetFileManager(item);
            if (fman == null) return null;

            return fman.CreateFileEntry(name, path, ref data);
        }








        public void Search(string text)
        {
            if (!Ready) return;
            if (Searching) return;
            if (string.IsNullOrEmpty(text)) return;

            var term = text.ToLowerInvariant();
            var terms = term.Split(new[] { '*' }, StringSplitOptions.RemoveEmptyEntries);
            if (terms.Length == 0) return;

            SearchTextBox.Text = text;
            SearchButton.Image = SearchGlobalButton.Image;
            SearchButton.Text = SearchGlobalButton.Text;
            SearchButton.Checked = false;
            SearchGlobalButton.Checked = true;
            SearchFilterButton.Checked = false;

            SearchResults = new MainTreeFolder();
            SearchResults.Name = "Search Results: " + text;
            SearchResults.Path = SearchResults.Name;
            SearchResults.IsSearchResults = true;
            SearchResults.SearchTerm = text;
            SearchResults.Icon = FileTypeIcon.Folder;

            Navigate(SearchResults);

            SortDirection = SortOrder.None;
            MainListView.SetSortIcon(SortColumnIndex, SortDirection);
            MainListView.VirtualListSize = 0;

            CurrentFiles.Clear();

            UpdateStatus("Searching...");

            //Task.Run(() =>
            //{
            Searching = true;

            Cursor = Cursors.WaitCursor;

            int resultcount = 0;

            foreach (var root in RootFolders)
            {
                resultcount += root.Search(terms, this);
            }

            if (Searching)
            {
                Searching = false;
                UpdateStatus("Search complete. " + resultcount.ToString() + " items found.");
            }
            else
            {
                UpdateStatus("Search aborted. " + resultcount.ToString() + " items found.");
            }

            Cursor = Cursors.Default;

            //});
        }
        public void Filter(string text)
        {
            SearchGlobalButton.Checked = false;
            SearchFilterButton.Checked = !SearchFilterButton.Checked;
            SearchTextBox.Text = text;
            SearchButton.Image = SearchFilterButton.Image;
            SearchButton.Text = SearchFilterButton.Text;
            SearchButton.Checked = SearchFilterButton.Checked;

            FilterUpdate();
        }
        private void FilterUpdate()
        {
            var term = SearchTextBox.Text;
            var terms = term.Split(new[] { '*' }, StringSplitOptions.RemoveEmptyEntries);
            bool filterenabled = SearchFilterButton.Checked;
            if (filterenabled && (terms.Length > 0) && (!string.IsNullOrEmpty(term)))
            {
                var origfiles = CurrentFolder.GetListItems();
                var filtered = new List<MainListItem>();
                foreach (var file in origfiles)
                {
                    if (MainTreeFolder.SearchMatch(file.Name.ToLowerInvariant(), terms))
                    {
                        filtered.Add(file);
                    }
                }
                CurrentFiles = filtered;
            }
            else
            {
                CurrentFiles = CurrentFolder.GetListItems();
            }
            SortMainListView(SortColumnIndex, SortDirection); //sorts CurrentItems and sets VirtualListSize
        }
        public void AddSearchResult(MainListItem item)
        {
            if (SearchResults == null) return;
            if (SearchResults.ListItems != CurrentFiles) return;

            if (item != null)
            {
                var fman = GetFileManager(item);
                if (fman != null)
                {
                    item.CacheDetails(this, fman);
                    CurrentFiles.Add(item);
                }
                else
                { }
            }
            else
            {
                MainListView.VirtualListSize = CurrentFiles.Count;
            }
        }



        private void EnableEditMode(bool enable, bool warn = true)
        {
            if (EditMode == enable)
            {
                return;
            }

            if (enable && warn)
            {
                if (MessageBoxEx.Show(this, "While in edit mode, all changes are automatically saved.\nDo you want to continue?", "Warning - Entering edit mode", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                {
                    return;
                }
            }

            EditMode = enable;
            EditModeButton.Checked = enable;
            MainListView.LabelEdit = enable;

            EnsureEditModeWarning();
            UpdateSelectionUI();
        }
        private void EnsureEditModeWarning()
        {
            var fman = GetFileManager(CurrentFolder);
            var cpath = CurrentFolder?.FullPath ?? "";
            var rootpath = (fman != null) ? (fman.Folder + "\\") : "";
            if (cpath.StartsWith(rootpath, StringComparison.InvariantCultureIgnoreCase))
            {
                cpath = cpath.Substring(rootpath.Length);
            }
            bool mods = cpath.StartsWith("mods", StringComparison.InvariantCultureIgnoreCase);
            bool srch = CurrentFolder?.IsSearchResults ?? false;
            bool fsys = CurrentFolder?.ArchiveFolder == null;
            bool game = CurrentFolder?.Path != CurrentFolder?.FullPath;
            bool show = EditMode && !mods && !srch && (!fsys || game);
            int gap = 3;
            int bot = MainListView.Bottom;

            EditModeBaseWarningPanel.Top = gap;
            EditModeModsWarningPanel.Top = gap;
            EditModeModsWarningPanel.Visible = false;

            MainListView.Top = show ? EditModeBaseWarningPanel.Bottom + gap : gap;
            MainListView.Height = bot - MainListView.Top;
        }

        public bool EnsureArchiveEditable(GameArchive file = null)
        {
            if ((file == null) && (CurrentFolder.ArchiveFolder == null)) return false;

            var a = file ?? CurrentFolder.ArchiveFolder.Archive;

            if (a == null) return false;

            var confirm = new Func<string, string, bool>((msg, title) =>
            {
                return (MessageBoxEx.Show(this, msg, title, MessageBoxButtons.YesNo) == DialogResult.Yes);
            });

            return a.EnsureEditable(confirm);
        }
        public bool EnsureCurrentFolderEditable()
        {
            if (!EditMode) return false;

            var parentfldr = CurrentFolder.ArchiveFolder;
            var parentfullpath = CurrentFolder.FullPath;
            if ((parentfldr == null) && (string.IsNullOrEmpty(parentfullpath)))
            {
                MessageBoxEx.Show(this, "No parent folder selected! This shouldn't happen. Refresh the view and try again.");
                return false;
            }

            return true;
        }


        public string SelectFolder()
        {
            var selpath = SelectedFolderSetting.GetString();
            if (!string.IsNullOrEmpty(selpath))
            {
                FolderBrowserDialog.SelectedPath = selpath;
            }

            if (FolderBrowserDialog.ShowDialog() != DialogResult.OK) return "";
            string folderpath = FolderBrowserDialog.SelectedPath;
            if (!folderpath.EndsWith("\\")) folderpath += "\\";

            SelectedFolderSetting.Set(folderpath);

            return folderpath;
        }

        private bool IsFilenameOk(string name)
        {
            foreach (var ic in Path.GetInvalidFileNameChars())
            {
                if (name.Contains(ic))
                {
                    return false;
                }
            }
            return true;
        }




        private void TryPreviewItem(MainListItem item)
        {
            if (PreviewForm == null) return;

            var ft = item.FileType;
            var fe = item.File;
            if (fe == null) return;

            switch (ft.DefaultAction)
            {
                case FileTypeAction.ViewModels:
                case FileTypeAction.ViewTextures:
                    break;
                default: return;
            }

            var fman = GetFileManager(item);
            byte[] data = null;
            if (item.File != null) //really should refactor this....
            {
                //load file from archive
                if (item.File.Archive == null) return; //no archive? go no further
                data = item.File.Archive.ExtractFile(item.File);
            }
            else if (!string.IsNullOrEmpty(item.FullPath))
            {
                //load file from filesystem
                data = File.ReadAllBytes(item.FullPath);
            }

            if (data == null) return;

            if (ft.DefaultAction == FileTypeAction.ViewModels)
            {
                var pcp = fman.LoadPiecePack(fe, data, true);
                PreviewForm.LoadPiecePack(pcp, fman);
            }
            if (ft.DefaultAction == FileTypeAction.ViewTextures)
            {
                var txp = fman.LoadTexturePack(fe, data);
                PreviewForm.LoadTexturePack(txp);
            }

        }
        private void ToggleSelectionPreview()
        {
            if (PreviewForm == null)
            {
                ShowSelectionPreview();
            }
            else
            {
                CloseSelectionPreview();
            }

            SelectionPreviewButton.Checked = (PreviewForm != null);
        }
        private void ShowSelectionPreview()
        {
            PreviewForm = new PreviewForm(this);
            PreviewForm.StartPosition = FormStartPosition.Manual;
            PreviewForm.Location = new Point(Location.X + Width - 15, Location.Y);
            PreviewForm.Show();
            MainListView_SelectedIndexChanged(null, null);
        }
        private void CloseSelectionPreview()
        {
            PreviewForm.Close();
        }
        public void SelectionPreviewClosed()
        {
            PreviewForm = null;
            SelectionPreviewButton.Checked = false;
        }




        private void ShowTreeContextMenu(TreeNode n, Point p)
        {
            var f = n?.Tag as MainTreeFolder;

            bool filesys = ((f.ArchiveFolder == null) && (f.Archive == null));
            bool expanded = ((n != null) && (n.IsExpanded));
            bool collapsed = ((n != null) && (!n.IsExpanded));
            bool extrafldr = ((n?.Parent == null) && (f?.IsExtraFolder ?? false));

            if ((f.Archive != null) && (f.Archive.Parent == null))
            {
                filesys = true; //allow viewing root archives in explorer
            }

            TreeContextWinExplorerMenu.Enabled = filesys;
            TreeContextExpandMenu.Enabled = collapsed;
            TreeContextCollapseMenu.Enabled = expanded;
            TreeContextCloseFolderSeparator.Visible = extrafldr;
            TreeContextCloseFolderMenu.Visible = extrafldr;


            TreeContextMenu.Show(MainTreeView, p);

        }
        private void ShowListContextMenu(MainListItem item)
        {

            bool isitem = false;
            bool isfile = false;
            bool isfolder = false;
            bool isarchive = false;
            bool isfilesys = false;
            bool isarchfolder = (CurrentFolder?.ArchiveFolder != null);
            bool issearch = CurrentFolder?.IsSearchResults ?? false;
            bool canview = false;
            bool cananalyze = false;
            bool canexportxml = false;
            bool canextract = false;
            bool canimport = EditMode && !issearch;// && isarchfolder;
            bool cancreate = EditMode && !issearch;
            bool canedit = false;
            bool candefrag = false;
            bool canpaste = EditMode && (CopiedFiles.Count > 0);

            if (item != null)
            {
                var entry = item.GetGameArchiveEntry();
                isitem = true;
                isfilesys = (entry == null);
                isarchive = (item.Folder?.Archive != null);
                isfolder = (item.Folder != null);
                isfile = !isfolder;
                canview = CanViewFile(item);
                cananalyze = CanAnalyze(item);
                canexportxml = CanExportXml(item);
                canedit = EditMode && !issearch;
                canextract = isfile || (isarchive && !isfilesys);
                candefrag = isarchive && canedit;
            }

            if (cancreate)
            {
                ListContextNewMenu.DropDownItems.Clear();
                ListContextNewMenu.DropDownItems.Add(ListContextNewFolderMenu);
                ListContextNewMenu.DropDownItems.Add(ListContextNewArchiveMenu);

                var fman = GetCurrentFileManager();
                var cinfs = fman?.CreateInfos;
                if ((cinfs != null) && (cinfs.Count > 0))
                {
                    ListContextNewMenu.DropDownItems.Add(toolStripSeparator13);
                    foreach (var kvp in cinfs)
                    {
                        var ddi = new ToolStripMenuItem(kvp.Key + " file...", null, ListContextNewFileMenu_Click);
                        ddi.Tag = kvp.Value;
                        ListContextNewMenu.DropDownItems.Add(ddi);
                    }
                }
            }

            ListContextViewMenu.Enabled = canview;
            ListContextViewHexMenu.Enabled = isfile;
            ListContextViewAnalysisMenu.Visible = cananalyze;

            ListContextExportXmlMenu.Enabled = canexportxml;
            ListContextExtractRawMenu.Enabled = canextract;
            ListContextExtractUncompressedMenu.Enabled = isfile;

            ListContextNewMenu.Visible = cancreate;
            ListContextImportRawMenu.Visible = canimport;
            ListContextImportXmlMenu.Visible = canimport;
            ListContextImportSeparator.Visible = cancreate;

            ListContextCopyMenu.Enabled = isfile;
            ListContextCopyPathMenu.Enabled = isitem;
            ListContextPasteMenu.Enabled = canpaste;
            ListContextPasteMenu.Visible = EditMode;

            ListContextOpenFileLocationMenu.Visible = issearch;
            ListContextOpenFileLocationSeparator.Visible = issearch;

            ListContextRenameMenu.Visible = canedit;
            ListContextDeleteMenu.Visible = canedit;
            ListContextEditSeparator.Visible = canedit;

            ListContextDefragmentMenu.Visible = candefrag;
            ListContextDefragmentSeparator.Visible = candefrag;

            ListContextMenu.Show(Cursor.Position);

        }




        private void ChangeTheme(string theme)
        {
            Theme.ThemeSetting.Set(theme);
            Theme.Apply(this);
            UpdateSelectedThemeUI();
            Settings.Save();
        }
        private void UpdateSelectedThemeUI()
        {
            var theme = Theme.ThemeSetting.GetString().ToLowerInvariant();
            switch (theme)
            {
                case "windows":
                    ViewThemeWindowsMenu.Checked = true;
                    ViewThemeDarkMenu.Checked = false;
                    break;
                case "dark":
                    ViewThemeWindowsMenu.Checked = false;
                    ViewThemeDarkMenu.Checked = true;
                    break;
            }
        }


        private void UpdateSettingsUI()
        {
            OptionsStartInFolderValueMenu.Text = string.IsNullOrEmpty(StartFolderSetting.GetString()) ? "(Default)" : StartFolderSetting.GetString();
            OptionsStartInEditModeMenu.Checked = StartInEditModeSetting.GetBool();
            UpdateSelectedThemeUI();
        }



        private void SetView(View v)
        {

            MainListView.View = v;

            foreach (var item in ViewMenu.DropDownItems)
            {
                var menu = item as ToolStripMenuItem;
                if (menu != null)
                {
                    menu.Checked = false;
                }
            }

            switch (v)
            {
                case System.Windows.Forms.View.LargeIcon:
                    ViewLargeIconsMenu.Checked = true;
                    break;
                case System.Windows.Forms.View.SmallIcon:
                    ViewSmallIconsMenu.Checked = true;
                    break;
                case System.Windows.Forms.View.List:
                    ViewListMenu.Checked = true;
                    break;
                case System.Windows.Forms.View.Details:
                    ViewDetailsMenu.Checked = true;
                    break;
            }

        }



        private string GetDropFolder()
        {
            return Path.Combine(Path.GetTempPath(), "CodeXDrop");
        }
        private string CreateDropFolder()
        {
            string drop = GetDropFolder();
            if (!Directory.Exists(drop))
            {
                Directory.CreateDirectory(drop);
            }
            string dir = Path.Combine(drop, Guid.NewGuid().ToString());
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            return dir;
        }
        private void CleanupDropFolder()
        {
            string drop = GetDropFolder();
            if (Directory.Exists(drop))
            {
                try
                {
                    Directory.Delete(drop, true); //so broken :[
                }
                catch
                { } //not much we can do here...
            }
        }



        private void LoadExtraFolders()
        {
            var folders = ExtraFoldersSetting.GetString().Split(';');
            var games = new Dictionary<string, Game>();
            foreach (var kvp in GameFileManagers)
            {
                games[kvp.Key.ShortName] = kvp.Key;
            }
            ExtraRootFolders.Clear();
            foreach (var folder in folders)
            {
                var fparts = folder.Split('|');
                if (fparts.Length != 2) continue;
                if (games.TryGetValue(fparts[0], out var game) == false) continue;
                var folderPath = fparts[1];
                var root = new MainTreeFolder();
                root.FullPath = folderPath;
                root.Path = folderPath;
                root.Name = Path.GetFileName(Path.GetDirectoryName(folderPath));
                root.IsExtraFolder = true;
                root.Icon = FileTypeIcon.Folder;
                root.Game = game;
                ExtraRootFolders.Add(root);
            }
        }
        private void SaveExtraFolders()
        {
            var curfolders = ExtraFoldersSetting.GetString().Split(';');
            var newfolders = new List<string>();
            var games = new Dictionary<string, Game>();
            foreach (var kvp in GameFileManagers)
            {
                games[kvp.Key.ShortName] = kvp.Key;
            }
            foreach (var folder in ExtraRootFolders)
            {
                if (folder == null) continue;
                if (folder.Game == null) continue;
                newfolders.Add($"{folder.Game.ShortName}|{folder.FullPath}");
            }
            foreach (var curfolder in curfolders)
            {
                var cfparts = curfolder.Split('|');
                if (cfparts.Length != 2) continue;
                if (games.ContainsKey(cfparts[0]) == false)
                {
                    newfolders.Add(curfolder);
                }
            }
            var newsetting = string.Join(";", newfolders);
            ExtraFoldersSetting.Set(newsetting);
        }





        protected override void WndProc(ref Message m)
        {
            //handle back/forward buttons globally for all the form
            if (m.Msg == 0x319) //WM_APPCOMMAND
            {
                var cmd = (m.LParam.ToInt64() >> 16) & 0xFFF;
                if (cmd == 1) GoBack(); //APPCOMMAND_BROWSER_BACKWARD
                if (cmd == 2) GoForward(); //APPCOMMAND_BROWSER_FORWARD
            }
            base.WndProc(ref m);
        }

        private void ExploreForm_Load(object sender, EventArgs e)
        {
            Init();
        }
        private void ExploreForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            ClearMainTreeView();
            CleanupDropFolder();
            Settings.Save();
        }

        private void MainTreeView_AfterSelect(object sender, TreeViewEventArgs e)
        {
            var prev = CurrentFolder;
            CurrentFolder = e.Node?.Tag as MainTreeFolder;
            LocationTextBox.Text = CurrentFolder?.Path ?? "";
            if (!string.IsNullOrEmpty(CurrentFolder?.SearchTerm))
            {
                SearchTextBox.Text = CurrentFolder.SearchTerm;
            }
            RefreshMainListView();
            NavigateComplete(prev);
        }
        private void MainTreeView_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {

                // Point where the mouse is clicked.
                Point p = new Point(e.X, e.Y);

                // Get the node that the user has clicked.
                TreeNode node = MainTreeView.GetNodeAt(p);
                if (node != null)
                {

                    // Select the node the user has clicked.
                    // The node appears selected until the menu is displayed on the screen.
                    //var oldNode = MainTreeView.SelectedNode;
                    MainTreeView.SelectedNode = node;

                    ShowTreeContextMenu(node, p);

                    // Highlight the selected node.
                    //MainTreeView.SelectedNode = oldNode;
                }
            }
        }

        private void MainListView_RetrieveVirtualItem(object sender, RetrieveVirtualItemEventArgs e)
        {
            var lvi = new ListViewItem();
            if ((CurrentFiles != null) && (e.ItemIndex < CurrentFiles.Count))
            {
                var file = CurrentFiles[e.ItemIndex];
                var fld = file.Folder;
                lvi.Tag = file;
                lvi.Text = file.Name;
                lvi.ToolTipText = file.Path;
                lvi.ImageIndex = (int)file.Icon;
                lvi.SubItems.Add(file.FileTypeText); //type column
                lvi.SubItems.Add(file.FileSizeText); //size column
                lvi.SubItems.Add(file.Attributes); //attributes column
                lvi.SubItems.Add(file.Path); //path column
            }
            e.Item = lvi;
        }
        private void MainListView_ColumnClick(object sender, ColumnClickEventArgs e)
        {
            var newdir = SortDirection;
            var idx = e.Column;
            if (idx == SortColumnIndex)
            {
                switch (SortDirection)
                {
                    case SortOrder.None: newdir = SortOrder.Ascending; break;
                    case SortOrder.Ascending: newdir = SortOrder.Descending; break;
                    case SortOrder.Descending: newdir = SortOrder.Ascending; break;
                }
            }

            SortMainListView(idx, newdir);
        }
        private void MainListView_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                MainListItem item = null;
                if ((MainListView.FocusedItem != null) && (MainListView.FocusedItem.Bounds.Contains(e.Location)))
                {
                    item = MainListView.FocusedItem.Tag as MainListItem;
                }
                ShowListContextMenu(item);
            }

            UpdateSelectionUI(); //need to use this instead of SelectedIndexChanged because of shift-click bug :/
        }
        private void MainListView_KeyDown(object sender, KeyEventArgs e)
        {
            var ctrl = (e.Control && !e.Shift);
            var ctrlshft = (e.Control && e.Shift);
            var shft = (e.Shift && !e.Control);

            switch (e.KeyCode)
            {
                case Keys.P:
                    if (ctrl) ViewSelected();
                    break;
                case Keys.H:
                    if (ctrl) ViewSelectedHex();
                    break;
                case Keys.S:
                    if (ctrl) ExportXml();
                    break;
                case Keys.E:
                    if (ctrlshft) ExtractAll();
                    else if (ctrl) ExtractRaw();
                    break;
                case Keys.Insert:
                    if (shft) ImportXmlDialog();
                    else if (!ctrl) ImportRaw();
                    break;
                case Keys.C:
                    if (ctrlshft) CopyPath();
                    else if (ctrl) CopySelected();
                    break;
                case Keys.V:
                    if (ctrl) Paste();
                    break;
                case Keys.F2:
                    RenameSelected();
                    break;
                case Keys.Delete:
                    if (shft) DeleteSelected();
                    break;
                case Keys.A:
                    if (ctrl) SelectAll();
                    break;
            }
        }
        private void MainListView_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.Control || (e.KeyCode == Keys.ControlKey)) return;
            UpdateSelectionUI(); //need to use this instead of SelectedIndexChanged because of shift-click bug :/
        }
        private void MainListView_ItemActivate(object sender, EventArgs e)
        {
            if (MainListView.SelectedIndices.Count == 1)
            {
                var idx = MainListView.SelectedIndices[0];
                if ((idx >= 0) && (idx < CurrentFiles.Count))
                {
                    var file = CurrentFiles[idx];
                    if (file.Folder != null)
                    {
                        Navigate(file.Folder);
                    }
                    else
                    {
                        //a file was activated. open it... (or, perform "default action"?)
                        View(file);
                    }
                }
            }
            else
            {
                //how to activate multiple items? open files?
            }
        }
        private void MainListView_AfterLabelEdit(object sender, LabelEditEventArgs e)
        {
            if ((CurrentFiles != null) && (CurrentFiles.Count > e.Item) && (!string.IsNullOrEmpty(e.Label)))
            {
                RenameItem(CurrentFiles[e.Item], e.Label);
            }
        }
        private void MainListView_ItemDrag(object sender, ItemDragEventArgs e)
        {
            if (MainListView.SelectedIndices.Count <= 0) return;

            var dir = CreateDropFolder();
            var filenames = new List<string>();
            var errors = new List<string>();

            Cursor = Cursors.WaitCursor;

            var writeFile = new Action<MainListItem, string, bool>((file, outdir, addfilename) =>
            {
                if (file.FileSize > 0x6400000) //100MB
                {
                    errors.Add(file.Name + " is greater than 100MB, drag-drop for large files is disabled.");
                    return;
                }
                try
                {
                    var data = GetFileData(file, true);
                    var filename = Path.Combine(outdir, file.Name);
                    File.WriteAllBytes(filename, data);
                    if (addfilename)
                    {
                        filenames.Add(filename);
                    }
                }
                catch (Exception ex)
                {
                    errors.Add(ex.ToString());
                }
            });

            for (int i = 0; i < MainListView.SelectedIndices.Count; i++)
            {
                var idx = MainListView.SelectedIndices[i];
                if ((idx < 0) || (idx >= CurrentFiles.Count)) continue;
                var file = CurrentFiles[idx];
                if ((file.Folder == null) || (file.Folder.Archive != null))
                {
                    //item is a file (or RPF archive).
                    writeFile(file, dir, true);
                }
                else
                {
                    //item is a folder.
                    var parentpath = file.Parent.Path;
                    var folderstack = new Stack<MainTreeFolder>();
                    folderstack.Push(file.Folder);
                    while (folderstack.Count > 0)
                    {
                        var folder = folderstack.Pop();
                        var folderitems = folder.GetListItems();
                        var relpath = folder.Path.Replace(parentpath, "");
                        var abspath = dir + relpath;
                        if (!Directory.Exists(abspath))
                        {
                            Directory.CreateDirectory(abspath); //create the temp directory...
                        }
                        foreach (var item in folderitems)
                        {
                            if ((item.Folder == null) || (item.Folder.Archive != null))
                            {
                                writeFile(item, abspath, false);
                            }
                            else
                            {
                                folderstack.Push(item.Folder);
                            }
                        }
                    }
                    filenames.Add(dir + "\\" + file.Name);
                }
            }

            Cursor = Cursors.Default;

            if (filenames.Count > 0)
            {
                DataObject dataobj = new DataObject(DataFormats.FileDrop, filenames.ToArray());
                DoDragDrop(dataobj, DragDropEffects.Copy);
            }
            else
            {
                if (errors.Count > 0)
                {
                    MessageBoxEx.Show(this, "Errors encountered while dragging:\n" + string.Join("\n", errors.ToArray()));
                }
            }
        }
        private void MainListView_DragEnter(object sender, DragEventArgs e)
        {
            if (!EditMode) return;
            if (CurrentFolder?.IsSearchResults ?? false) return;
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                var files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if ((files != null) && (files.Length > 0))
                {
                    if (!files[0].StartsWith(GetDropFolder(), StringComparison.InvariantCultureIgnoreCase)) //don't dry to drop on ourselves...
                    {
                        e.Effect = DragDropEffects.Copy;
                    }
                }
            }
        }
        private void MainListView_DragDrop(object sender, DragEventArgs e)
        {
            if (!EditMode) return;
            if (CurrentFolder?.IsSearchResults ?? false) return;
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                var files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if ((files == null) || (files.Length <= 0)) return;
                if (files[0].StartsWith(GetDropFolder(), StringComparison.InvariantCultureIgnoreCase)) return; //don't dry to drop on ourselves...

                //Import as raw regardless of file type while pressing shift
                if ((e.KeyState & 4) == 4)
                {
                    ImportRaw(files);
                    return;
                }

                var xml = files.Where(x => x.EndsWith(".xml") && (x.IndexOf('.') != x.LastIndexOf('.')));
                var raw = files.Except(xml);

                if (raw.Count() > 0) ImportRaw(raw.ToArray());
                if (xml.Count() > 0) ImportXml(xml.ToArray());
            }
        }
        private void MainListView_SelectedIndexChanged(object sender, EventArgs e)
        {
            var ind = -1;
            if (MainListView.SelectedIndices.Count == 1)
            {
                ind = MainListView.SelectedIndices[0];
            }
            if (ind < 0) return;
            if ((CurrentFiles != null) && (CurrentFiles.Count > ind))
            {
                var file = CurrentFiles[ind];
                TryPreviewItem(file);
            }
        }

        private void FileConfigureGamesMenu_Click(object sender, EventArgs e)
        {
            var f = new GamesForm();
            f.ShowDialog(this);

            if (f.GamesChanged)
            {
                ClearMainTreeView();
                InitGames();
                Init();
            }

        }
        private void FileOpenFolderMenu_Click(object sender, EventArgs e)
        {
            OpenFolder();
        }
        private void FileExitMenu_Click(object sender, EventArgs e)
        {
            Close();
        }
        private void EditViewMenu_Click(object sender, EventArgs e)
        {
            ViewSelected();
        }
        private void EditViewHexMenu_Click(object sender, EventArgs e)
        {
            ViewSelectedHex();
        }
        private void EditViewAnalysisMenu_Click(object sender, EventArgs e)
        {
            ViewSelectedAnalysis();
        }
        private void EditExportXmlMenu_Click(object sender, EventArgs e)
        {
            ExportXml();
        }
        private void EditExtractRawMenu_Click(object sender, EventArgs e)
        {
            ExtractRaw();
        }
        private void EditImportXmlMenu_Click(object sender, EventArgs e)
        {
            ImportXmlDialog();
        }
        private void EditImportRawMenu_Click(object sender, EventArgs e)
        {
            ImportRaw();
        }
        private void EditCopyMenu_Click(object sender, EventArgs e)
        {
            CopySelected();
        }
        private void EditCopyPathMenu_Click(object sender, EventArgs e)
        {
            CopyPath();
        }
        private void EditCopyFileListMenu_Click(object sender, EventArgs e)
        {
            CopyFileList();
        }
        private void EditPasteMenu_Click(object sender, EventArgs e)
        {
            Paste();
        }
        private void EditRenameMenu_Click(object sender, EventArgs e)
        {
            RenameSelected();
        }
        private void EditDeleteMenu_Click(object sender, EventArgs e)
        {
            DeleteSelected();
        }
        private void EditSelectAllMenu_Click(object sender, EventArgs e)
        {
            SelectAll();
        }
        private void ViewLargeIconsMenu_Click(object sender, EventArgs e)
        {
            SetView(System.Windows.Forms.View.LargeIcon);
        }
        private void ViewSmallIconsMenu_Click(object sender, EventArgs e)
        {
            SetView(System.Windows.Forms.View.SmallIcon);
        }
        private void ViewListMenu_Click(object sender, EventArgs e)
        {
            SetView(System.Windows.Forms.View.List);
        }
        private void ViewDetailsMenu_Click(object sender, EventArgs e)
        {
            SetView(System.Windows.Forms.View.Details);
        }
        private void ViewThemeWindowsMenu_Click(object sender, EventArgs e)
        {
            ChangeTheme("windows");
        }
        private void ViewThemeDarkMenu_Click(object sender, EventArgs e)
        {
            ChangeTheme("dark");
        }
        private void ToolsBinSearchMenu_Click(object sender, EventArgs e)//TODO
        {
            var f = new BinarySearchForm(this);
            f.Show();
        }
        private void ToolsHashGeneratorMenu_Click(object sender, EventArgs e)//TODO
        {
            var f = new HashGenForm(this);
            f.Show();
        }
        private void ToolsHashLookupMenu_Click(object sender, EventArgs e)//TODO
        {
            var f = new HashLookupForm(this);
            f.Show();
        }
        private void ToolsAudioExplorerMenu_Click(object sender, EventArgs e)//TODO
        {
            MessageBoxEx.Show(this, "CodeX Audio Explorer TODO!");
            //var f = new AudioExplorerForm(GetFileCache());
            //f.Show(this);
        }
        private void OptionsStartInEditModeMenu_Click(object sender, EventArgs e)
        {
            OptionsStartInEditModeMenu.Checked = !OptionsStartInEditModeMenu.Checked;
            StartInEditModeSetting.Set(OptionsStartInEditModeMenu.Checked);
        }
        private void OptionsStartInFolderDefaultMenu_Click(object sender, EventArgs e)
        {
            StartFolderSetting.Set(string.Empty);
            OptionsStartInFolderValueMenu.Text = "(Default)";
        }
        private void OptionsStartInFolderCurrentMenu_Click(object sender, EventArgs e)
        {
            if (CurrentFolder == null) return;
            StartFolderSetting.Set(CurrentFolder.Path);
            OptionsStartInFolderValueMenu.Text = string.IsNullOrEmpty(CurrentFolder.Path) ? "(Default)" : CurrentFolder.Path;
        }

        private void BackButton_ButtonClick(object sender, EventArgs e)
        {
            GoBack();
        }
        private void BackListButton_Click(object sender, EventArgs e)
        {
            var step = (sender as ToolStripItem)?.Tag as MainTreeFolder;
            if (step == null) return;
            GoBack(step);
        }
        private void ForwardButton_ButtonClick(object sender, EventArgs e)
        {
            GoForward();
        }
        private void ForwardListButton_Click(object sender, EventArgs e)
        {
            var step = (sender as ToolStripItem)?.Tag as MainTreeFolder;
            if (step == null) return;
            GoForward(step);
        }
        private void UpButton_ButtonClick(object sender, EventArgs e)
        {
            GoUp();
        }
        private void UpListButton_Click(object sender, EventArgs e)
        {
            var step = (sender as ToolStripItem)?.Tag as MainTreeFolder;
            if (step == null) return;
            GoUp(step);
        }
        private void LocationTextBox_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == 13)
            {
                Navigate(LocationTextBox.Text);
                e.Handled = true;
            }
        }
        private void LocationTextBox_Enter(object sender, EventArgs e)
        {
            BeginInvoke(new Action(() => LocationTextBox.SelectAll()));
        }
        private void GoButton_Click(object sender, EventArgs e)
        {
            Navigate(LocationTextBox.Text);
        }
        private void RefreshButton_Click(object sender, EventArgs e)
        {
            Task.Run(() =>
            {
                RefreshMainTreeView();
            });
        }
        private void EditModeButton_Click(object sender, EventArgs e)
        {
            EnableEditMode(!EditMode);
        }
        private void SelectionPreviewButton_Click(object sender, EventArgs e)
        {
            ToggleSelectionPreview();
        }
        private void SearchTextBox_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == 13)
            {
                SearchButton_ButtonClick(sender, e);
                e.Handled = true;
            }
        }
        private void SearchTextBox_TextChanged(object sender, EventArgs e)
        {
            if (SearchFilterButton.Checked)
            {
                FilterUpdate();
            }
        }
        private void SearchTextBox_Enter(object sender, EventArgs e)
        {
            BeginInvoke(new Action(() => SearchTextBox.SelectAll()));
        }
        private void SearchButton_ButtonClick(object sender, EventArgs e)
        {
            if (SearchGlobalButton.Checked)
            {
                Search(SearchTextBox.Text);
            }
            else
            {
                Filter(SearchTextBox.Text);
            }
        }
        private void SearchGlobalButton_Click(object sender, EventArgs e)
        {
            Search(SearchTextBox.Text);
        }
        private void SearchFilterButton_Click(object sender, EventArgs e)
        {
            Filter(SearchTextBox.Text);
        }

        private void TreeContextCopyPathMenu_Click(object sender, EventArgs e)
        {
            var f = MainTreeView.SelectedNode?.Tag as MainTreeFolder;
            if (f != null)
            {
                CopyPath(f.FullPath);
            }
        }
        private void TreeContextWinExplorerMenu_Click(object sender, EventArgs e)
        {
            var folder = MainTreeView.SelectedNode?.Tag as MainTreeFolder;
            var path = folder?.FullPath ?? (CurrentFolder?.Game?.GameFolder) ?? "";
            ShowInExplorer(path);
        }
        private void TreeContextExpandMenu_Click(object sender, EventArgs e)
        {
            if (MainTreeView.SelectedNode != null)
            {
                MainTreeView.SelectedNode.Expand();
            }
        }
        private void TreeContextCollapseMenu_Click(object sender, EventArgs e)
        {
            if (MainTreeView.SelectedNode != null)
            {
                MainTreeView.SelectedNode.Collapse();
            }
        }
        private void TreeContextCollapseAllMenu_Click(object sender, EventArgs e)
        {
            var seln = MainTreeView.SelectedNode;
            foreach (TreeNode root in MainTreeView.Nodes)
            {
                foreach (TreeNode n in root.Nodes)
                {
                    n.Collapse(false); //collapse the first level nodes (not the roots)
                }
            }
            if (MainTreeView.SelectedNode != seln)
            {
                TreeViewEventArgs tve = new TreeViewEventArgs(MainTreeView.SelectedNode);
                MainTreeView_AfterSelect(MainTreeView, tve); //for some reason, this event doesn't get raised when the selected node changes here
            }
        }
        private void TreeContextCloseFolderMenu_Click(object sender, EventArgs e)
        {
            var folder = MainTreeView.SelectedNode?.Tag as MainTreeFolder;
            CloseFolder(folder);
        }

        private void ListContextViewMenu_Click(object sender, EventArgs e)
        {
            ViewSelected();
        }
        private void ListContextViewHexMenu_Click(object sender, EventArgs e)
        {
            ViewSelectedHex();
        }
        private void ListContextViewAnalysisMenu_Click(object sender, EventArgs e)
        {
            ViewSelectedAnalysis();
        }
        private void ListContextExportXmlMenu_Click(object sender, EventArgs e)
        {
            ExportXml();
        }
        private void ListContextExtractRawMenu_Click(object sender, EventArgs e)
        {
            ExtractRaw();
        }
        private void ListContextExtractUncompressedMenu_Click(object sender, EventArgs e)
        {
            ExtractUncompressed();
        }
        private void ListContextNewFolderMenu_Click(object sender, EventArgs e)
        {
            NewFolder();
        }
        private void ListContextNewArchiveMenu_Click(object sender, EventArgs e)
        {
            NewArchive();
        }
        private void ListContextNewFileMenu_Click(object sender, EventArgs e)//TODO!!!
        {
            if (sender is ToolStripMenuItem ddi)
            {
                if (ddi.Tag is FileCreateInfo fci)
                {
                    NewFile(fci);
                }
            }
        }
        private void ListContextImportXmlMenu_Click(object sender, EventArgs e)
        {
            ImportXmlDialog();
        }
        private void ListContextImportRawMenu_Click(object sender, EventArgs e)
        {
            ImportRaw();
        }
        private void ListContextCopyMenu_Click(object sender, EventArgs e)
        {
            CopySelected();
        }
        private void ListContextCopyPathMenu_Click(object sender, EventArgs e)
        {
            CopyPath();
        }
        private void ListContextCopyFileListMenu_Click(object sender, EventArgs e)
        {
            CopyFileList();
        }
        private void ListContextPasteMenu_Click(object sender, EventArgs e)
        {
            Paste();
        }
        private void ListContextOpenFileLocationMenu_Click(object sender, EventArgs e)
        {
            OpenFileLocation();
        }
        private void ListContextRenameMenu_Click(object sender, EventArgs e)
        {
            RenameSelected();
        }
        private void ListContextDeleteMenu_Click(object sender, EventArgs e)
        {
            DeleteSelected();
        }
        private void ListContextDefragmentMenu_Click(object sender, EventArgs e)
        {
            DefragmentSelected();
        }
        private void ListContextSelectAllMenu_Click(object sender, EventArgs e)
        {
            SelectAll();
        }

    }


    public class MainTreeFolder
    {
        public string Name { get; set; }
        public string Path { get; set; }
        public string FullPath { get; set; }
        public Game Game { get; set; }
        public GameArchive Archive { get; set; }
        public GameArchiveDirectory ArchiveFolder { get; set; }
        public List<string> Files { get; set; }
        public MainTreeFolder Parent { get; set; }
        public List<MainTreeFolder> Children { get; set; }
        public List<MainListItem> ListItems { get; set; }
        public TreeNode TreeNode { get; set; }
        public bool IsSearchResults { get; set; }
        public string SearchTerm { get; set; }
        public bool IsExtraFolder { get; set; }
        public FileTypeIcon Icon { get; set; }

        public void AddFile(string file)
        {
            if (Files == null) Files = new List<string>();
            Files.Add(file);
        }
        public void AddChild(MainTreeFolder child)
        {
            if (Children == null) Children = new List<MainTreeFolder>();
            Children.Add(child);
            child.Parent = this;
        }
        public void AddChildToHierarchy(MainTreeFolder child)
        {
            var relpath = child.Path.Replace(Path + "\\", "");
            var idx = relpath.IndexOf('\\');
            var lidx = 0;
            var parent = this;
            while (idx > 0)
            {
                var pname = relpath.Substring(lidx, idx - lidx);
                if (parent.Children == null) break;
                foreach (var tc in parent.Children)
                {
                    if (tc.Name.Equals(pname, StringComparison.InvariantCultureIgnoreCase))
                    {
                        parent = tc;
                        break;
                    }
                }
                lidx = idx + 1;
                if (lidx >= relpath.Length) break;
                idx = relpath.IndexOf('\\', lidx);
            }
            parent.AddChild(child);
        }

        public void EnsureFile(string file)
        {
            if (Files != null)
            {
                if (Files.Contains(file)) return;
            }
            AddFile(file);
        }
        public void RemoveFile(string file)
        {
            if (Files != null)
            {
                Files.Remove(file);
            }
        }

        public List<MainListItem> GetListItems()
        {
            if (ListItems == null)
            {
                ListItems = new List<MainListItem>();
                var rootpath = Game?.GameFolder;
                var prepath = Game?.GamePathPrefix ?? "";

                if (Children != null)
                {
                    foreach (var child in Children)
                    {
                        ListItems.Add(new MainListItem(child));
                    }
                }
                if (Files != null)
                {
                    foreach (var file in Files)
                    {
                        ListItems.Add(new MainListItem(file, prepath, rootpath, this));
                    }
                }
                if ((ArchiveFolder != null) && (ArchiveFolder.Files != null))
                {
                    foreach (var file in ArchiveFolder.Files)
                    {
                        if (file.IsArchive) continue; //archive files are already added..
                        ListItems.Add(new MainListItem(file, prepath, rootpath, this));
                    }
                }
            }
            return ListItems;
        }
        public int GetItemCount()
        {
            int ic = 0;
            if (Children != null) ic += Children.Count;
            if (Files != null) ic += Files.Count;
            if ((ArchiveFolder != null) && (ArchiveFolder.Files != null))
            {
                foreach (var file in ArchiveFolder.Files)
                {
                    if (file.IsArchive) continue; //archive files are already added..
                    ic++;
                }
            }
            return ic;
        }

        public string GetToolText()
        {
            if (string.IsNullOrEmpty(Path)) return Name;
            return Path;
        }

        public int Search(string[] terms, ExploreForm form)
        {
            int resultcount = 0;
            //if (!form.Searching) return resultcount;

            ////##form.UpdateStatus("Searching " + Path + "...");

            if (SearchMatch(Name.ToLowerInvariant(), terms))
            {
                form.AddSearchResult(new MainListItem(this));
                resultcount++;
            }

            var rootpath = Game.GameFolder;
            var prepath = Game.GamePathPrefix;

            if (Files != null)
            {
                foreach (var file in Files)
                {
                    //if (!form.Searching) return resultcount;
                    var fi = new FileInfo(file);
                    if (SearchMatch(fi.Name.ToLowerInvariant(), terms))
                    {
                        form.AddSearchResult(new MainListItem(file, prepath, rootpath, this));
                        resultcount++;
                    }
                }
            }
            if ((ArchiveFolder != null) && (ArchiveFolder.Files != null))
            {
                foreach (var file in ArchiveFolder.Files)
                {
                    //if (!form.Searching) return resultcount;
                    if (file.IsArchive) continue; //don't search archive files..
                    if (SearchMatch(file.NameLower, terms))
                    {
                        form.AddSearchResult(new MainListItem(file, prepath, rootpath, this));
                        resultcount++;
                    }
                }
            }

            if (Children != null)
            {
                foreach (var child in Children)
                {
                    //if (!form.Searching) return resultcount;
                    resultcount += child.Search(terms, form);
                }
            }

            form.AddSearchResult(null);

            return resultcount;
        }
        public static bool SearchMatch(string test, string[] terms)
        {
            int startidx = 0;
            for (int i = 0; i < terms.Length; i++)
            {
                if (startidx >= test.Length) return false;
                var term = terms[i];
                var idx = test.IndexOf(term, startidx);
                if (idx < 0) return false;
                startidx = idx + term.Length;
            }
            return true;
        }

        public void Clear()
        {
            Archive = null;
            ArchiveFolder = null;
            Files = null;
            Parent = null;
            Children = null;
            ListItems = null;
            TreeNode = null;
        }

        public MainTreeFolder TryFindSubFolder(string pathl)
        {
            if (pathl.StartsWith(Path, StringComparison.InvariantCultureIgnoreCase) == false) return null;
            var folder = this;
            while (folder.Children != null)
            {
                var found = (MainTreeFolder)null;
                foreach (var child in folder.Children)
                {
                    if (pathl.StartsWith(child.Path, StringComparison.InvariantCultureIgnoreCase))
                    {
                        found = child;
                        break;
                    }
                }
                if (found == null) break;
                folder = found;
            }
            return folder;
        }

        public override string ToString()
        {
            return Name;
        }
    }

    public class MainListItem
    {
        public string Name { get; set; }
        public MainTreeFolder Parent { get; set; }
        public MainTreeFolder Folder { get; set; }
        public GameArchiveFileInfo File { get; set; }
        public string Path { get; set; }
        public string FullPath { get; set; }

        public FileTypeInfo FileType { get; set; }
        public string FileTypeText { get; set; }
        public long FileSize { get; set; }
        public string FileSizeText { get; set; }
        public string Attributes { get; set; }
        public FileTypeIcon Icon { get; set; }


        public MainListItem(MainTreeFolder f)
        {
            Parent = f?.Parent;
            Folder = f;
            Name = f.Name;
            Path = f.Path;
            FullPath = f.FullPath;
        }
        public MainListItem(string file, string prepath, string rootpath, MainTreeFolder parent)
        {
            Parent = parent;
            Name = new FileInfo(file).Name;
            Path = prepath + file.Replace(rootpath, "").Substring(1);
            FullPath = file;
        }
        public MainListItem(GameArchiveFileInfo file, string prepath, string rootpath, MainTreeFolder parent)
        {
            Parent = parent;
            File = file;
            Name = file.Name;
            Path = prepath + file.Path;
            FullPath = rootpath + "\\" + file.Path;
        }

        public override string ToString()
        {
            return Name;
        }

        public void CacheDetails(ExploreForm form, FileManager fman)
        {
            var fld = Folder;
            FileType = fman.GetFileType(Name);
            FileTypeText = FileType.Name;
            FileSizeText = "";
            Attributes = "";
            Icon = FileType.Icon;
            if (File != null)
            {
                FileSize = File.Size;
                FileSizeText = TextUtil.GetBytesReadable(FileSize);
                Attributes = File.Attributes;
            }
            else if (fld != null)
            {
                if (fld.Archive != null)
                {
                    FileSize = fld.Archive.Size;
                    FileSizeText = TextUtil.GetBytesReadable(FileSize);
                    Attributes += fld.Archive.Attributes;
                }
                else
                {
                    FileTypeText = "Folder";
                    Icon = FileTypeIcon.Folder;
                    var ic = fld.GetItemCount();
                    FileSize = ic;
                    FileSizeText = ic.ToString() + " item" + ((ic != 1) ? "s" : "");
                }
            }
            else
            {
                var fi = new FileInfo(FullPath);
                if (fi.Exists)
                {
                    FileSize = fi.Length;
                    FileSizeText = TextUtil.GetBytesReadable(fi.Length);
                }
            }

        }

        public int SortCompare(MainListItem i, int col, SortOrder dir)
        {
            var desc = (dir == SortOrder.Descending);
            if (Folder != null)
            {
                if (i.Folder == null) return desc ? 1 : -1;
            }
            else if (i.Folder != null)
            {
                return desc ? -1 : 1;
            }

            var i1 = this;
            var i2 = i;
            if (desc)
            {
                i1 = i;
                i2 = this;
            }

            switch (col)
            {
                default:
                case 0: //Name column
                    return i1.Name.CompareTo(i2.Name);
                case 1: //Type column
                    var ftc = i1.FileTypeText.CompareTo(i2.FileTypeText);
                    if (ftc == 0) return i1.Name.CompareTo(i2.Name); //same type, sort by name...
                    return ftc;
                case 2: //Size column
                    return i1.FileSize.CompareTo(i2.FileSize);
                case 3: //Attributes column
                    var ac = i1.Attributes.CompareTo(i2.Attributes);
                    if (ac == 0) return i1.Name.CompareTo(i2.Name); //same attributes, sort by name...
                    return ac;
                case 4: //path column
                    return i1.Path.CompareTo(i2.Path);
            }

            //return i1.Name.CompareTo(i2.Name);
        }

        public GameArchiveEntry GetGameArchiveEntry()
        {
            var file = Folder?.Archive;
            var fldr = Folder?.ArchiveFolder;
            GameArchiveEntry entry = File;
            if (entry == null)
            {
                if (file != null)
                {
                    //for an RPF file, get its entry in the parent (if any).
                    entry = file.ParentFileInfo;
                }
                else if (fldr != null)
                {
                    //RPF folders are referenced in the item.Folder
                    entry = fldr;
                }
            }
            return entry;
        }

    }

}
