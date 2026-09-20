using CodeX.Core.Utilities;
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

namespace CodeX.Forms.Explorer.Tools
{
    public partial class HashGenForm : Form
    {
        private int StartingHeight;
        private string[] HashAlgs = { "Jenkins", "FowlerNollVo", "Bethesda" };

        public HashGenForm(ExploreForm exploreForm)
        {
            InitializeComponent();

            Theme.Apply(this);

            StartingHeight = Height;
            MultiOutputTypeCombo.SelectedIndex = 0;
            SingleAlgCombo.Items.Clear();
            MultiAlgCombo.Items.Clear();
            foreach (var alg in HashAlgs)
            {
                SingleAlgCombo.Items.Add(alg);
                MultiAlgCombo.Items.Add(alg);
            }
            var defalg = "Jenkins";
            var game = exploreForm?.GetCurrentGame();
            if (game != null)
            {
                defalg = game.HashAlgorithm;
            }
            SingleAlgCombo.Text = defalg;
            MultiAlgCombo.Text = defalg;
        }

        private void InputTextBox_TextChanged(object sender, EventArgs e)
        {
            GenerateHash();
        }

        private void GenHash(string alg, string input, out string hex, out string signed, out string unsigned)
        {
            if (alg == "Jenkins")
            {
                var h = new JenkHash(input);
                hex = "0x" + h.Hex;
                signed = ((int)h.Hash).ToString();
                unsigned = h.Hash.ToString();
                JenkIndex.Ensure(input, "HashGenerator");
            }
            else if (alg == "FowlerNollVo")
            {
                var h = new FnvHash(input);
                hex = "0x" + h.Hex;
                signed = ((long)h.Hash).ToString();
                unsigned = h.Hash.ToString();
                FnvIndex.Ensure(input, "HashGenerator");
            }
            else if (alg == "Bethesda")
            {
                var h = new BsaHash(input);
                hex = "0x" + h.Hex;
                signed = ((long)h.Hash).ToString();
                unsigned = h.Hash.ToString();
                //TODO: add to bethesda hash index
            }
            else
            {
                hex = "";
                signed = "";
                unsigned = "";
            }
        }

        private void GenerateHash()
        {
            GenHash(SingleAlgCombo.Text, InputTextBox.Text, out var hex, out var signed, out var unsigned);
            HashHexTextBox.Text = hex;
            HashSignedTextBox.Text = signed;
            HashUnsignedTextBox.Text = unsigned;
        }

        private void GenerateHashes()
        {
            var alg = MultiAlgCombo.Text;
            var type = MultiOutputTypeCombo.Text;
            var input = MultiInputTextBox.Text;
            var inputs = input.Split('\n');
            var outputs = new StringBuilder();
            foreach (var str in inputs)
            {
                GenHash(alg, str.Trim(), out var hex, out var signed, out var unsigned);
                switch (type)
                {
                    case "Hex": outputs.AppendLine(hex); break;
                    case "Signed": outputs.AppendLine(signed); break;
                    case "Unsigned": outputs.AppendLine(unsigned); break;
                }
            }
            MultiOutputTextBox.Text = outputs.ToString();
        }

        private void MainTabControl_SelectedIndexChanged(object sender, EventArgs e)
        {
            var multiHeight = 500;
            if (MainTabControl.SelectedTab == SingleTabPage)
            {
                if (Height == multiHeight)
                {
                    Height = StartingHeight;
                }
            }
            else
            {
                if (Height == StartingHeight)
                {
                    Height = multiHeight;
                }
            }
        }

        private void SingleAlgCombo_SelectedIndexChanged(object sender, EventArgs e)
        {
            GenerateHash();
        }

        private void MultiAlgCombo_SelectedIndexChanged(object sender, EventArgs e)
        {
            GenerateHashes();
        }

        private void MultiInputTextBox_TextChanged(object sender, EventArgs e)
        {
            GenerateHashes();
        }

        private void MultiOutputTypeCombo_SelectedIndexChanged(object sender, EventArgs e)
        {
            GenerateHashes();
        }
    }
}
