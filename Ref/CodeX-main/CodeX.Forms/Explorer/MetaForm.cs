using CodeX.Core.Engine;
using CodeX.Forms.Controls.FCTB;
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
using System.Xml;

namespace CodeX.Forms.Explorer
{
    public partial class MetaForm : Form
    {
        private string _TextValue;
        public string TextValue
        {
            get { return _TextValue; }
            set
            {
                _TextValue = value;
                UpdateTextBoxFromData();
            }
        }

        private Language _TextLanguage = Language.Custom;
        public Language TextLanguage
        {
            get { return _TextLanguage; }
            set
            {
                _TextLanguage = value;
                UpdateTextBoxFromData();
            }
        }

        private string _FileName;
        public string FileName
        {
            get { return _FileName; }
            set
            {
                _FileName = value;
                UpdateFormTitle();
            }
        }
        public string FilePath { get; set; }
        public FileManager FileMan;

        private bool Modified = false;
        private bool LoadingText = false;
        private bool DelayHighlight = false;
        private Style BlueStyle = new TextStyle(Brushes.Blue, null, FontStyle.Regular); //for the custom delayed XML syntax highlighting on big files
        private Style RedStyle = new TextStyle(Brushes.Red, null, FontStyle.Regular);
        private Style MaroonStyle = new TextStyle(Brushes.Maroon, null, FontStyle.Regular);


        private ExploreForm ExploreForm;
        public GameArchiveFileInfo FileEntry { get; private set; } = null;



        public MetaForm(ExploreForm exploreForm)
        {
            LoadingText = true;
            InitializeComponent();
            LoadingText = false;
            ExploreForm = exploreForm;
            Theme.Apply(this);
        }



        public void LoadText(GameArchiveFileInfo file, string text, string filename, FileManager fman, object obj = null)
        {
            FileEntry = file;
            FileName = (string.IsNullOrEmpty(filename) == false) ? filename : file?.Name ?? string.Empty;
            FilePath = file?.Path ?? string.Empty;
            FileMan = fman ?? ExploreForm.GetFileManager(FileEntry);
            _TextLanguage = Language.Custom;
            _TextValue = text;
            UpdateTextBoxFromData();
            TextTabPage.Text = "Text";
            DetailsPropertyGrid.SelectedObject = obj ?? file;
        }
        public void LoadXml(GameArchiveFileInfo file, string xml, string filename, FileManager fman, object obj = null)
        {
            FileEntry = file;
            FileName = (string.IsNullOrEmpty(filename) == false) ? filename : file?.Name ?? string.Empty;
            FilePath = file?.Path ?? string.Empty;
            FileMan = fman ?? ExploreForm.GetFileManager(FileEntry);
            _TextLanguage = Language.XML;
            _TextValue = xml;
            UpdateTextBoxFromData();
            TextTabPage.Text = "XML";
            DetailsPropertyGrid.SelectedObject = obj ?? file;
        }
        public void LoadDetailsOnly(GameArchiveFileInfo file, object obj, FileManager fman)
        {
            FileEntry = file;
            FileName = file?.Name ?? string.Empty;
            FilePath = file?.Path ?? string.Empty;
            FileMan = fman ?? ExploreForm.GetFileManager(FileEntry);
            _TextLanguage = Language.Custom;
            _TextValue = string.Empty;
            UpdateTextBoxFromData();
            MainTabControl.TabPages.Remove(TextTabPage);
            DetailsPropertyGrid.SelectedObject = obj;
        }



        private bool CloseDocument()
        {
            if (Modified)
            {
                var res = MessageBoxEx.Show(this, "Do you want to save the current document before closing it?", "Save before closing", MessageBoxButtons.YesNoCancel);
                switch (res)
                {
                    case DialogResult.Yes:
                        SaveDocument();
                        break;
                    case DialogResult.Cancel:
                        return false;
                }
            }

            FilePath = "";
            FileName = "";
            TextLanguage = Language.Custom;
            TextValue = "";
            DetailsPropertyGrid.SelectedObject = null;
            Modified = false;
            FileEntry = null;

            return true;
        }
        private void NewDocument()
        {
            if (!CloseDocument()) return;

            FileName = "New.xml";
            FileEntry = null;

            //TODO: decide text/XML/whatever format..?
        }
        private void OpenDocument()
        {
            OpenFileDialog.Filter = ((TextLanguage == Language.XML) ? "XML files|*.xml|" : "") + "All files|*.*";

            if (OpenFileDialog.ShowDialog() != DialogResult.OK) return;

            if (!CloseDocument()) return;

            var fn = OpenFileDialog.FileName;

            if (!File.Exists(fn)) return; //couldn't find file?

            //TODO: determine document language!
            if (fn.ToLowerInvariant().EndsWith(".xml"))
            {
                _TextLanguage = Language.XML;
            }
            else
            {
                _TextLanguage = Language.Custom;
            }

            TextValue = File.ReadAllText(fn);

            Modified = false;
            FilePath = fn;
            FileName = new FileInfo(fn).Name;
            DetailsPropertyGrid.SelectedObject = null;
            FileEntry = null;

            //TODO: open XML convertible formats directly..?
        }
        private void SaveDocument(bool saveAs = false)
        {
            if (!(ExploreForm?.EditMode ?? false))
            {
                saveAs = true;
            }
            var gamefolder = FileMan?.Folder?.ToLowerInvariant() ?? "";
            var isinarchive = false;
            var fileInfo = FileEntry;
            if (fileInfo == null)
            {
                saveAs = true;
            }
            else
            {
                if (fileInfo?.Parent != null)
                {
                    if (!saveAs)
                    {
                        isinarchive = true;
                        var warning = FileMan?.GetFileEditWarning(fileInfo);
                        if (!string.IsNullOrEmpty(warning))
                        {
                            warning += " - Are you SURE you want to save this file?\r\nWARNING: This could cause permanent damage to your game!!!";
                            if (MessageBoxEx.Show(this, warning, "WARNING: Are you sure about this?", MessageBoxButtons.YesNo) != DialogResult.Yes)
                            {
                                saveAs = true;//that was a close one
                                isinarchive = false;
                            }
                        }
                    }
                }
                else if (!string.IsNullOrEmpty(fileInfo?.Path))
                {
                    isinarchive = false; //saving direct to filesystem in explorer...
                }
                else
                {
                    saveAs = true;//this probably shouldn't happen
                }
            }



            if (isinarchive && (saveAs == false))
            {
                if (SaveToArchive())
                {
                    return;
                }

                saveAs = true;
            }

            if (string.IsNullOrEmpty(FileName)) saveAs = true;
            if (string.IsNullOrEmpty(FilePath)) saveAs = true;
            else if ((FilePath.ToLowerInvariant().StartsWith(gamefolder))) saveAs = true;
            if (!File.Exists(FilePath)) saveAs = true;

            var fn = FilePath;
            var origxmlext = "xml";
            if (saveAs)
            {
                if (!string.IsNullOrEmpty(fn))
                {
                    var dir = new FileInfo(fn).DirectoryName;
                    if (!Directory.Exists(dir)) dir = "";
                    SaveFileDialog.InitialDirectory = dir;
                }
                if (TextLanguage == Language.XML)
                {
                    var ofn = Path.GetFileName(FilePath);
                    var xfn = Path.GetFileName(FileName);
                    var oex = Path.GetExtension(ofn).Substring(1).ToLowerInvariant();
                    var xex = ((xfn.Length > ofn.Length) ? xfn.Substring(ofn.Length) : Path.GetExtension(xfn)).Substring(1).ToLowerInvariant();
                    origxmlext = xex;
                    if (oex != "xml")
                    {
                        var oexu = oex.ToUpperInvariant();
                        var xexu = xex.ToUpperInvariant().Replace(".", " ");
                        SaveFileDialog.Filter = $"{oexu} files|*.{oex}|{xexu} files|*.{xex}|All files|*.*";
                        SaveFileDialog.FileName = ofn;
                    }
                    else
                    {
                        SaveFileDialog.Filter = $"XML files|*.xml|All files|*.*";
                        SaveFileDialog.FileName = FileName;
                    }
                }
                else
                {
                    SaveFileDialog.Filter = "All files|*.*";
                    SaveFileDialog.FileName = FileName;
                }
                if (SaveFileDialog.ShowDialog() != DialogResult.OK) return;
                fn = SaveFileDialog.FileName;
            }
            else
            {
                if (TextLanguage == Language.XML)
                {
                    var ofn = Path.GetFileName(FilePath);
                    var xfn = Path.GetFileName(FileName);
                    var xex = ((xfn.Length > ofn.Length) ? xfn.Substring(ofn.Length) : Path.GetExtension(xfn)).Substring(1).ToLowerInvariant();
                    origxmlext = xex;
                }
            }

            //based on file extension, decide if we're saving in XML format, or binary
            var binary = true;
            var fext = Path.GetExtension(fn).ToLowerInvariant();
            var dname = Path.GetFileName(fn);
            if (TextLanguage == Language.XML)
            {
                binary = (fext != ".xml");
                if (binary)
                {
                    //try to reconstruct XML file name after saving....
                    if (!dname.ToLowerInvariant().EndsWith(origxmlext))
                    {
                        dname = dname + "." + origxmlext;
                    }
                }
            }
            else
            {
                binary = (fext != ".txt");
            }


            var data = GetFileData(binary, dname);

            if (data == null) return;

            File.WriteAllBytes(fn, data);

            StatusLabel.Text = Path.GetFileName(fn) + " saved successfully at " + DateTime.Now.ToString();

            Modified = false;
            FilePath = fn;
            FileName = dname;
        }

        private bool SaveToArchive()
        {
            var fman = FileMan;
            var name = FileName;

            var binary = true;
            if (TextLanguage == Language.XML)
            {
                if (Path.GetExtension(FileEntry?.NameLower ?? "null.xml") == Path.GetExtension(name.ToLowerInvariant()))
                {
                    binary = false;
                }
            }
            else
            {
                binary = false;
            }

            var data = GetFileData(binary, name);
            if (data == null) return false;

            if (FileEntry?.Parent != null)
            {
                try
                {
                    if (!(ExploreForm?.EnsureArchiveEditable(FileEntry.Archive) ?? false)) return false;

                    var newentry = fman.CreateFile(FileEntry.Parent, FileEntry.Name, data);
                    if (newentry != FileEntry)
                    { }
                    FileEntry = newentry;

                    ExploreForm?.RefreshMainListViewInvoke(); //update the file details in explorer...

                    Modified = false;

                    StatusLabel.Text = FileEntry.Name + " saved successfully at " + DateTime.Now.ToString();

                    return true; //victory!
                }
                catch (Exception ex)
                {
                    var atyp = fman.ArchiveTypeName;
                    MessageBoxEx.Show(this, "Error saving file to " + atyp + "! The " + atyp + " archive may be corrupted...\r\n" + ex.ToString(), "Really Bad Error");
                }
            }
            else if (!string.IsNullOrEmpty(FileEntry?.Path))
            {
                try
                {
                    File.WriteAllBytes(FileEntry.Path, data);

                    ExploreForm?.RefreshMainListViewInvoke(); //update the file details in explorer...

                    Modified = false;

                    StatusLabel.Text = name + " saved successfully at " + DateTime.Now.ToString();

                    return true; //victory!
                }
                catch (Exception ex)
                {
                    MessageBoxEx.Show(this, "Error saving file to filesystem!\r\n" + ex.ToString(), "File I/O Error");
                }
            }

            return false;
        }


        private byte[] GetFileData(bool binary, string name)
        {
            //convert to binary format if necessary
            var text = _TextValue;
            byte[] data;
            if (binary)
            {
                if (TextLanguage == Language.XML)
                {

                    var doc = new XmlDocument();
                    try
                    {
                        doc.LoadXml(text);
                    }
                    catch (Exception ex)
                    {
                        MessageBoxEx.Show(this, "There's something wrong with your XML document:\r\n" + ex.Message, "Unable to parse XML");
                        return null;
                    }

                    data = FileMan?.ConvertFromXml(text, name);
                }
                else
                {
                    data = FileMan.ConvertFromText(text, name);
                }
            }
            else
            {
                data = Encoding.UTF8.GetBytes(text);
            }

            if (data == null)
            {
                MessageBoxEx.Show(this, "There was an error converting the file for saving.");
            }

            return data;
        }



        private void UpdateFormTitle()
        {
            string ro = ExploreForm.EditMode ? "" : " [Read-Only]";
            base.Text = _FileName + " - Meta Editor" + ro + " - CodeX by dexyfex";
        }

        private void UpdateTextBoxFromData()
        {
            LoadingText = true;
            MainTextBox.Text = "";
            MainTextBox.Language = TextLanguage;
            DelayHighlight = false;

            if (string.IsNullOrEmpty(_TextValue))
            {
                LoadingText = false;
                return;
            }
            if (_TextValue.Length > (1024 * 512))
            {
                if (TextLanguage != Language.Custom)
                {
                    MainTextBox.Language = Language.Custom;
                    DelayHighlight = true;
                }
            }

            Cursor = Cursors.WaitCursor;


            MainTextBox.Text = _TextValue;
            MainTextBox.IsChanged = false;
            MainTextBox.ClearUndo();

            Cursor = Cursors.Default;
            LoadingText = false;
        }

        private void XmlSyntaxHighlight(CodeX.Forms.Controls.FCTB.Range range)
        {
            //clear style of changed range
            range.ClearStyle(BlueStyle, MaroonStyle, RedStyle);
            //tag brackets highlighting
            range.SetStyle(BlueStyle, @"<|/>|</|>");
            //tag name
            range.SetStyle(MaroonStyle, @"<(?<range>[!\w]+)");
            //end of tag
            range.SetStyle(MaroonStyle, @"</(?<range>\w+)>");
            //attributes
            range.SetStyle(RedStyle, @"(?<range>\S+?)='[^']*'|(?<range>\S+)=""[^""]*""|(?<range>\S+)=\S+");
            //attribute values
            range.SetStyle(BlueStyle, @"\S+?=(?<range>'[^']*')|\S+=(?<range>""[^""]*"")|\S+=(?<range>\S+)");
        }





        private void MainTextBox_VisibleRangeChangedDelayed(object sender, EventArgs e)
        {
            //this approach is much faster to load, but no outlining is available

            //highlight only visible area of text
            if (DelayHighlight)
            {
                XmlSyntaxHighlight(MainTextBox.VisibleRange);
            }
        }

        private void MainTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!LoadingText)
            {
                _TextValue = MainTextBox.Text;
                Modified = true;
            }
        }

        private void FileNewMenu_Click(object sender, EventArgs e)
        {
            NewDocument();
        }

        private void FileOpenMenu_Click(object sender, EventArgs e)
        {
            OpenDocument();
        }

        private void FileSaveMenu_Click(object sender, EventArgs e)
        {
            SaveDocument();
        }

        private void FileSaveAsMenu_Click(object sender, EventArgs e)
        {
            SaveDocument(true);
        }

        private void FileCloseMenu_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void NewButton_ButtonClick(object sender, EventArgs e)
        {
            NewDocument();
        }

        private void OpenButton_ButtonClick(object sender, EventArgs e)
        {
            OpenDocument();
        }

        private void SaveButton_ButtonClick(object sender, EventArgs e)
        {
            SaveDocument();
        }

        private void MetaForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            e.Cancel = !CloseDocument();
        }
    }
}
