using CodeX.Core.Engine;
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

namespace CodeX.Forms
{
    public partial class StatsForm : Form
    {
        private StringBuilder StatsSB = new StringBuilder();

        public StatsForm()
        {
            InitializeComponent();

            Theme.Apply(this);
        }

        private void UpdateTimer_Tick(object sender, EventArgs e)
        {
            StatsSB.Clear();

            var allstats = Statistics.AllStatistics;
            foreach (var kvp in allstats)
            {
                StatsSB.AppendFormat("{0} : {1}\n", kvp.Value.Name, kvp.Value.ToString());
            }

            StatsLabel.Text = StatsSB.ToString();
        }
    }
}
