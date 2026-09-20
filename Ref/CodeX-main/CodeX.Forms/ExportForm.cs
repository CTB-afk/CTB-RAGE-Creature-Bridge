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
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CodeX.Forms
{
    public partial class ExportForm : Form
    {
        private Game Game;
        private FileManager FileManager;
        private List<PiecePack> PiecePacks = new();
        private volatile bool InProcess = false;
        private volatile bool CancelProcess = false;

        public static Setting LocationSetting = Settings.Register("ExportForm.Location", SettingType.Vector2, new Vector2(0, 0));
        public static Setting XmlSetting = Settings.Register("ExportForm.XmlExport", SettingType.Bool, true);
        public static Setting XmlPathSetting = Settings.Register("ExportForm.XmlPath", SettingType.String, "");
        public static Setting TexturesSetting = Settings.Register("ExportForm.TexturesExport", SettingType.Bool, true);
        public static Setting TexturesXmlSetting = Settings.Register("ExportForm.TexturesXmlExport", SettingType.Bool, true);
        public static Setting TexturesPathSetting = Settings.Register("ExportForm.TexturesPath", SettingType.String, "");


        public ExportForm()
        {
            InitializeComponent();

            Theme.Apply(this);
        }

        public void SetSelection(List<EditorSelectionItem> items)
        {
            Game = null;
            FileManager = null;
            PiecePacks.Clear();
            foreach (var item in items)
            {
                if (Game == null)
                {
                    if (item.Level is StreamingLevelBase sl)
                    {
                        Game = sl.GetGame();
                        FileManager = Game?.GetFileManager();
                    }
                }
                if (item.Piece != null)
                {
                    var pack = item.Piece.FilePack as PiecePack;
                    if (pack?.FileInfo != null)
                    {
                        PiecePacks.Add(pack);
                    }
                }
            }

            UpdateSelectionUI();
        }

        public void SetSelection(PiecePack pack, FileManager fman)
        {
            Game = fman?.Game;
            FileManager = fman;
            PiecePacks.Clear();
            if (pack?.FileInfo != null)
            {
                PiecePacks.Add(pack);
            }

            UpdateSelectionUI();
        }

        private void UpdateSelectionUI()
        {
            var gstr = (Game != null) ? $"{Game.ShortName} : " : "";
            var sstr = $"Selection: {gstr}";

            if (PiecePacks.Count == 0)
            {
                if (Game != null)
                {
                    SelectionLabel.Text = $"{sstr}(no available items to export)";
                }
                else
                {
                    SelectionLabel.Text = $"{sstr}(none)";
                }
                return;
            }

            if (PiecePacks.Count == 1)
            {
                var pack = PiecePacks[0];
                SelectionLabel.Text = $"{sstr}{pack.FileInfo.Name}";
            }
            else
            {
                var p0 = PiecePacks[0].FileInfo.Name;
                var p1 = PiecePacks[1].FileInfo.Name;
                var cstr = (PiecePacks.Count > 2) ? $" ... ({PiecePacks.Count} files)" : "";
                SelectionLabel.Text = $"{sstr}{p0}, {p1}{cstr}";
            }

        }


        private void XmlCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            XmlPathTextBox.Enabled = XmlCheckBox.Checked;
            XmlBrowseButton.Enabled = XmlCheckBox.Checked;
        }

        private void TexturesCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            TexturesXmlCheckBox.Enabled = TexturesCheckBox.Checked;
            TexturesPathTextBox.Enabled = TexturesCheckBox.Checked;
            TexturesBrowseButton.Enabled = TexturesCheckBox.Checked;
        }

        private void XmlBrowseButton_Click(object sender, EventArgs e)
        {
            var selpath = XmlPathTextBox.Text;
            if (!string.IsNullOrEmpty(selpath))
            {
                FolderBrowserDialog.SelectedPath = selpath;
            }
            if (FolderBrowserDialog.ShowDialog() != DialogResult.OK) return;
            selpath = FolderBrowserDialog.SelectedPath;
            XmlPathTextBox.Text = selpath;
            XmlPathSetting.Set(selpath);
        }

        private void TexturesBrowseButton_Click(object sender, EventArgs e)
        {
            var selpath = TexturesPathTextBox.Text;
            if (!string.IsNullOrEmpty(selpath))
            {
                FolderBrowserDialog.SelectedPath = selpath;
            }
            if (FolderBrowserDialog.ShowDialog() != DialogResult.OK) return;
            selpath = FolderBrowserDialog.SelectedPath;
            TexturesPathTextBox.Text = selpath;
            TexturesPathSetting.Set(selpath);
        }

        private void ButtonExport_Click(object sender, EventArgs e)
        {
            var xmlexport = XmlCheckBox.Checked;
            var xmlpath = XmlPathTextBox.Text;
            var texturesexport = TexturesCheckBox.Checked;
            var texturesxmlexport = TexturesXmlCheckBox.Checked;
            var texturespath = TexturesPathTextBox.Text;
            var fileman = FileManager;
            if (fileman == null)
            {
                MessageBoxEx.Show(this, "Unable to export - Please select a valid game.");
                return;
            }
            if (xmlexport && string.IsNullOrEmpty(xmlpath))
            {
                MessageBoxEx.Show(this, "Please select a folder to export XML to.");
                XmlPathTextBox.Focus();
                return;
            }
            if (xmlexport && (Path.Exists(xmlpath) == false))
            {
                MessageBoxEx.Show(this, "Unable to export - Path doesn't exist:\n" + xmlpath);
                XmlPathTextBox.Focus();
                return;
            }
            if (texturesexport && string.IsNullOrEmpty(texturespath))
            {
                MessageBoxEx.Show(this, "Please select a folder to export textures to.");
                TexturesPathTextBox.Focus();
                return;
            }
            if (texturesexport && (Path.Exists(texturespath) == false))
            {
                MessageBoxEx.Show(this, "Unable to export - Path doesn't exist:\n" + texturespath);
                TexturesPathTextBox.Focus();
                return;
            }

            InProcess = true;
            CancelProcess = false;
            ButtonExport.Enabled = false;

            void completeProcess(string message)
            {
                BeginInvoke(() =>
                {
                    InProcess = false;
                    CancelProcess = false;
                    ButtonExport.Enabled = true;
                    StatusLabel.Text = message;
                });
            }
            void updateStatus(string text)
            {
                BeginInvoke(() => { StatusLabel.Text = text; });
            }

            var piecepacks = PiecePacks.ToArray();
            Task.Run(() =>
            {
                var texpackset = new HashSet<GameArchiveFileInfo>();
                var texpackentries = new List<GameArchiveFileInfo>();
                var errorlist = new List<string>();

                void exportXML(GameArchiveFileInfo entry, string path)
                {
                    if (entry == null) return;
                    var filedata = fileman.EnsureFileData(entry, null);
                    if (filedata == null)
                    {
                        errorlist.Add($"{entry.Name} : Unable to load file.");
                        return;
                    }
                    var xml = fileman.ConvertToXml(entry, filedata, out var xmlfn, out _, path);
                    if (string.IsNullOrEmpty(xml))
                    {
                        errorlist.Add($"{entry.Name} : No XML to export.");
                        return;
                    }
                    var fpath = Path.Combine(path, xmlfn);
                    File.WriteAllText(fpath, xml);
                }
                void exportAllDDS(TexturePack texpack)
                {
                    if (texpack == null) return;
                    if (texpack.Textures == null) return;
                    if (string.IsNullOrEmpty(texturespath)) return;
                    foreach (var kvp in texpack.Textures)
                    {
                        var tex = kvp.Value;
                        if (tex == null) continue;
                        if (tex.Data == null) continue;
                        if (string.IsNullOrEmpty(tex.Name)) continue;
                        try
                        {
                            var dds = DDSIO.GetDDSFile(tex);
                            if (dds != null)
                            {
                                var texfn = tex.Name;
                                if (!texfn.EndsWith(".dds", StringComparison.InvariantCultureIgnoreCase))
                                {
                                    texfn += ".dds";
                                }
                                var path = Path.Combine(texturespath, texfn);
                                File.WriteAllBytes(path, dds);
                            }
                        }
                        catch (Exception ex)
                        {
                            errorlist.Add($"{tex.Name} : {ex.Message}");
                        }
                    }
                }

                foreach (var piecepack in piecepacks)
                {
                    if (CancelProcess) { completeProcess("Process cancelled."); return; }
                    if (xmlexport)
                    {
                        try
                        {
                            updateStatus($"Exporting {piecepack.FileInfo.Name}...");
                            exportXML(piecepack.FileInfo as GameArchiveFileInfo, xmlpath);
                        }
                        catch (Exception ex)
                        {
                            errorlist.Add($"{piecepack.FileInfo.Name} : {ex.Message}");
                        }
                    }
                    if (texturesexport)
                    {
                        var deps = fileman.GetDependencyList(piecepack);
                        if (deps != null)
                        {
                            foreach (var dep in deps)
                            {
                                if (!texpackset.Contains(dep))
                                {
                                    texpackset.Add(dep);
                                    texpackentries.Add(dep);
                                }
                            }
                        }
                        if (texturesxmlexport == false)//also dump textures from this pack if dumping .dds
                        {
                            if (piecepack.Pieces != null)
                            {
                                foreach (var kvp in piecepack.Pieces)
                                {
                                    exportAllDDS(kvp.Value?.TexturePack);
                                }
                            }
                        }
                    }
                }
                if (texturesexport)
                {
                    //textures get applied using first found, so try mirror this by reversing the list order (duplicate textures could be overwritten!)
                    texpackentries.Reverse();
                    foreach (var entry in texpackentries)
                    {
                        if (CancelProcess) { completeProcess("Process cancelled."); return; }
                        updateStatus($"Exporting {entry.Name}...");
                        try
                        {
                            if (texturesxmlexport)//standard XML export of texture pack...
                            {
                                exportXML(entry, texturespath);
                            }
                            else //dump all .dds files from texture pack to given folder
                            {
                                var texpack = fileman.LoadTexturePack(entry);
                                if (texpack == null)
                                {
                                    errorlist.Add($"{entry.Name} : Unable to load texture pack.");
                                    continue;
                                }
                                exportAllDDS(texpack);
                            }
                        }
                        catch (Exception ex)
                        {
                            errorlist.Add($"{entry.Name} : {ex.Message}");
                        }
                    }
                }

                var str = "Export process completed successfully.";
                if (errorlist.Count > 0)
                {
                    var strb = new StringBuilder();
                    strb.AppendLine($"{errorlist.Count} errors encountered during export:");
                    foreach (var err in errorlist)
                    {
                        strb.AppendLine(err);
                    }
                    str = strb.ToString();
                }
                completeProcess(str);
            });
        }

        private void ButtonCancel_Click(object sender, EventArgs e)
        {
            CancelProcess = true;
            if (InProcess == false)
            {
                Close();
            }
        }

        private void ExportForm_Load(object sender, EventArgs e)
        {
            var loc = Vector2.Max(Vector2.Zero, LocationSetting.GetVector2());
            if (loc != Vector2.Zero)
            {
                Location = new Point((int)loc.X, (int)loc.Y);
            }
            XmlCheckBox.Checked = XmlSetting.GetBool();
            XmlPathTextBox.Text = XmlPathSetting.GetString();
            TexturesCheckBox.Checked = TexturesSetting.GetBool();
            TexturesXmlCheckBox.Checked = TexturesXmlSetting.GetBool();
            TexturesPathTextBox.Text = TexturesPathSetting.GetString();
        }

        private void ExportForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            var l = Location;
            LocationSetting.Set(new Vector2(l.X, l.Y));
            XmlSetting.Set(XmlCheckBox.Checked);
            XmlPathSetting.Set(XmlPathTextBox.Text);
            TexturesSetting.Set(TexturesCheckBox.Checked);
            TexturesXmlSetting.Set(TexturesXmlCheckBox.Checked);
            TexturesPathSetting.Set(TexturesPathTextBox.Text);
        }
    }
}
