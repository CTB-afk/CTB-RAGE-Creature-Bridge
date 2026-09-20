using CodeX.Core.Editor;
using CodeX.Forms.Themes;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CodeX.Forms.Panels
{
    public partial class InfoPanel : UserControl
    {
        public InfoPanel()
        {
            InitializeComponent();

            Theme.Apply(this);
        }


        public void SetSelection(List<EditorSelectionItem> list)
        {
            if ((list == null) || (list.Count == 0))
            {
                InfoPropertyGrid.SelectedObject = null;
            }
            if (list.Count == 1)
            {
                InfoPropertyGrid.SelectedObject = list[0].DisplayObject;
            }
            else
            {
                var arr = new object[list.Count];
                for (int i = 0; i < list.Count; i++)
                {
                    arr[i] = list[i].DisplayObject;
                }
                InfoPropertyGrid.SelectedObjects = arr;
            }
        }
        public void SetSelection(object obj)
        {
            if (obj is Array arr)
            {
                if (arr.Length == 1)
                {
                    foreach (var item in arr)
                    {
                        InfoPropertyGrid.SelectedObject = item;
                        break;
                    }
                }
                else
                {
                    InfoPropertyGrid.SelectedObject = arr;
                }
            }
            else
            {
                InfoPropertyGrid.SelectedObject = obj;
            }

        }


    }
}
