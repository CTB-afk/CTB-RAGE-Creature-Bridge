using CodeX.Core;
using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Forms;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CodeX
{
    public partial class MainForm : SceneForm
    {
        private Core.Engine.Console EngineConsole = new Core.Engine.Console();

        public MainForm()
        {
            InitializeComponent();

            EngineConsole.OnMessage += Console_OnMessage;
        }

        private void Console_OnMessage(object sender, ConsoleMessage e)
        {
            UpdateStatus(e.Message);
        }
    }
}
