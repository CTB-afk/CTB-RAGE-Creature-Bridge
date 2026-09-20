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

namespace CodeX.Forms.Explorer
{
    public partial class InfoForm : Form
    {
        public InfoForm()
        {
            InitializeComponent();
            Theme.Apply(this);
        }

        public void LoadInfo(string fileName, object info, string type = "Information")
        {
            Text = $"{fileName} - {type} - CodeX by dexyfex";
            InfoPropertyGrid.SelectedObject = info;
        }

    }
}
