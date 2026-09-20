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
    public partial class HashLookupForm : Form
    {
        private int StartingHeight;
        private string[] HashAlgs = { "Jenkins", "FowlerNollVo", "Bethesda" };

        public HashLookupForm(ExploreForm exploreForm)
        {
            InitializeComponent();

            Theme.Apply(this);

            StartingHeight = Height;
            InputTypeCombo.SelectedIndex = 0;
            MultiInputTypeCombo.SelectedIndex = 0;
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

            LowercaseCollisionsCheckBox.Checked = JenkIndex.LowerCaseCollisionsSetting.GetBool();
        }

        private void LookupHash()
        {
            OutputTextBox.Text = LookupHash(InputTextBox.Text, InputTypeCombo.Text, SingleAlgCombo.Text);
        }
        private void LookupHashes()
        {
            var alg = MultiAlgCombo.Text;
            var type = MultiInputTypeCombo.Text;
            var inputs = MultiInputTextBox.Text.Split('\n');
            var output = new StringBuilder();
            foreach (var input in inputs)
            {
                output.AppendLine(LookupHash(input.Trim(), type, alg));
            }
            MultiOutputTextBox.Text = output.ToString();
        }

        private string LookupHash(string input, string type, string alg)
        {
            uint hash = 0;
            ulong hashl = 0;
            var req64 = false;
            switch (alg)
            {
                case "FowlerNollVo":
                case "Bethesda":
                    req64 = true;
                    break;
            }
            if (type == "Hex")
            {
                try
                {
                    if (input.StartsWith("0x")) input = input.Substring(2);
                    if (req64) hashl = Convert.ToUInt64(input, 16);
                    else hash = Convert.ToUInt32(input, 16);
                }
                catch { return $"[Invalid {(req64 ? "64" : "32")}-bit hex value!]"; }
            }
            else if (type == "Signed")
            {
                if (req64)
                {
                    if (long.TryParse(input, out var ihashl)) hashl = (ulong)ihashl;
                    else return "[Invalid signed int64 value!]";
                }
                else
                {
                    if (int.TryParse(input, out var ihash)) hash = (uint)ihash;
                    else return "[Invalid signed int value!]";
                }
            }
            else if (type == "Unsigned")
            {
                if (req64)
                {
                    if (ulong.TryParse(input, out var uhashl)) hashl = uhashl;
                    else return "[Invalid unsigned int64 value!]";
                }
                else
                {
                    if (uint.TryParse(input, out var uhash)) hash = uhash;
                    else return "[Invalid unsigned int value!]";
                }
            }

            var str = "";
            if (alg == "Jenkins")
            {
                str = JenkIndex.TryGetStringNoCollision(hash);
                if (string.IsNullOrEmpty(str))
                {
                    str = JenkIndex.GenerateCollision(hash);
                }
            }
            else if (alg == "FowlerNollVo")
            {
                str = FnvIndex.TryGetString(hashl);
                if (string.IsNullOrEmpty(str))
                {
                    str = "[No match found]";
                }
            }
            else if (alg == "Bethesda")
            {
                str = "[Bethesda Hash Lookup TODO!]";
            }

            return str;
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

        private void InputTextBox_TextChanged(object sender, EventArgs e)
        {
            LookupHash();
        }

        private void InputTypeCombo_SelectedIndexChanged(object sender, EventArgs e)
        {
            LookupHash();
        }

        private void SingleAlgCombo_SelectedIndexChanged(object sender, EventArgs e)
        {
            LowercaseCollisionsCheckBox.Visible = SingleAlgCombo.Text == "Jenkins";
            LookupHash();
        }

        private void MultiAlgCombo_SelectedIndexChanged(object sender, EventArgs e)
        {
            LowercaseCollisionsCheckBox.Visible = MultiAlgCombo.Text == "Jenkins";
            LookupHashes();
        }

        private void MultiInputTextBox_TextChanged(object sender, EventArgs e)
        {
            LookupHashes();
        }

        private void MultiInputTypeCombo_SelectedIndexChanged(object sender, EventArgs e)
        {
            LookupHashes();
        }

        private void LowercaseCollisionsCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            JenkIndex.LowerCaseCollisionsSetting.Set(LowercaseCollisionsCheckBox.Checked);
            LookupHash();
            LookupHashes();
        }
    }
}
