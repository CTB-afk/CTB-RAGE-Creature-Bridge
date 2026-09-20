using CodeX.Core.Engine;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.Editor
{

    public class ProjectManager
    {
        public EditorScene Editor;
        public Game Game;
        public Project Project;
        public StreamingLevelBase StreamLevel;
        public ConcurrentQueue<(ProjectItem, ProjectItemAction)> ActionQueue = new();
        public Dictionary<FilePack, ProjectItem> ItemCache = new();
        public HashSet<ProjectItem> SelectionItemsTemp = new();//for temporary use

        public event ProjectEventHandler OnProjectLoaded;
        public event ProjectEventHandler OnProjectUnloaded;
        public event ProjectActionEventHandler OnAction;//used to send commands to the project panel
        public event ProjectSelectionEventHandler OnSelectionUIChanged;//fired from project panel when selection changes there. WARNING: raised from winforms thread
        public event ProjectSelectionEventHandler OnSelectionChanged;//referred from editor selection change, but translated to project items
        public event ProjectSelectionEventHandler OnSelectionModified;//referred from editor selection modified, but translated to project items
        public event ProjectItemEventHandler OnItemAdded;//fired after an item is added to the project. WARNING: could be raised from winforms thread, or main thread 
        public event ProjectItemEventHandler OnItemRemoved;//fired after an item is removed from the project. WARNING: raised from winforms thread 
        public event ProjectItemEventHandler OnItemUpdated;//fired after a project item is updated. WARNING: raised from content thread
        public void RaiseProjectLoaded(Project project)
        {
            if (OnProjectLoaded == null) return;
            OnProjectLoaded(project);
        }
        public void RaiseProjectUnloaded(Project project)
        {
            if (OnProjectUnloaded == null) return;
            OnProjectUnloaded(project);
        }
        public void RaiseAction(ProjectAction action)
        {
            if (OnAction == null) return;
            OnAction(action);
        }
        public void RaiseSelectionUIChanged(ProjectItem[] selection)
        {
            if (OnSelectionUIChanged == null) return;
            OnSelectionUIChanged(selection);
        }
        public void RaiseSelectionChanged(ProjectItem[] selection)
        {
            if (OnSelectionChanged == null) return;
            OnSelectionChanged(selection);
        }
        public void RaiseSelectionModified(ProjectItem[] selection)
        {
            if (OnSelectionModified == null) return;
            OnSelectionModified(selection);
        }
        public void RaiseItemAdded(ProjectItem item)
        {
            if (OnItemAdded == null) return;
            OnItemAdded(item);
        }
        public void RaiseItemRemoved(ProjectItem item)
        {
            if (OnItemRemoved == null) return;
            OnItemRemoved(item);
        }
        public void RaiseItemUpdated(ProjectItem item)
        {
            if (OnItemUpdated == null) return;
            OnItemUpdated(item);
        }


        public ProjectManager(EditorScene editor)
        {
            Editor = editor;
            Editor.GameChanged += Editor_GameChanged;
            Editor.SelectionChanged += Editor_SelectionChanged;
            Editor.SelectionModified += Editor_SelectionModified;
        }



        public Project CreateProject(string path = null)
        {
            var dn = string.IsNullOrEmpty(path) ? "" : Path.GetFileName(Path.GetDirectoryName(path));
            var p = new Project();
            p.Name = string.IsNullOrEmpty(dn) ? "New Project" : dn;
            p.Game = Game?.ShortName;
            p.Path = path;
            p.ProjectMan = this;
            Project = p;
            return p;
        }


        public void LoadProject(Project p)
        {
            Project = p;
            if (p?.Items == null) return;
            foreach (var item in p.Items)
            {
                if (item == null) continue;
                ActionQueue.Enqueue((item, ProjectItemAction.LoadFile));
            }
            RaiseProjectLoaded(p);
        }
        public void UnloadProject()
        {
            var p = Project;
            Project = null;
            if (p?.Items == null) return;
            foreach (var item in p.Items)
            {
                if (item == null) continue;
                ActionQueue.Enqueue((item, ProjectItemAction.UnloadFile));
            }
            RaiseProjectUnloaded(p);
        }

        public void SetProjectPath(string path)
        {
            if (Project == null) return;
            Project.Path = path;
            var dn = string.IsNullOrEmpty(path) ? "" : Path.GetFileName(Path.GetDirectoryName(path));
            if (!string.IsNullOrEmpty(dn))
            {
                Project.Name = dn;
            }
        }


        public ProjectItem AddFileToProject(string file)
        {
            //open a file from the filesystem and add it to the project, then load into FileManager etc.
            if (Project == null) CreateProject();//ensure a project exists first
            var item = Project.FindItem(file);
            if (item != null) return item;
            item = new ProjectItem();
            item.Name = Path.GetFileName(file);
            item.FilePath = file;
            Project.AddItem(item);
            ActionQueue.Enqueue((item, ProjectItemAction.LoadFile));//notify FileManager etc
            RaiseItemAdded(item);
            return item;
        }
        public bool AddItemToProject(ProjectItem item)
        {
            //add an existing original game file to the project.
            if (item == null) return false;
            if (Project == null) CreateProject();//ensure a project exists first
            if (Project.ContainsItem(item)) return false;
            Project.AddItem(item);
            RaiseItemAdded(item);
            return true;
        }
        public bool RemoveItemFromProject(ProjectItem item)
        {
            //remove the item from the project and revert to using the original game file.
            if (item == null) return false;
            if (Project == null) return false;
            Project.RemoveItem(item);//TODO: perhaps return false if this is false
            ActionQueue.Enqueue((item, ProjectItemAction.UnloadFile));//notify FileManager etc
            RaiseItemRemoved(item);
            return true;
        }


        private ProjectItem GetProjectItem(FilePack filePack)
        {
            //get or create a ProjectItem for an original game FilePack
            //the created item won't be added to the project yet, but locally cached
            if (filePack == null) return null;
            if (filePack.FileInfo == null) return null;
            if (ItemCache.TryGetValue(filePack, out var item) == false)
            {
                if (Project != null)//make sure to get an existing project item if there is one! (eg when selecting something in an opened file)
                {
                    foreach (var exitem in Project.Items)
                    {
                        if (exitem == null) continue;
                        if (exitem.FileInfo == filePack.FileInfo)
                        {
                            ItemCache[filePack] = exitem;
                            return exitem;
                        }
                    }
                }
                item = new ProjectItem();
                item.Name = filePack.FileInfo.Name;
                item.GamePath = filePack.FileInfo.PathLower;
                item.FileInfo = filePack.FileInfo;
                item.OrigFile = filePack.FileInfo;
                ItemCache[filePack] = item;
            }
            return item;
        }


        private void Editor_GameChanged(object sender, EventArgs e)
        {
            ActionQueue.Clear();
            ItemCache.Clear();

            Game = Editor.Game;
            StreamLevel = Editor.CurrentLevel as StreamingLevelBase;

            //TODO: verify project is for the correct game...
            LoadProject(Project);//reload project items for this game

            RaiseAction(ProjectAction.GameChanged);
        }
        private void Editor_SelectionChanged(object sender, EventArgs e)
        {
            var items = Editor.CurrentSelection.Items;
            if (items == null) return;
            //if (StreamLevel == null) return;

            //try to keep the project explorer selection in sync with editor selection
            //also, any item that is selected needs to be pinned to stream caches for selection undo/redo purposes!
            //TODO: add some limit to this, and unpin things!
            SelectionItemsTemp.Clear();
            foreach (var item in items)
            {
                var obj = Editor.GetSelectionObject(item);
                if (obj == null) continue;
                var filePack = obj.GetProjectFilePack();
                if (filePack == null) continue;
                var projItem = GetProjectItem(filePack);
                if (projItem == null) continue;
                if (projItem.FilePack != filePack)
                {
                    projItem.FilePack = filePack;
                    ActionQueue.Enqueue((projItem, ProjectItemAction.PinObject));
                }
                SelectionItemsTemp.Add(projItem);
                var extraPacks = obj.GetExtraFilePacks();
                if (extraPacks != null)
                {
                    foreach (var extraPack in extraPacks)
                    {
                        if (extraPack == null) continue;
                        var extraItem = GetProjectItem(extraPack);
                        if (extraItem == null) continue;
                        if (extraItem.FilePack != extraPack)
                        {
                            extraItem.FilePack = extraPack;
                            ActionQueue.Enqueue((extraItem, ProjectItemAction.PinObject));
                        }
                    }
                }
            }
            RaiseSelectionChanged(SelectionItemsTemp.ToArray());
            SelectionItemsTemp.Clear();//don't leak

        }
        private void Editor_SelectionModified(object sender, EventArgs e)
        {
            var items = Editor.CurrentSelection.Items;
            if (items == null) return;
            //if (StreamLevel == null) return;

            //add items to the project when they are modified.
            //also apply changes to the selected items, ready for saving
            var raiseEvent = false;
            SelectionItemsTemp.Clear();
            foreach (var item in items)
            {
                var obj = Editor.GetSelectionObject(item);
                if (obj == null) continue;
                var filePack = obj.GetProjectFilePack();
                if (filePack == null) continue;
                var projItem = GetProjectItem(filePack);
                if (projItem == null) continue;
                if (projItem.ChangesPending == false) raiseEvent = true;
                projItem.ChangesPending = true;
                if (AddItemToProject(projItem)) raiseEvent = true;
                SelectionItemsTemp.Add(projItem);
                var extraPacks = obj.GetExtraFilePacks();
                if (extraPacks != null)
                {
                    foreach (var extraPack in extraPacks)
                    {
                        if (extraPack == null) continue;
                        var extraItem = GetProjectItem(extraPack);
                        if (extraItem == null) continue;
                        if (extraItem.ChangesPending == false) raiseEvent = true;
                        extraItem.ChangesPending = true;
                        if (AddItemToProject(extraItem)) raiseEvent = true;
                    }
                }
            }
            if (raiseEvent)
            {
                RaiseSelectionModified(SelectionItemsTemp.ToArray());
            }
            SelectionItemsTemp.Clear();//don't leak

        }



        public void ContentThreadProc()
        {
            //invalidate added/remove items in StreamingCache and request cache updates.
            //TODO: also invalidate items in the prefab system (warning: other threads!)
            //TODO: restart StreamingLevel when something requires that?

            var fman = Game?.FileManager;
            var slev = StreamLevel;

            while (ActionQueue.TryDequeue(out var itemAction))
            {
                var item = itemAction.Item1;
                var action = itemAction.Item2;
                try
                {
                    fman?.UpdateProjectItem(item, action);
                    slev?.UpdateProjectItem(item, action);
                    RaiseItemUpdated(item);
                }
                catch (Exception ex)
                {
                    item.Message = ex.ToString();
                    Project?.AddError(item.Message);
                }
            }

        }

    }


    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class Project
    {
        public ProjectManager ProjectMan;
        public List<string> ErrorList = new();

        public string Name { get; internal set; }
        public string Game { get; internal set; }
        public string Path { get; internal set; }
        public string File { get; internal set; }
        public List<ProjectItem> Items = new();


        public void AddItem(ProjectItem item)
        {
            Items.Add(item);
        }
        public void RemoveItem(ProjectItem item)
        {
            Items.Remove(item);
        }

        public void AddError(string error)
        {
            ErrorList.Add(error);
        }

        public ProjectItem FindItem(string file)
        {
            foreach (var item in Items)
            {
                if (file.Equals(item?.FilePath, StringComparison.OrdinalIgnoreCase)) return item;
            }
            return null;
        }
        public bool ContainsItem(ProjectItem item)
        {
            return Items.Contains(item);
        }
    }

    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class ProjectItem
    {
        public string Name { get; internal set; }
        public string FilePath { get; internal set; }//physical path of this file, or null/empty if not saved yet
        public string GamePath { get; internal set; }//virtual path in game system indicating the original source
        public string Message { get; internal set; }//if anything went wrong while loading, it should be here
        public GameArchiveFileInfo FileInfo;//entry used to load this item in FileManager
        public GameArchiveFileInfo OrigFile;//entry of the original source
        public FilePack FilePack;//modified object to be pinned in caches, and saved by editor
        public bool ChangesPending;//flag to indicate if something has been modified
        public BaseObject EditorObject => FilePack?.EditorObject;//root object with editable fields for this item

        public void FileSaved(string filePath)
        {
            FilePath = filePath;
            ChangesPending = false;
        }

        public override string ToString()
        {
            return Name;
        }
    }

    public enum ProjectItemAction
    {
        LoadFile,
        UnloadFile,
        PinObject,
        UnpinObject,
    }

    public enum ProjectAction
    {
        GameChanged,
        OpenFiles,
        OpenFolder,
        SaveFiles,
        SaveFilesAs,
        SaveAll,
        NewFile,
        NewProject,
    }
    public delegate void ProjectActionEventHandler(ProjectAction action);
    public delegate void ProjectSelectionEventHandler(ProjectItem[] selection);
    public delegate void ProjectItemEventHandler(ProjectItem item);
    public delegate void ProjectEventHandler(Project project);

}
