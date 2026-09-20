using System.Linq;
using CodeX.Forms;
using CodeX.Core.Editor;
using CodeX.Core.Engine;
using CodeX.Forms.BuildSystem;

namespace CodeX.Forms.Explorer
{
    public static class ExportSelectedFromAssetBrowser
    {
        // Call this from a context-menu or toolbar command
        public static void ExportSelected(AssetBrowser browser, ExportForm exportForm, EditorScene editor)
        {
            if ((browser == null) || (exportForm == null)) return;

            // collect distinct piece packs from selected items
            var packs = browser.SelectedItems
                .Select(i => i?.FilePack as PiecePack)
                .Where(p => p != null)
                .Distinct()
                .ToList();

            if (packs.Count == 0)
            {
                // nothing useful selected
                exportForm.Show();
                exportForm.BringToFront();
                return;
            }

            // Try get FileManager from current editor game context
            var fman = editor?.Game?.FileManager;

            // If we have at least one pack, select the first for the export form.
            // (ExportForm currently supports a PiecePack + FileManager overload; extend later to pass multiple packs if you need.)
            exportForm.SetSelection(packs[0], fman);

            exportForm.Show();
            exportForm.BringToFront();
        }
    }
}