using System;
using System.Windows.Forms;
using CodeX.Core.BuildSystem;
using CodeX.Forms.Explorer;

namespace CodeX.Forms.Explorer
{
    public partial class AssetBrowserContextMenu : ContextMenuStrip
    {
        private ToolStripMenuItem CopyNamesItem;
        private ToolStripMenuItem ExportSelectionItem;
        private AssetBrowser _browser;

        public AssetBrowserContextMenu(AssetBrowser browser)
        {
            _browser = browser;
            CopyNamesItem = new ToolStripMenuItem("Copy Selected Names");
            CopyNamesItem.Click += CopyNamesItem_Click;
            Items.Add(CopyNamesItem);

            ExportSelectionItem = new ToolStripMenuItem("Export selection (textures)");
            ExportSelectionItem.Click += ExportSelectionItem_Click;
            Items.Add(ExportSelectionItem);

            // enable/disable according to selection
            _browser.OnSelectedItemsChanged += Browser_OnSelectedItemsChanged;
            Browser_OnSelectedItemsChanged(_browser);
        }

        private void Browser_OnSelectedItemsChanged(AssetBrowser obj)
        {
            CopyNamesItem.Enabled = (_browser.SelectedItems.Count > 0);
            ExportSelectionItem.Enabled = (_browser.SelectedItems.Count > 0);
        }

        private void CopyNamesItem_Click(object sender, EventArgs e)
        {
            _browser.CopySelectedNamesToClipboard();
        }

        private void ExportSelectionItem_Click(object sender, EventArgs e)
        {
            try
            {
                // Get EditorScene from the runtime AssetBrowser instance (partial types mean Editor property exists at runtime).
                var editorProp = _browser.GetType().GetProperty("Editor");
                var editor = editorProp?.GetValue(_browser) as CodeX.Core.Editor.EditorScene;

                // call exporter using the SelectedItems provided by this partial AssetBrowser
                ExportSelectedFromAssetBrowser.ExportSelectionToPropFiles(_browser.SelectedItems, editor);

                // Optionally notify user (simple message box)
                MessageBox.Show("Exported selection to Export folder.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Export failed: {ex.Message}", "Export", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}