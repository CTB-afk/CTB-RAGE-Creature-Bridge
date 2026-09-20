using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CodeX.Forms.Themes
{
    public class ThemeListView : ListView
    {
        private Theme Theme;

        public void SetTheme(Theme theme)
        {
            Theme = theme;
            BackColor = theme.WindowBack;
            ForeColor = theme.Fore;
            //OwnerDraw = true; //TODO: uncomment this to draw everything manually...
        }

        protected override void OnDrawColumnHeader(DrawListViewColumnHeaderEventArgs e)
        {
            //TODO: manually draw listview using theme colours...
            base.OnDrawColumnHeader(e);
        }
        protected override void OnDrawItem(DrawListViewItemEventArgs e)
        {
            //TODO: manually draw listview using theme colours...
            base.OnDrawItem(e);
        }
        protected override void OnDrawSubItem(DrawListViewSubItemEventArgs e)
        {
            //TODO: manually draw listview using theme colours...
            base.OnDrawSubItem(e);
        }
    }
}
