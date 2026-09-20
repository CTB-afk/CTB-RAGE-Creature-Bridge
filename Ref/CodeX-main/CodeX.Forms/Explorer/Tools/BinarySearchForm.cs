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

namespace CodeX.Forms.Explorer.Tools
{
    public partial class BinarySearchForm : Form
    {
        public ExploreForm ExploreForm;

        private volatile bool InProgress = false;
        private volatile bool AbortOperation = false;
        private List<BinarySearchResult> SearchResults = new List<BinarySearchResult>();
        private GameArchiveFileInfo SelectedEntry = null;
        private int SelectedOffset = -1;
        private int SelectedLength = 0;

        public static Setting BothDirectionsSetting = Settings.Register("BinarySearch.BothDirections", SettingType.Bool, false);
        public static Setting CaseSensitiveSetting = Settings.Register("BinarySearch.CaseSensitive", SettingType.Bool, false);
        public static Setting IgnoreFilterSetting = Settings.Register("BinarySearch.IgnoreFilter", SettingType.Bool, false);
        public static Setting IgnoreFilesSetting = Settings.Register("BinarySearch.IgnoreFiles", SettingType.String, "");
        public static Setting OnlyFilterSetting = Settings.Register("BinarySearch.OnlyFilter", SettingType.Bool, false);
        public static Setting OnlyFilesSetting = Settings.Register("BinarySearch.OnlyFiles", SettingType.String, "");


        public BinarySearchForm(ExploreForm exploreForm)
        {
            ExploreForm = exploreForm;

            InitializeComponent();

            Theme.Apply(this);


            var ignoreFiles = IgnoreFilesSetting.GetString();
            var onlyFiles = OnlyFilesSetting.GetString();
            if (!string.IsNullOrEmpty(ignoreFiles))
            {
                SearchIgnoreTextBox.Text = ignoreFiles;
            }
            if (!string.IsNullOrEmpty(onlyFiles))
            {
                SearchOnlyTextBox.Text = onlyFiles;
            }
            SearchBothDirectionsCheckBox.Checked = BothDirectionsSetting.GetBool();
            SearchCaseSensitiveCheckBox.Checked = CaseSensitiveSetting.GetBool();
            SearchIgnoreCheckBox.Checked = IgnoreFilterSetting.GetBool();
            SearchOnlyCheckBox.Checked = OnlyFilterSetting.GetBool();
        }


        private void UpdateStatus(string text)
        {
            try
            {
                if (InvokeRequired)
                {
                    Invoke(new Action(() => { UpdateStatus(text); }));
                }
                else
                {
                    StatusLabel.Text = text;
                }
            }
            catch { }
        }


        private void SelectFile()
        {
            SelectFile(SelectedEntry, SelectedOffset, SelectedLength);
        }
        private void SelectFile(GameArchiveFileInfo file, int offset, int length)
        {
            SelectedEntry = file;
            SelectedOffset = offset;
            SelectedLength = length;

            if (file == null)
            {
                FileInfoLabel.Text = "[Nothing selected]";
                DataTextBox.Text = "[Select a search result]";
                return;
            }


            Cursor = Cursors.WaitCursor;

            string typestr = file.Attributes;
            if (!string.IsNullOrEmpty(typestr))
            {
                typestr = " (" + typestr + ")";
            }

            byte[] data = file.Archive.ExtractFile(file);

            int datalen = (data != null) ? data.Length : 0;
            FileInfoLabel.Text = file.Path + typestr + "  -  " + TextUtil.GetBytesReadable(datalen);


            if (ShowLargeFileContentsCheckBox.Checked || (datalen < 524287)) //512K
            {
                DisplayFileContentsText(file, data, length, offset);
            }
            else
            {
                DataTextBox.Text = "[Filesize >512KB. Select the Show large files option to view its contents]";
            }


            Cursor = Cursors.Default;


        }
        private void DisplayFileContentsText(GameArchiveFileInfo file, byte[] data, int length, int offset)
        {
            if (data == null)
            {
                Cursor = Cursors.Default;
                DataTextBox.Text = "[Error extracting file! " + file.Name + "]";
                return;
            }

            int selline = -1;
            int selstartc = -1;
            int selendc = -1;

            if (DataHexRadio.Checked)
            {
                int charsperln = int.Parse(DataHexLineCombo.Text);
                int lines = (data.Length / charsperln) + (((data.Length % charsperln) > 0) ? 1 : 0);
                StringBuilder hexb = new StringBuilder();
                StringBuilder texb = new StringBuilder();
                StringBuilder finb = new StringBuilder();

                if (offset > 0)
                {
                    selline = offset / charsperln;
                }
                for (int i = 0; i < lines; i++)
                {
                    int pos = i * charsperln;
                    int poslim = pos + charsperln;
                    hexb.Clear();
                    texb.Clear();
                    hexb.AppendFormat("{0:X4}: ", pos);
                    for (int c = pos; c < poslim; c++)
                    {
                        if (c < data.Length)
                        {
                            byte b = data[c];
                            hexb.AppendFormat("{0:X2} ", b);
                            if (char.IsControl((char)b))
                            {
                                texb.Append(".");
                            }
                            else
                            {
                                texb.Append(Encoding.ASCII.GetString(data, c, 1));
                            }
                        }
                        else
                        {
                            hexb.Append("   ");
                            texb.Append(" ");
                        }
                    }

                    if (i == selline) selstartc = finb.Length;

                    finb.AppendLine(hexb.ToString() + "| " + texb.ToString());

                    if (i == selline) selendc = finb.Length - 1;
                }

                DataTextBox.Text = finb.ToString();
            }
            else
            {

                string text = Encoding.UTF8.GetString(data);


                DataTextBox.Text = text;

                if (offset > 0)
                {
                    selstartc = offset;
                    selendc = offset + length;
                }
            }

            if ((selstartc > 0) && (selendc > 0))
            {
                DataTextBox.SelectionStart = selstartc;
                DataTextBox.SelectionLength = selendc - selstartc;
                DataTextBox.ScrollToCaret();
            }

        }



        private void Search()
        {
            if (InProgress) return;
            if (ExploreForm?.FileManagers == null)
            {
                MessageBoxEx.Show(this, "Please wait for the Explorer to initialise.");
                return;
            }
            if (SearchTextBox.Text.Length == 0)
            {
                MessageBoxEx.Show(this, "Please enter a search term.");
                return;
            }


            BothDirectionsSetting.Set(SearchBothDirectionsCheckBox.Checked);
            CaseSensitiveSetting.Set(SearchCaseSensitiveCheckBox.Checked);
            IgnoreFilterSetting.Set(SearchIgnoreCheckBox.Checked);
            IgnoreFilesSetting.Set(SearchIgnoreTextBox.Text);
            OnlyFilterSetting.Set(SearchOnlyCheckBox.Checked);
            OnlyFilesSetting.Set(SearchOnlyTextBox.Text);
            Settings.Save();

            string searchtxt = SearchTextBox.Text;
            bool hex = SearchHexRadioButton.Checked;
            bool casesen = SearchCaseSensitiveCheckBox.Checked || hex;
            bool bothdirs = SearchBothDirectionsCheckBox.Checked;
            string[] ignoreexts = null;
            string[] onlyexts = null;
            byte[] searchbytes1;
            byte[] searchbytes2;
            int bytelen;

            if (!casesen) searchtxt = searchtxt.ToLowerInvariant(); //case sensitive search in lower case.

            if (SearchIgnoreCheckBox.Checked)
            {
                ignoreexts = SearchIgnoreTextBox.Text.Split(',');
                for (int i = 0; i < ignoreexts.Length; i++)
                {
                    ignoreexts[i] = ignoreexts[i].Trim();
                }
            }
            if (SearchOnlyCheckBox.Checked)
            {
                onlyexts = SearchOnlyTextBox.Text.Split(',');
                for (int i = 0; i < onlyexts.Length; i++)
                {
                    onlyexts[i] = onlyexts[i].Trim();
                }
            }

            if (hex)
            {
                if (searchtxt.Length < 2)
                {
                    MessageBoxEx.Show(this, "Please enter at least one byte of hex (2 characters).");
                    return;
                }
                try
                {
                    bytelen = searchtxt.Length / 2;
                    searchbytes1 = new byte[bytelen];
                    searchbytes2 = new byte[bytelen];
                    for (int i = 0; i < bytelen; i++)
                    {
                        searchbytes1[i] = Convert.ToByte(searchtxt.Substring(i * 2, 2), 16);
                        searchbytes2[bytelen - i - 1] = searchbytes1[i];
                    }
                }
                catch
                {
                    MessageBoxEx.Show(this, "Please enter a valid hex string.");
                    return;
                }
            }
            else
            {
                bytelen = searchtxt.Length;
                searchbytes1 = new byte[bytelen];
                searchbytes2 = new byte[bytelen]; //reversed text...
                for (int i = 0; i < bytelen; i++)
                {
                    searchbytes1[i] = (byte)searchtxt[i];
                    searchbytes2[bytelen - i - 1] = searchbytes1[i];
                }
            }

            SearchTextBox.Enabled = false;
            SearchHexRadioButton.Enabled = false;
            SearchTextRadioButton.Enabled = false;
            SearchCaseSensitiveCheckBox.Enabled = false;
            SearchBothDirectionsCheckBox.Enabled = false;
            SearchIgnoreCheckBox.Enabled = false;
            SearchIgnoreTextBox.Enabled = false;
            SearchOnlyCheckBox.Enabled = false;
            SearchOnlyTextBox.Enabled = false;
            SearchButton.Enabled = false;
            SearchSaveResultsButton.Enabled = false;

            InProgress = true;
            AbortOperation = false;
            SearchResultsListView.VirtualListSize = 0;
            SearchResults.Clear();
            uint totfiles = 0;
            uint curfile = 0;
            var scannedFiles = new List<GameArchive>();
            foreach (var fman in ExploreForm.FileManagers)
            {
                scannedFiles.AddRange(fman.AllArchives);
            }


            Task.Run(() =>
            {

                DateTime starttime = DateTime.Now;
                int resultcount = 0;

                for (int f = 0; f < scannedFiles.Count; f++)
                {
                    var archive = scannedFiles[f];
                    totfiles+= (uint)archive.AllEntries.Count;
                }

                for (int f = 0; f < scannedFiles.Count; f++)
                {
                    var archive = scannedFiles[f];

                    foreach (var entry in archive.AllEntries)
                    {
                        var duration = DateTime.Now - starttime;
                        if (AbortOperation)
                        {
                            UpdateStatus(duration.ToString(@"hh\:mm\:ss") + " - Search aborted.");
                            InProgress = false;
                            SearchComplete();
                            return;
                        }


                        var fentry = entry as GameArchiveFileInfo;
                        if (fentry == null) continue;

                        curfile++;

                        if (fentry.IsArchive) //don't search archive files themselves
                        { continue; }

                        if (onlyexts != null)
                        {
                            bool ignore = true;
                            for (int i = 0; i < onlyexts.Length; i++)
                            {
                                if (fentry.NameLower.EndsWith(onlyexts[i]))
                                {
                                    ignore = false;
                                    break;
                                }
                            }
                            if (ignore)
                            { continue; }
                        }

                        if (ignoreexts != null)
                        {
                            bool ignore = false;
                            for (int i = 0; i < ignoreexts.Length; i++)
                            {
                                if (fentry.NameLower.EndsWith(ignoreexts[i]))
                                {
                                    ignore = true;
                                    break;
                                }
                            }
                            if (ignore)
                            { continue; }
                        }

                        UpdateStatus(string.Format("{0} - Searching {1}/{2} : {3}", duration.ToString(@"hh\:mm\:ss"), curfile, totfiles, fentry.Path));

                        byte[] filebytes = fentry.Archive.ExtractFile(fentry);
                        if (filebytes == null) continue;


                        int hitlen1 = 0;
                        int hitlen2 = 0;

                        for (int i = 0; i < filebytes.Length; i++)
                        {
                            byte b = casesen ? filebytes[i] : LowerCaseByte(filebytes[i]);
                            byte b1 = searchbytes1[hitlen1]; //current test byte 1
                            byte b2 = searchbytes2[hitlen2];

                            if (b == b1) hitlen1++; else hitlen1 = 0;
                            if (hitlen1 == bytelen)
                            {
                                AddSearchResult(new BinarySearchResult(fentry, (i - bytelen), bytelen));
                                resultcount++;
                                hitlen1 = 0;
                            }
                            if (bothdirs)
                            {
                                if (b == b2) hitlen2++; else hitlen2 = 0;
                                if (hitlen2 == bytelen)
                                {
                                    AddSearchResult(new BinarySearchResult(fentry, (i - bytelen), bytelen));
                                    resultcount++;
                                    hitlen2 = 0;
                                }
                            }
                        }
                    }
                }

                var totdur = DateTime.Now - starttime;
                UpdateStatus(totdur.ToString(@"hh\:mm\:ss") + " - Search complete. " + resultcount.ToString() + " results found.");
                InProgress = false;
                SearchComplete();
            });
        }
        private void SearchComplete()
        {
            try
            {
                if (InvokeRequired)
                {
                    Invoke(new Action(() => { SearchComplete(); }));
                }
                else
                {
                    SearchTextBox.Enabled = true;
                    SearchHexRadioButton.Enabled = true;
                    SearchTextRadioButton.Enabled = true;
                    SearchCaseSensitiveCheckBox.Enabled = SearchTextRadioButton.Checked;
                    SearchBothDirectionsCheckBox.Enabled = true;
                    SearchIgnoreCheckBox.Enabled = true;
                    SearchIgnoreTextBox.Enabled = SearchIgnoreCheckBox.Checked;
                    SearchOnlyCheckBox.Enabled = true;
                    SearchOnlyTextBox.Enabled = SearchOnlyCheckBox.Checked;
                    SearchButton.Enabled = true;
                    SearchSaveResultsButton.Enabled = true;
                }
            }
            catch { }
        }
        private void AddSearchResult(BinarySearchResult result)
        {
            try
            {
                if (InvokeRequired)
                {
                    Invoke(new Action(() => { AddSearchResult(result); }));
                }
                else
                {
                    SearchResults.Add(result);
                    SearchResultsListView.VirtualListSize = SearchResults.Count;
                }
            }
            catch { }
        }
        private byte LowerCaseByte(byte b)
        {
            if ((b >= 65) && (b <= 90)) //upper case alphabet...
            {
                b += 32;
            }
            return b;
        }




        private void BinarySearchForm_Load(object sender, EventArgs e)
        {
            DataHexLineCombo.Text = "16";
            DataTextBox.SetTabStopWidth(3);

        }

        private void SearchIgnoreCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            SearchIgnoreTextBox.Enabled = SearchIgnoreCheckBox.Checked;
            if (SearchIgnoreCheckBox.Checked)
            {
                SearchOnlyCheckBox.Checked = false;
            }
        }

        private void SearchOnlyCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            SearchOnlyTextBox.Enabled = SearchOnlyCheckBox.Checked;
            if (SearchOnlyCheckBox.Checked)
            {
                SearchIgnoreCheckBox.Checked = false;
            }
        }

        private void SearchButton_Click(object sender, EventArgs e)
        {
            Search();
        }

        private void SearchAbortButton_Click(object sender, EventArgs e)
        {
            AbortOperation = true;
        }

        private void SearchSaveResultsButton_Click(object sender, EventArgs e)
        {
            SaveFileDialog.FileName = "SearchResults.txt";
            if (SaveFileDialog.ShowDialog() == DialogResult.OK)
            {
                string fpath = SaveFileDialog.FileName;

                StringBuilder sb = new StringBuilder();
                sb.AppendLine("CodeX Search Results for \"" + SearchTextBox.Text + "\"");
                sb.AppendLine("[File path], [Byte offset]");
                if (SearchResults != null)
                {
                    foreach (var r in SearchResults)
                    {
                        sb.AppendLine(r.FileEntry.Path + ", " + r.Offset.ToString());
                    }
                }

                File.WriteAllText(fpath, sb.ToString());
            }
        }

        private void SearchResultsListView_RetrieveVirtualItem(object sender, RetrieveVirtualItemEventArgs e)
        {
            var item = new ListViewItem();
            if (e.ItemIndex < SearchResults.Count)
            {
                var r = SearchResults[e.ItemIndex];
                item.Text = r.FileEntry.Name;
                item.SubItems.Add(r.Offset.ToString());
                item.Tag = r;
            }
            e.Item = item;
        }

        private void SearchResultsListView_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (SearchResultsListView.SelectedIndices.Count == 1)
            {
                var i = SearchResultsListView.SelectedIndices[0];
                if ((i >= 0) && (i < SearchResults.Count))
                {
                    var r = SearchResults[i];
                    SelectFile(r.FileEntry, r.Offset + 1, r.Length);
                }
                else
                {
                    SelectFile(null, -1, 0);
                }
            }
            else
            {
                SelectFile(null, -1, 0);
            }
        }

        private void SearchResultsListView_ItemActivate(object sender, EventArgs e)
        {
            if (SearchResultsListView.SelectedIndices.Count == 1)
            {
                var i = SearchResultsListView.SelectedIndices[0];
                if ((i >= 0) && (i < SearchResults.Count))
                {
                    var r = SearchResults[i];
                    var file = r.FileEntry;
                    var fman = ExploreForm.GetFileManager(file);
                    var game = fman.Game;
                    var rootpath = game.GameFolder;
                    var prepath = game.GamePathPrefix;
                    var mli = new MainListItem(file, prepath, rootpath, null);
                    mli.CacheDetails(ExploreForm, fman);
                    ExploreForm.View(mli);
                }
            }
        }

        private void DataHexLineCombo_SelectedIndexChanged(object sender, EventArgs e)
        {
            SelectFile();
        }

        private void DataHexRadio_CheckedChanged(object sender, EventArgs e)
        {
            SelectFile();
        }

        private void DataTextRadio_CheckedChanged(object sender, EventArgs e)
        {
            //SelectFile();//don't need to do both!
        }

        private void ShowLargeFileContentsCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            SelectFile();
        }
    }

    public class BinarySearchResult
    {
        public GameArchiveFileInfo FileEntry { get; set; }
        public int Offset { get; set; }
        public int Length { get; set; }

        public BinarySearchResult(GameArchiveFileInfo entry, int offset, int length)
        {
            FileEntry = entry;
            Offset = offset;
            Length = length;
        }
    }

}
