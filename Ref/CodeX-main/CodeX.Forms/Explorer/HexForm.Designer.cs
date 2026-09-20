namespace CodeX.Forms.Explorer
{
    partial class HexForm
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(HexForm));
            this.label1 = new System.Windows.Forms.Label();
            this.LineSizeDropDown = new System.Windows.Forms.ComboBox();
            this.HexTextBox = new CodeX.Forms.Controls.TextBoxFix();
            this.MainTabControl = new System.Windows.Forms.TabControl();
            this.HexTabPage = new System.Windows.Forms.TabPage();
            this.DetailsTabPage = new System.Windows.Forms.TabPage();
            this.DetailsPropertyGrid = new System.Windows.Forms.PropertyGrid();
            this.MainStatusStrip = new System.Windows.Forms.StatusStrip();
            this.StatusLabel = new System.Windows.Forms.ToolStripStatusLabel();
            this.MainTabControl.SuspendLayout();
            this.HexTabPage.SuspendLayout();
            this.DetailsTabPage.SuspendLayout();
            this.MainStatusStrip.SuspendLayout();
            this.SuspendLayout();
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(9, 6);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(51, 13);
            this.label1.TabIndex = 105;
            this.label1.Text = "Line size:";
            // 
            // LineSizeDropDown
            // 
            this.LineSizeDropDown.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.LineSizeDropDown.FormattingEnabled = true;
            this.LineSizeDropDown.Items.AddRange(new object[] {
            "8",
            "16",
            "32",
            "Text"});
            this.LineSizeDropDown.Location = new System.Drawing.Point(66, 3);
            this.LineSizeDropDown.Name = "LineSizeDropDown";
            this.LineSizeDropDown.Size = new System.Drawing.Size(49, 21);
            this.LineSizeDropDown.TabIndex = 104;
            this.LineSizeDropDown.SelectedIndexChanged += new System.EventHandler(this.LineSizeDropDown_SelectedIndexChanged);
            // 
            // HexTextBox
            // 
            this.HexTextBox.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.HexTextBox.Font = new System.Drawing.Font("Courier New", 8.25F);
            this.HexTextBox.HideSelection = false;
            this.HexTextBox.Location = new System.Drawing.Point(0, 26);
            this.HexTextBox.Multiline = true;
            this.HexTextBox.Name = "HexTextBox";
            this.HexTextBox.ScrollBars = System.Windows.Forms.ScrollBars.Both;
            this.HexTextBox.Size = new System.Drawing.Size(807, 486);
            this.HexTextBox.TabIndex = 106;
            this.HexTextBox.WordWrap = false;
            // 
            // MainTabControl
            // 
            this.MainTabControl.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.MainTabControl.Controls.Add(this.HexTabPage);
            this.MainTabControl.Controls.Add(this.DetailsTabPage);
            this.MainTabControl.Location = new System.Drawing.Point(3, 1);
            this.MainTabControl.Name = "MainTabControl";
            this.MainTabControl.SelectedIndex = 0;
            this.MainTabControl.Size = new System.Drawing.Size(815, 538);
            this.MainTabControl.TabIndex = 107;
            // 
            // HexTabPage
            // 
            this.HexTabPage.Controls.Add(this.label1);
            this.HexTabPage.Controls.Add(this.LineSizeDropDown);
            this.HexTabPage.Controls.Add(this.HexTextBox);
            this.HexTabPage.Location = new System.Drawing.Point(4, 22);
            this.HexTabPage.Margin = new System.Windows.Forms.Padding(0);
            this.HexTabPage.Name = "HexTabPage";
            this.HexTabPage.Size = new System.Drawing.Size(807, 512);
            this.HexTabPage.TabIndex = 0;
            this.HexTabPage.Text = "Hex";
            this.HexTabPage.UseVisualStyleBackColor = true;
            // 
            // DetailsTabPage
            // 
            this.DetailsTabPage.Controls.Add(this.DetailsPropertyGrid);
            this.DetailsTabPage.Location = new System.Drawing.Point(4, 22);
            this.DetailsTabPage.Margin = new System.Windows.Forms.Padding(0);
            this.DetailsTabPage.Name = "DetailsTabPage";
            this.DetailsTabPage.Size = new System.Drawing.Size(776, 535);
            this.DetailsTabPage.TabIndex = 1;
            this.DetailsTabPage.Text = "Details";
            this.DetailsTabPage.UseVisualStyleBackColor = true;
            // 
            // DetailsPropertyGrid
            // 
            this.DetailsPropertyGrid.Dock = System.Windows.Forms.DockStyle.Fill;
            this.DetailsPropertyGrid.HelpVisible = false;
            this.DetailsPropertyGrid.Location = new System.Drawing.Point(0, 0);
            this.DetailsPropertyGrid.Name = "DetailsPropertyGrid";
            this.DetailsPropertyGrid.Size = new System.Drawing.Size(776, 535);
            this.DetailsPropertyGrid.TabIndex = 0;
            // 
            // MainStatusStrip
            // 
            this.MainStatusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.StatusLabel});
            this.MainStatusStrip.Location = new System.Drawing.Point(0, 539);
            this.MainStatusStrip.Name = "MainStatusStrip";
            this.MainStatusStrip.Size = new System.Drawing.Size(819, 22);
            this.MainStatusStrip.TabIndex = 108;
            this.MainStatusStrip.Text = "Main Status Strip";
            // 
            // StatusLabel
            // 
            this.StatusLabel.Name = "StatusLabel";
            this.StatusLabel.Size = new System.Drawing.Size(804, 17);
            this.StatusLabel.Spring = true;
            this.StatusLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // HexForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(819, 561);
            this.Controls.Add(this.MainStatusStrip);
            this.Controls.Add(this.MainTabControl);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Name = "HexForm";
            this.SizeGripStyle = System.Windows.Forms.SizeGripStyle.Show;
            this.Text = "HexForm";
            this.MainTabControl.ResumeLayout(false);
            this.HexTabPage.ResumeLayout(false);
            this.HexTabPage.PerformLayout();
            this.DetailsTabPage.ResumeLayout(false);
            this.MainStatusStrip.ResumeLayout(false);
            this.MainStatusStrip.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.ComboBox LineSizeDropDown;
        private CodeX.Forms.Controls.TextBoxFix HexTextBox;
        private System.Windows.Forms.TabControl MainTabControl;
        private System.Windows.Forms.TabPage HexTabPage;
        private System.Windows.Forms.TabPage DetailsTabPage;
        private System.Windows.Forms.PropertyGrid DetailsPropertyGrid;
        private System.Windows.Forms.StatusStrip MainStatusStrip;
        private System.Windows.Forms.ToolStripStatusLabel StatusLabel;
    }
}