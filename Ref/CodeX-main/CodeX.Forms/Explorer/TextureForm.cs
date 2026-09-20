using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Forms.Themes;
using CodeX.Forms.Utilities;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CodeX.Forms.Explorer
{
    public partial class TextureForm : Form
    {
        public ExploreForm ExploreForm;
        public GameArchiveFileInfo FileEntry { get; set; }
        //private ModelForm ModelForm = null; //TODO: update model viewer textures..
        public TexturePack Pack;
        public FileManager FileMan;
        private string FileName;
        private Texture CurrentTexture = null;
        private float CurrentZoom = 0.0f; //1.0 = 100%, 0.0 = stretch
        private bool Modified = false;
        private bool LoadingTexture = false;

        public static Setting GammaCorrectionSetting = Settings.Register("TextureForm.GammaCorrection", SettingType.Bool, true);



        public TextureForm(ExploreForm exploreForm)
        {
            ExploreForm = exploreForm;

            InitializeComponent();

            Theme.Apply(this);

            SelTextureMaskCombo.SelectedIndex = 0;
            OptionsGammaCorrectionMenu.Checked = GammaCorrectionSetting.GetBool();
        }



        public void LoadTexturePack(TexturePack pack, FileManager fman, string filename = "")
        {
            Pack = pack;
            FileEntry = pack?.FileInfo as GameArchiveFileInfo;
            FileMan = fman ?? ExploreForm?.GetFileManager(FileEntry);
            if (pack == null) return;
            if (string.IsNullOrEmpty(filename))
            {
                if (FileEntry != null)
                {
                    filename = FileEntry.Name;
                }
                else if (pack.FileInfo != null)
                {
                    filename = Path.GetFileName(pack.FileInfo.Path);
                }
                if (string.IsNullOrEmpty(filename))
                {
                    filename = "Texture Pack";
                }
            }
            FileName = filename;

            TexturesListView.Items.Clear();

            if (pack.Textures != null)
            {
                var texs = Pack.Textures.Values;
                List<Texture> texlist = new List<Texture>(texs);
                texlist.Sort((a, b) => { return a.Name?.CompareTo(b.Name) ?? 0; });

                foreach (var tex in texlist)
                {
                    ListViewItem lvi = TexturesListView.Items.Add(tex.Name);
                    lvi.ToolTipText = tex.Name;
                    lvi.Tag = tex;
                    lvi.SubItems.Add(tex.Width.ToString() + " x " + tex.Height.ToString() + ((tex.Depth > 1) ? " x " + tex.Depth.ToString() : ""));
                }

                if (TexturesListView.Items.Count > 0)
                {
                    TexturesListView.Items[0].Selected = true;
                }
                UpdateStatus(GetTexCountStr());
            }

            UpdateFormTitle();
            UpdateSaveAs();

        }


        private string GetTexCountStr()
        {
            var texs = Pack?.Textures;
            if (texs == null) return "";
            return texs.Count.ToString() + " texture" + ((texs.Count != 1) ? "s" : "");
        }


        private void SelectTexture(Texture tex)
        {
            TexturesListView.SelectedItems.Clear();
            if (tex == null) return;
            foreach (ListViewItem lvi in TexturesListView.Items)
            {
                if (lvi.Tag == tex)
                {
                    lvi.Selected = true;
                    break;
                }
            }
        }

        private void ShowTextureMip(Texture tex, int slice, int mip, bool mipchange)
        {
            if (LoadingTexture) return;
            LoadingTexture = true;
            CurrentTexture = tex;
            UpdateSelectedTextureMenus();

            if (tex == null)
            {
                SelTexturePictureBox.Image = null;
                SelTextureNameTextBox.Text = string.Empty;
                UpdateTextureSlicesCombo(0);
                UpdateTextureMipsCombo(0, 0, 0);
                DetailsPropertyGrid.SelectedObject = null;
                UpdateStatus(GetTexCountStr());
                LoadingTexture = false;
                return;
            }

            if (mipchange)
            {
                if (slice >= tex.Depth) slice = tex.Depth - 1;
                if (mip >= tex.MipLevels) mip = tex.MipLevels - 1;
            }
            else
            {
                UpdateTextureSlicesCombo(tex.Depth);
                UpdateTextureMipsCombo(tex.MipLevels, tex.Width, tex.Height);
            }

            SelTextureNameTextBox.Text = tex.Name;
            DetailsPropertyGrid.SelectedObject = tex;

            var rgbamask = GetSelectedTextureMask();
            var gammaCorrection = GammaCorrectionSetting.GetBool();

            try
            {
                int cmip = Math.Min(Math.Max(mip, 0), tex.MipLevels - 1);
                byte[] pixels = DDSIO.GetPixels(tex, cmip, slice, rgbamask, gammaCorrection);
                int w = tex.Width >> cmip;
                int h = tex.Height >> cmip;
                Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);

                if (pixels != null)
                {
                    var BoundsRect = new System.Drawing.Rectangle(0, 0, w, h);
                    BitmapData bmpData = bmp.LockBits(BoundsRect, ImageLockMode.WriteOnly, bmp.PixelFormat);
                    IntPtr ptr = bmpData.Scan0;
                    int bytes = bmpData.Stride * bmp.Height;
                    Marshal.Copy(pixels, 0, ptr, bytes);
                    bmp.UnlockBits(bmpData);
                }

                var dimstr = w.ToString() + " x " + h.ToString();

                SelTexturePictureBox.Image = bmp;

                var str1 = GetTexCountStr();
                var str2 = tex.Name + ", slice " + slice.ToString() + ", mip " + cmip.ToString() + ", " + dimstr;
                if (!string.IsNullOrEmpty(str1))
                {
                    UpdateStatus(str1 + ". " + str2);
                }
                else
                {
                    UpdateStatus(str2);
                }
            }
            catch (Exception ex)
            {
                UpdateStatus("Error reading texture mip: " + ex.ToString());
                SelTexturePictureBox.Image = null;
            }

            UpdateZoom();

            LoadingTexture = false;
        }

        private void ShowCurrentTexture()
        {
            var slice = SelTextureSliceCombo.SelectedIndex;
            var mip = SelTextureMipCombo.SelectedIndex;
            ShowTextureMip(CurrentTexture, slice, mip, true);
        }

        private void AddTextures()
        {
            if (Pack?.Textures == null) return;

            var texs = OpenImageFiles(true);
            if (texs == null) return;
            if (texs.Length == 0) return;
            var tex = texs[0];

            var textures = new List<Texture>();
            textures.AddRange(Pack.Textures.Values);
            textures.AddRange(texs);

            Pack.BuildFromTextureList(textures);

            Modified = true;

            LoadTexturePack(Pack, FileMan, FileName);

            SelectTexture(tex);

            UpdateModelFormTextures();
        }

        private void RemoveTexture()
        {
            if (Pack?.Textures == null) return;
            if (CurrentTexture == null) return;

            var textures = new List<Texture>();
            foreach (var tex in Pack.Textures.Values)
            {
                if (tex != CurrentTexture)
                {
                    textures.Add(tex);
                }
            }

            Pack.BuildFromTextureList(textures);

            Modified = true;

            LoadTexturePack(Pack, FileMan, FileName);

            SelectTexture(null);

            UpdateModelFormTextures();
        }

        private void ReplaceTexture()
        {
            if (Pack?.Textures == null) return;
            if (CurrentTexture == null) return;

            var texs = OpenImageFiles(false);
            if (texs == null) return;
            if (texs.Length == 0) return;
            var tex = texs[0];
            if (tex == null) return;

            tex.Name = CurrentTexture.Name;
            //tex.Usage = CurrentTexture.Usage; //TODO:### update additional properties
            //tex.UsageFlags = CurrentTexture.UsageFlags;

            var textures = new List<Texture>();
            foreach (var t in Pack.Textures.Values)
            {
                if (t != CurrentTexture)
                {
                    textures.Add(t);
                }
            }
            textures.Add(tex);

            Pack.BuildFromTextureList(textures);

            Modified = true;

            LoadTexturePack(Pack, FileMan, FileName);

            SelectTexture(tex);

            UpdateModelFormTextures();
        }

        private void RenameTexture(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            if (Pack?.Textures == null) return;
            if (CurrentTexture == null) return;
            if (CurrentTexture.Name == name) return;

            var tex = CurrentTexture;

            tex.Name = name;

            var textures = new List<Texture>();
            textures.AddRange(Pack.Textures.Values);

            Pack.BuildFromTextureList(textures);

            Modified = true;

            foreach (ListViewItem lvi in TexturesListView.Items)
            {
                if (lvi.Tag == tex)
                {
                    lvi.Text = tex.Name;
                    lvi.ToolTipText = tex.Name;
                    break;
                }
            }

            UpdateFormTitle();
            UpdateSaveAs();
            UpdateModelFormTextures();
        }


        private Texture[] OpenImageFiles(bool multi)
        {
            OpenImageFileDialog.Multiselect = multi;
            if (OpenImageFileDialog.ShowDialog() != DialogResult.OK) return null;

            var fns = OpenImageFileDialog.FileNames;
            if (fns == null) return null;
            var texs = new List<Texture>();
            foreach (var fn in fns)
            {
                if (!File.Exists(fn)) continue; //couldn't find file?
                var ext = Path.GetExtension(fn).ToLowerInvariant();
                var error = "";
                Texture tex = null;
                try
                {
                    switch (ext)
                    {
                        case ".dds": tex = OpenDDSFile(fn); break;
                        default: tex = OpenImageFile(fn); break;
                    }
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }
                if (tex != null)
                {
                    texs.Add(tex);
                }
                else
                {
                    //if (string.IsNullOrEmpty(error))
                    //{
                    //    error = "The texture format is not supported.";
                    //}
                    if (!string.IsNullOrEmpty(error))
                    {
                        MessageBoxEx.Show(this, "Unable to load " + fn + ".\nInfo: " + error);
                    }
                }
            }
            if (texs.Count > 0)
            {
                return texs.ToArray();
            }
            return null;
        }

        private Texture OpenDDSFile(string fn)
        {
            var dds = File.ReadAllBytes(fn);
            var tex = DDSIO.GetTexture(dds);
            tex.Name = Path.GetFileNameWithoutExtension(fn);
            JenkIndex.Ensure(tex.Name?.ToLowerInvariant());
            return tex;
        }
        private Texture OpenImageFile(string fn)
        {
            var src = ImageUtil.CreateTextureFromFile(fn);
            var fns = Path.GetFileName(fn);
            var fext = Path.GetExtension(fn).ToLowerInvariant();

            var frm = new Form();
            frm.Text = "Import Image Options";
            frm.Size = new Size(300, 200);
            frm.FormBorderStyle = FormBorderStyle.FixedDialog;
            frm.MinimizeBox = false;
            frm.MaximizeBox = false;
            frm.StartPosition = FormStartPosition.CenterParent;
            var lbl1 = new Label() { AutoSize = true, Text = $"File: {fns}", Location = new Point(10, 10) };
            var lbl3 = new Label() { AutoSize = true, Text = $"Size: {src.Width} x {src.Height}", Location = new Point(10, 30) };
            var lbl2 = new Label() { AutoSize = true, Text = "Format:", Location = new Point(10, 60) };
            var fmtdd = new ComboBox() { Width = 160, Location = new Point(70, 57), DropDownStyle = ComboBoxStyle.DropDownList, };
            fmtdd.Items.Add("DXT1/BC1 (RGB no alpha)");
            fmtdd.Items.Add("DXT5/BC3 (RGBA)");
            fmtdd.Items.Add("Uncompressed (RGBA)");
            fmtdd.SelectedIndex = ((fext == ".png") || (fext == ".gif")) ? 1 : 0;
            var mipcb = new CheckBox() { AutoSize = true, Text = "Generate Mips", Location = new Point(70, 90), Checked = true };
            var okbut = new Button() { Width = 80, Height = 23, Text = "Ok", Location = new Point(190, 130) };
            var canbut = new Button() { Width = 80, Height = 23, Text = "Cancel", Location = new Point(15, 130) };
            frm.Controls.Add(lbl1);
            frm.Controls.Add(lbl2);
            frm.Controls.Add(lbl3);
            frm.Controls.Add(fmtdd);
            frm.Controls.Add(mipcb);
            frm.Controls.Add(okbut);
            frm.Controls.Add(canbut);
            frm.CancelButton = canbut;
            okbut.Select();
            okbut.Click += new EventHandler((obj, e) => { frm.DialogResult = DialogResult.OK; frm.Close(); });
            if (frm.ShowDialog(this) == DialogResult.Cancel) return null;

            var formati = fmtdd.SelectedIndex;
            var genmips = mipcb.Checked;

            if (genmips)
            {
                DDSIO.GenerateMips(src);
            }

            switch (formati)
            {
                case 0: //DXT1/BC1
                    DDSIO.ConvertRGBA8ToBC1(src);
                    break;
                case 1: //DXT5/BC3
                    DDSIO.ConvertRGBA8ToBC3(src);
                    break;
            }

            return src;
        }


        private void UpdateModelFormTextures() //TODO###
        {
            //if (ModelForm == null) return;

            //ModelForm.UpdateEmbeddedTextures();
        }

        private void UpdateFormTitle()
        {
            Text = FileName + (Modified ? "*" : "") + " - Texture Pack - CodeX by dexyfex";
        }

        private void UpdateStatus(string text)
        {
            StatusLabel.Text = text;
        }

        private void UpdateZoom()
        {
            //update the image controls for the current zoom level

            var img = SelTexturePictureBox.Image;

            if (CurrentZoom <= 0.0f)
            {
                //stretch image to fit the area available.
                SelTexturePanel.AutoScroll = false;
                SelTexturePictureBox.SizeMode = PictureBoxSizeMode.Zoom;
                SelTexturePictureBox.Width = SelTexturePanel.Width - 2;
                SelTexturePictureBox.Height = SelTexturePanel.Height - 2;
                SelTexturePictureBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            }
            else
            {
                //zoom to the given pixel ratio...
                var w = (int)(img.Width * CurrentZoom);
                var h = (int)(img.Height * CurrentZoom);
                SelTexturePictureBox.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                SelTexturePictureBox.SizeMode = PictureBoxSizeMode.StretchImage;
                SelTexturePictureBox.Width = w;
                SelTexturePictureBox.Height = h;
                SelTexturePanel.AutoScroll = true;
            }

        }

        private void UpdateSaveAs()
        {
            var tname = Path.GetExtension(FileName).Substring(1).ToUpperInvariant();
            FileSaveMenu.Text = "Save " + tname;
            FileSaveAsMenu.Text = "Save " + tname + " As...";
            ToolbarSaveButton.Text = FileSaveMenu.Text;
            ToolbarSaveMenu.Text = FileSaveMenu.Text;
            ToolbarSaveAsMenu.Text = FileSaveAsMenu.Text;
        }

        private void UpdateSelectedTextureMenus()
        {
            if (CurrentTexture == null)
            {
                FileSaveTextureAsMenu.Text = "Save Texture As...";
                ToolbarSaveTextureAsMenu.Text = "Save Texture As...";
                ToolbarSaveSelectedButton.Text = "Save Selected Texture As...";
                FileSaveTextureAsMenu.Enabled = false;
                EditRemoveMenu.Enabled = false;
                EditReplaceMenu.Enabled = false;
                ToolbarSaveTextureAsMenu.Enabled = false;
                ToolbarSaveSelectedButton.Enabled = false;
                ToolbarRemoveButton.Enabled = false;
                ToolbarReplaceButton.Enabled = false;
            }
            else
            {
                string fname = CurrentTexture.Name + ".dds";
                string sas = "Save " + fname + " As...";
                FileSaveTextureAsMenu.Text = sas;
                ToolbarSaveTextureAsMenu.Text = sas;
                ToolbarSaveSelectedButton.Text = sas;
                FileSaveTextureAsMenu.Enabled = true;
                EditRemoveMenu.Enabled = true;
                EditReplaceMenu.Enabled = true;
                ToolbarSaveTextureAsMenu.Enabled = true;
                ToolbarSaveSelectedButton.Enabled = true;
                ToolbarRemoveButton.Enabled = true;
                ToolbarReplaceButton.Enabled = true;
            }
        }




        private void SaveTexturePack(bool saveas = false)
        {
            if (Pack == null) return;
            if (!(ExploreForm?.EditMode ?? false))
            {
                saveas = true;
            }

            var isinarchive = false;
            var fileInfo = Pack.FileInfo as GameArchiveFileInfo;
            if (fileInfo == null)
            {
                saveas = true;
            }
            else
            {
                if (fileInfo?.Parent != null)
                {
                    if (!saveas)
                    {
                        isinarchive = true;
                        var warning = FileMan?.GetFileEditWarning(fileInfo);
                        if (!string.IsNullOrEmpty(warning))
                        {
                            warning += " - Are you SURE you want to save this file?\r\nWARNING: This could cause permanent damage to your game!!!";
                            if (MessageBoxEx.Show(this, warning, "WARNING: Are you sure about this?", MessageBoxButtons.YesNo) != DialogResult.Yes)
                            {
                                saveas = true;//that was a close one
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
                    saveas = true;//this probably shouldn't happen
                }
            }

            var data = Pack.Save();

            if (saveas) //save direct to filesystem in external location
            {
                var tnameu = Path.GetExtension(FileName).Substring(1).ToUpperInvariant();
                var tnamel = tnameu.ToLowerInvariant();
                SavePackFileDialog.Filter = tnameu + " files|*." + tnamel + "|All files|*.*";
                SavePackFileDialog.FileName = FileName;
                if (SavePackFileDialog.ShowDialog() != DialogResult.OK) return;
                string fpath = SavePackFileDialog.FileName;
                File.WriteAllBytes(fpath, data);
            }
            else if (!isinarchive) //save direct to filesystem in explorer
            {
                File.WriteAllBytes(fileInfo.Path, data);
                ExploreForm?.RefreshMainListViewInvoke(); //update the file details in explorer...
            }
            else //save to archive...
            {
                if (!(ExploreForm?.EnsureArchiveEditable(fileInfo.Archive) ?? false))
                {
                    MessageBoxEx.Show(this, "Unable to save file, selected game archive is not in an editable state!");
                    return;
                }

                var fman = ExploreForm?.GetFileManager(fileInfo);
                if (fman != null)
                {
                    Pack.FileInfo = fman.CreateFile(fileInfo.Parent, fileInfo.Name, data);
                    ExploreForm?.RefreshMainListViewInvoke(); //update the file details in explorer...
                }
            }

            Modified = false;
            UpdateStatus(FileName + " saved successfully at " + DateTime.Now.ToString());
            UpdateFormTitle();
        }

        private void SaveTextureAs()
        {
            if (CurrentTexture == null) return;
            string fname = CurrentTexture.Name + ".dds";
            SaveDDSFileDialog.FileName = fname;
            if (SaveDDSFileDialog.ShowDialog() != DialogResult.OK) return;
            string fpath = SaveDDSFileDialog.FileName;
            byte[] dds = DDSIO.GetDDSFile(CurrentTexture);
            File.WriteAllBytes(fpath, dds);
        }

        private void SaveAllTextures()
        {
            if (Pack.Textures == null) return;
            if (FolderBrowserDialog.ShowDialog() != DialogResult.OK) return;
            var folder = FolderBrowserDialog.SelectedPath;
            foreach (var tex in Pack.Textures.Values)
            {
                byte[] dds = DDSIO.GetDDSFile(tex);
                string bpath = folder + "\\" + tex.Name;
                string fpath = bpath + ".dds";
                int c = 1;
                while (File.Exists(fpath))
                {
                    fpath = bpath + "_Copy" + c.ToString() + ".dds";
                    c++;
                }
                File.WriteAllBytes(fpath, dds);
            }
        }



        private void UpdateTextureSlicesCombo(int slices)
        {
            SelTextureSliceCombo.Items.Clear();
            for (int i = 0; i < slices; i++)
            {
                SelTextureSliceCombo.Items.Add(i);
            }
            if (SelTextureSliceCombo.Items.Count > 0)
            {
                SelTextureSliceCombo.SelectedIndex = 0;
            }
            SelTextureSliceLabel.Text = $"({SelTextureSliceCombo.Items.Count})";
        }
        private void UpdateTextureMipsCombo(int mips, int width, int height)
        {
            SelTextureMipCombo.Items.Clear();
            for (int i = 0; i < mips; i++)
            {
                SelTextureMipCombo.Items.Add($"{i}: {width} x {height}");
                width /= 2;
                height /= 2;
            }
            if (SelTextureMipCombo.Items.Count > 0)
            {
                SelTextureMipCombo.SelectedIndex = 0;
            }
            SelTextureMipLabel.Text = $"({SelTextureMipCombo.Items.Count})";
        }
        private uint GetSelectedTextureMask()
        {
            switch (SelTextureMaskCombo.SelectedIndex)
            {
                default:
                case 0: return 0xFFFFFFFF;
                case 1: return 0xFFFFFF00;
                case 2: return 0xFF000000;
                case 3: return 0x00FF0000;
                case 4: return 0x0000FF00;
                case 5: return 0x000000FF;
            }
        }

        private void TexturesListView_SelectedIndexChanged(object sender, EventArgs e)
        {
            Texture tex = null;
            if (TexturesListView.SelectedItems.Count == 1)
            {
                tex = TexturesListView.SelectedItems[0].Tag as Texture;
            }
            ShowTextureMip(tex, 0, 0, false);
        }

        private void SelTextureSliceCombo_SelectedIndexChanged(object sender, EventArgs e)
        {
            ShowCurrentTexture();
        }

        private void SelTextureMipCombo_SelectedIndexChanged(object sender, EventArgs e)
        {
            ShowCurrentTexture();
        }

        private void SelTextureMaskCombo_SelectedIndexChanged(object sender, EventArgs e)
        {
            ShowCurrentTexture();
        }

        private void SelTextureZoomCombo_TextChanged(object sender, EventArgs e)
        {
            string s = SelTextureZoomCombo.Text;
            if (s.EndsWith("%")) s = s.Substring(0, s.Length - 1);

            float f;
            if (!float.TryParse(s, out f))
            {
                CurrentZoom = 0.0f;
            }
            else
            {
                CurrentZoom = Math.Min(Math.Max(f, 0.0f), 5000.0f) * 0.01f;
            }
            UpdateZoom();
        }

        private void SelTextureNameTextBox_TextChanged(object sender, EventArgs e)
        {
            RenameTexture(SelTextureNameTextBox.Text);
        }

        private void FileSaveMenu_Click(object sender, EventArgs e)
        {
            SaveTexturePack();
        }

        private void FileSaveAsMenu_Click(object sender, EventArgs e)
        {
            SaveTexturePack(true);
        }

        private void FileSaveTextureAsMenu_Click(object sender, EventArgs e)
        {
            SaveTextureAs();
        }

        private void FileSaveAllTexturesMenu_Click(object sender, EventArgs e)
        {
            SaveAllTextures();
        }

        private void EditAddMenu_Click(object sender, EventArgs e)
        {
            AddTextures();
        }

        private void EditRemoveMenu_Click(object sender, EventArgs e)
        {
            RemoveTexture();
        }

        private void EditReplaceMenu_Click(object sender, EventArgs e)
        {
            ReplaceTexture();
        }

        private void ViewZoomFillMenu_Click(object sender, EventArgs e)
        {
            SelTextureZoomCombo.Text = "Fill";
        }

        private void ViewZoom100Menu_Click(object sender, EventArgs e)
        {
            SelTextureZoomCombo.Text = "100%";
        }

        private void ViewZoom200Menu_Click(object sender, EventArgs e)
        {
            SelTextureZoomCombo.Text = "200%";
        }

        private void ViewZoom400Menu_Click(object sender, EventArgs e)
        {
            SelTextureZoomCombo.Text = "400%";
        }

        private void OptionsGammaCorrectionMenu_Click(object sender, EventArgs e)
        {
            OptionsGammaCorrectionMenu.Checked = !OptionsGammaCorrectionMenu.Checked;
            GammaCorrectionSetting.Set(OptionsGammaCorrectionMenu.Checked);
            ShowCurrentTexture();
        }

        private void ToolbarSaveButton_ButtonClick(object sender, EventArgs e)
        {
            if (Pack != null)
            {
                SaveTexturePack();
            }
            else
            {
                SaveTextureAs();
            }
        }

        private void ToolbarSaveMenu_Click(object sender, EventArgs e)
        {
            SaveTexturePack();
        }

        private void ToolbarSaveAsMenu_Click(object sender, EventArgs e)
        {
            SaveTexturePack(true);
        }

        private void ToolbarSaveTextureAsMenu_Click(object sender, EventArgs e)
        {
            SaveTextureAs();
        }

        private void ToolbarSaveAllTexturesMenu_Click(object sender, EventArgs e)
        {
            SaveAllTextures();
        }

        private void ToolbarSaveSelectedButton_Click(object sender, EventArgs e)
        {
            SaveTextureAs();
        }

        private void ToolbarAddButton_Click(object sender, EventArgs e)
        {
            AddTextures();
        }

        private void ToolbarRemoveButton_Click(object sender, EventArgs e)
        {
            RemoveTexture();
        }

        private void ToolbarReplaceButton_Click(object sender, EventArgs e)
        {
            ReplaceTexture();
        }
    }
}
