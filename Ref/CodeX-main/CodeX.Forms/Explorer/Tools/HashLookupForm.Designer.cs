namespace CodeX.Forms.Explorer.Tools
{
    partial class HashLookupForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(HashLookupForm));
            MainTabControl = new System.Windows.Forms.TabControl();
            SingleTabPage = new System.Windows.Forms.TabPage();
            SingleAlgCombo = new System.Windows.Forms.ComboBox();
            InputTypeCombo = new System.Windows.Forms.ComboBox();
            InputTextBox = new System.Windows.Forms.TextBox();
            label1 = new System.Windows.Forms.Label();
            OutputTextBox = new System.Windows.Forms.TextBox();
            label2 = new System.Windows.Forms.Label();
            MultiTabPage = new System.Windows.Forms.TabPage();
            splitContainer1 = new System.Windows.Forms.SplitContainer();
            MultiInputTypeCombo = new System.Windows.Forms.ComboBox();
            label3 = new System.Windows.Forms.Label();
            MultiInputTextBox = new Controls.TextBoxFix();
            MultiAlgCombo = new System.Windows.Forms.ComboBox();
            label4 = new System.Windows.Forms.Label();
            MultiOutputTextBox = new Controls.TextBoxFix();
            LowercaseCollisionsCheckBox = new System.Windows.Forms.CheckBox();
            MainTabControl.SuspendLayout();
            SingleTabPage.SuspendLayout();
            MultiTabPage.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)splitContainer1).BeginInit();
            splitContainer1.Panel1.SuspendLayout();
            splitContainer1.Panel2.SuspendLayout();
            splitContainer1.SuspendLayout();
            SuspendLayout();
            // 
            // MainTabControl
            // 
            MainTabControl.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            MainTabControl.Controls.Add(SingleTabPage);
            MainTabControl.Controls.Add(MultiTabPage);
            MainTabControl.Location = new System.Drawing.Point(0, 1);
            MainTabControl.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            MainTabControl.Name = "MainTabControl";
            MainTabControl.SelectedIndex = 0;
            MainTabControl.Size = new System.Drawing.Size(507, 99);
            MainTabControl.TabIndex = 1;
            MainTabControl.SelectedIndexChanged += MainTabControl_SelectedIndexChanged;
            // 
            // SingleTabPage
            // 
            SingleTabPage.Controls.Add(SingleAlgCombo);
            SingleTabPage.Controls.Add(InputTypeCombo);
            SingleTabPage.Controls.Add(InputTextBox);
            SingleTabPage.Controls.Add(label1);
            SingleTabPage.Controls.Add(OutputTextBox);
            SingleTabPage.Controls.Add(label2);
            SingleTabPage.Location = new System.Drawing.Point(4, 24);
            SingleTabPage.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            SingleTabPage.Name = "SingleTabPage";
            SingleTabPage.Padding = new System.Windows.Forms.Padding(4, 3, 4, 3);
            SingleTabPage.Size = new System.Drawing.Size(499, 71);
            SingleTabPage.TabIndex = 0;
            SingleTabPage.Text = "Single";
            SingleTabPage.UseVisualStyleBackColor = true;
            // 
            // SingleAlgCombo
            // 
            SingleAlgCombo.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            SingleAlgCombo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            SingleAlgCombo.FormattingEnabled = true;
            SingleAlgCombo.Location = new System.Drawing.Point(381, 7);
            SingleAlgCombo.Name = "SingleAlgCombo";
            SingleAlgCombo.Size = new System.Drawing.Size(109, 23);
            SingleAlgCombo.TabIndex = 8;
            SingleAlgCombo.SelectedIndexChanged += SingleAlgCombo_SelectedIndexChanged;
            // 
            // InputTypeCombo
            // 
            InputTypeCombo.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            InputTypeCombo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            InputTypeCombo.FormattingEnabled = true;
            InputTypeCombo.Items.AddRange(new object[] { "Hex", "Signed", "Unsigned" });
            InputTypeCombo.Location = new System.Drawing.Point(265, 7);
            InputTypeCombo.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            InputTypeCombo.Name = "InputTypeCombo";
            InputTypeCombo.Size = new System.Drawing.Size(109, 23);
            InputTypeCombo.TabIndex = 6;
            InputTypeCombo.SelectedIndexChanged += InputTypeCombo_SelectedIndexChanged;
            // 
            // InputTextBox
            // 
            InputTextBox.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            InputTextBox.Location = new System.Drawing.Point(59, 7);
            InputTextBox.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            InputTextBox.Name = "InputTextBox";
            InputTextBox.Size = new System.Drawing.Size(198, 23);
            InputTextBox.TabIndex = 1;
            InputTextBox.TextChanged += InputTextBox_TextChanged;
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new System.Drawing.Point(12, 10);
            label1.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            label1.Name = "label1";
            label1.Size = new System.Drawing.Size(37, 15);
            label1.TabIndex = 0;
            label1.Text = "Hash:";
            // 
            // OutputTextBox
            // 
            OutputTextBox.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            OutputTextBox.Location = new System.Drawing.Point(59, 37);
            OutputTextBox.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            OutputTextBox.Name = "OutputTextBox";
            OutputTextBox.Size = new System.Drawing.Size(431, 23);
            OutputTextBox.TabIndex = 3;
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new System.Drawing.Point(12, 40);
            label2.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            label2.Name = "label2";
            label2.Size = new System.Drawing.Size(31, 15);
            label2.TabIndex = 2;
            label2.Text = "Text:";
            // 
            // MultiTabPage
            // 
            MultiTabPage.Controls.Add(splitContainer1);
            MultiTabPage.Location = new System.Drawing.Point(4, 24);
            MultiTabPage.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            MultiTabPage.Name = "MultiTabPage";
            MultiTabPage.Padding = new System.Windows.Forms.Padding(4, 3, 4, 3);
            MultiTabPage.Size = new System.Drawing.Size(499, 71);
            MultiTabPage.TabIndex = 1;
            MultiTabPage.Text = "Multi";
            MultiTabPage.UseVisualStyleBackColor = true;
            // 
            // splitContainer1
            // 
            splitContainer1.Dock = System.Windows.Forms.DockStyle.Fill;
            splitContainer1.FixedPanel = System.Windows.Forms.FixedPanel.Panel1;
            splitContainer1.Location = new System.Drawing.Point(4, 3);
            splitContainer1.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            splitContainer1.Name = "splitContainer1";
            // 
            // splitContainer1.Panel1
            // 
            splitContainer1.Panel1.Controls.Add(MultiInputTypeCombo);
            splitContainer1.Panel1.Controls.Add(label3);
            splitContainer1.Panel1.Controls.Add(MultiInputTextBox);
            // 
            // splitContainer1.Panel2
            // 
            splitContainer1.Panel2.Controls.Add(MultiAlgCombo);
            splitContainer1.Panel2.Controls.Add(label4);
            splitContainer1.Panel2.Controls.Add(MultiOutputTextBox);
            splitContainer1.Size = new System.Drawing.Size(491, 65);
            splitContainer1.SplitterDistance = 172;
            splitContainer1.SplitterWidth = 5;
            splitContainer1.TabIndex = 0;
            // 
            // MultiInputTypeCombo
            // 
            MultiInputTypeCombo.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            MultiInputTypeCombo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            MultiInputTypeCombo.FormattingEnabled = true;
            MultiInputTypeCombo.Items.AddRange(new object[] { "Hex", "Signed", "Unsigned" });
            MultiInputTypeCombo.Location = new System.Drawing.Point(59, 2);
            MultiInputTypeCombo.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            MultiInputTypeCombo.Name = "MultiInputTypeCombo";
            MultiInputTypeCombo.Size = new System.Drawing.Size(109, 23);
            MultiInputTypeCombo.TabIndex = 4;
            MultiInputTypeCombo.SelectedIndexChanged += MultiInputTypeCombo_SelectedIndexChanged;
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Location = new System.Drawing.Point(4, 5);
            label3.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            label3.Name = "label3";
            label3.Size = new System.Drawing.Size(38, 15);
            label3.TabIndex = 1;
            label3.Text = "Input:";
            // 
            // MultiInputTextBox
            // 
            MultiInputTextBox.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            MultiInputTextBox.Location = new System.Drawing.Point(0, 29);
            MultiInputTextBox.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            MultiInputTextBox.Multiline = true;
            MultiInputTextBox.Name = "MultiInputTextBox";
            MultiInputTextBox.ScrollBars = System.Windows.Forms.ScrollBars.Both;
            MultiInputTextBox.Size = new System.Drawing.Size(167, 36);
            MultiInputTextBox.TabIndex = 2;
            MultiInputTextBox.TextChanged += MultiInputTextBox_TextChanged;
            // 
            // MultiAlgCombo
            // 
            MultiAlgCombo.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            MultiAlgCombo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            MultiAlgCombo.FormattingEnabled = true;
            MultiAlgCombo.Location = new System.Drawing.Point(203, 2);
            MultiAlgCombo.Name = "MultiAlgCombo";
            MultiAlgCombo.Size = new System.Drawing.Size(109, 23);
            MultiAlgCombo.TabIndex = 9;
            MultiAlgCombo.SelectedIndexChanged += MultiAlgCombo_SelectedIndexChanged;
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Location = new System.Drawing.Point(4, 5);
            label4.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            label4.Name = "label4";
            label4.Size = new System.Drawing.Size(48, 15);
            label4.TabIndex = 3;
            label4.Text = "Output:";
            // 
            // MultiOutputTextBox
            // 
            MultiOutputTextBox.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            MultiOutputTextBox.Location = new System.Drawing.Point(4, 29);
            MultiOutputTextBox.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            MultiOutputTextBox.Multiline = true;
            MultiOutputTextBox.Name = "MultiOutputTextBox";
            MultiOutputTextBox.ScrollBars = System.Windows.Forms.ScrollBars.Both;
            MultiOutputTextBox.Size = new System.Drawing.Size(308, 36);
            MultiOutputTextBox.TabIndex = 5;
            MultiOutputTextBox.WordWrap = false;
            // 
            // LowercaseCollisionsCheckBox
            // 
            LowercaseCollisionsCheckBox.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            LowercaseCollisionsCheckBox.AutoSize = true;
            LowercaseCollisionsCheckBox.Location = new System.Drawing.Point(282, 4);
            LowercaseCollisionsCheckBox.Name = "LowercaseCollisionsCheckBox";
            LowercaseCollisionsCheckBox.Size = new System.Drawing.Size(218, 19);
            LowercaseCollisionsCheckBox.TabIndex = 2;
            LowercaseCollisionsCheckBox.Text = "Lowercase Collisions (global setting)";
            LowercaseCollisionsCheckBox.UseVisualStyleBackColor = true;
            LowercaseCollisionsCheckBox.CheckedChanged += LowercaseCollisionsCheckBox_CheckedChanged;
            // 
            // HashLookupForm
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(506, 99);
            Controls.Add(LowercaseCollisionsCheckBox);
            Controls.Add(MainTabControl);
            Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
            Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            Name = "HashLookupForm";
            Text = "Hash Lookup - CodeX by dexyfex";
            MainTabControl.ResumeLayout(false);
            SingleTabPage.ResumeLayout(false);
            SingleTabPage.PerformLayout();
            MultiTabPage.ResumeLayout(false);
            splitContainer1.Panel1.ResumeLayout(false);
            splitContainer1.Panel1.PerformLayout();
            splitContainer1.Panel2.ResumeLayout(false);
            splitContainer1.Panel2.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)splitContainer1).EndInit();
            splitContainer1.ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.TabControl MainTabControl;
        private System.Windows.Forms.TabPage SingleTabPage;
        private System.Windows.Forms.TextBox InputTextBox;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.TextBox OutputTextBox;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.TabPage MultiTabPage;
        private System.Windows.Forms.SplitContainer splitContainer1;
        private System.Windows.Forms.ComboBox MultiInputTypeCombo;
        private System.Windows.Forms.Label label3;
        private CodeX.Forms.Controls.TextBoxFix MultiInputTextBox;
        private System.Windows.Forms.Label label4;
        private CodeX.Forms.Controls.TextBoxFix MultiOutputTextBox;
        private System.Windows.Forms.ComboBox InputTypeCombo;
        private System.Windows.Forms.ComboBox SingleAlgCombo;
        private System.Windows.Forms.ComboBox MultiAlgCombo;
        private System.Windows.Forms.CheckBox LowercaseCollisionsCheckBox;
    }
}