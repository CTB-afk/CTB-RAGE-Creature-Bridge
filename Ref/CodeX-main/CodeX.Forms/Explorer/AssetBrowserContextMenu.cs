using System;
using System.Windows.Forms;
using CodeX.Forms.BuildSystem;

namespace CodeX.Forms.Explorer
{
    public partial class AssetBrowserContextMenu : ContextMenuStrip
    {
        private ToolStripMenuItem CopyNamesItem;
        private AssetBrowser _browser;

        public AssetBrowserContextMenu(AssetBrowser browser)
        {
            _browser = browser;
            CopyNamesItem = new ToolStripMenuItem("Copy Selected Names");
            CopyNamesItem.Click += CopyNamesItem_Click;
            Items.Add(CopyNamesItem);

            // enable/disable according to selection
            _browser.OnSelectedItemsChanged += Browser_OnSelectedItemsChanged;
            Browser_OnSelectedItemsChanged(_browser);
        }
            
        private void Browser_OnSelectedItemsChanged(AssetBrowser obj)
        {
            CopyNamesItem.Enabled = (_browser.SelectedItems.Count > 0);
        }

        private void CopyNamesItem_Click(object sender, EventArgs e)
        {
            _browser.CopySelectedNamesToClipboard();
        }
    }
}