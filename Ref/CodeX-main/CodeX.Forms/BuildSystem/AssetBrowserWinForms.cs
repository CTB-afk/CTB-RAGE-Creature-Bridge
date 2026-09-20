using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace CodeX.Forms.BuildSystem
{
    // WinForms AssetBrowser (moved from Core). Keep this in the Forms project so System.Windows.Forms is available.
    public partial class AssetBrowser
    {
        // Current single-selected item kept for backwards-compatibility:
        public AssetItem SelectedItem { get; private set; }

        // Multi-selection collection
        private List<AssetItem> _selectedItems = new();
        public IReadOnlyList<AssetItem> SelectedItems => _selectedItems.AsReadOnly();

        // Event raised when selected items change
        public event Action<AssetBrowser> OnSelectedItemsChanged;

        // Call this from your list view selection changed handler
        private void ListView_SelectionChanged(object sender, EventArgs e)
        {
            var listView = sender as ListView;
            if (listView == null) return;

            _selectedItems.Clear();
            foreach (ListViewItem lvi in listView.SelectedItems)
            {
                if (lvi?.Tag is AssetItem ai)
                {
                    _selectedItems.Add(ai);
                }
            }

            SelectedItem = _selectedItems.FirstOrDefault();
            OnSelectedItemsChanged?.Invoke(this);
        }

        // Utility: copy names of selected items to clipboard
        public void CopySelectedNamesToClipboard()
        {
            if (_selectedItems.Count == 0) return;
            var names = string.Join(Environment.NewLine, _selectedItems.Select(i => i?.Name ?? ""));
            try
            {
                Clipboard.SetText(names);
            }
            catch
            {
                // swallow or log depending on your logging approach
            }
        }
    }

    // Simple asset item wrapper used by the WinForms asset browser
    public class AssetItem
    {
        public string Name { get; set; }
        public object Asset { get; set; } // actual Asset model
        public object FilePack { get; set; } // e.g. PiecePack or texture pack reference
    }
}