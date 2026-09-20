namespace CodeX.Forms.Explorer.Tools
{
    partial class BinarySearchForm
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(BinarySearchForm));
            this.FolderBrowserDialog = new System.Windows.Forms.FolderBrowserDialog();
            this.SaveFileDialog = new System.Windows.Forms.SaveFileDialog();
            this.MainStatusStrip = new System.Windows.Forms.StatusStrip();
            this.StatusLabel = new System.Windows.Forms.ToolStripStatusLabel();
            this.MainSplitContainer = new System.Windows.Forms.SplitContainer();
            this.SearchOnlyTextBox = new System.Windows.Forms.TextBox();
            this.SearchOnlyCheckBox = new System.Windows.Forms.CheckBox();
            this.SearchSaveResultsButton = new System.Windows.Forms.Button();
            this.SearchIgnoreTextBox = new System.Windows.Forms.TextBox();
            this.SearchIgnoreCheckBox = new System.Windows.Forms.CheckBox();
            this.SearchBothDirectionsCheckBox = new System.Windows.Forms.CheckBox();
            this.SearchCaseSensitiveCheckBox = new System.Windows.Forms.CheckBox();
            this.SearchHexRadioButton = new System.Windows.Forms.RadioButton();
            this.SearchTextRadioButton = new System.Windows.Forms.RadioButton();
            this.SearchResultsListView = new System.Windows.Forms.ListView();
            this.columnHeader1 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnHeader2 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.SearchAbortButton = new System.Windows.Forms.Button();
            this.SearchButton = new System.Windows.Forms.Button();
            this.label3 = new System.Windows.Forms.Label();
            this.SearchTextBox = new System.Windows.Forms.TextBox();
            this.FileInfoLabel = new System.Windows.Forms.Label();
            this.ShowLargeFileContentsCheckBox = new System.Windows.Forms.CheckBox();
            this.DataHexLineCombo = new System.Windows.Forms.ComboBox();
            this.DataTextRadio = new System.Windows.Forms.RadioButton();
            this.DataHexRadio = new System.Windows.Forms.RadioButton();
            this.DataTextBox = new System.Windows.Forms.TextBox();
            this.MainStatusStrip.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.MainSplitContainer)).BeginInit();
            this.MainSplitContainer.Panel1.SuspendLayout();
            this.MainSplitContainer.Panel2.SuspendLayout();
            this.MainSplitContainer.SuspendLayout();
            this.SuspendLayout();
            // 
            // SaveFileDialog
            // 
            this.SaveFileDialog.AddExtension = false;
            // 
            // MainStatusStrip
            // 
            this.MainStatusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.StatusLabel});
            this.MainStatusStrip.Location = new System.Drawing.Point(0, 526);
            this.MainStatusStrip.Name = "MainStatusStrip";
            this.MainStatusStrip.Size = new System.Drawing.Size(824, 22);
            this.MainStatusStrip.TabIndex = 0;
            this.MainStatusStrip.Text = "MainStatusStrip";
            // 
            // StatusLabel
            // 
            this.StatusLabel.Name = "StatusLabel";
            this.StatusLabel.Size = new System.Drawing.Size(809, 17);
            this.StatusLabel.Spring = true;
            this.StatusLabel.Text = "Initialising...";
            this.StatusLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // MainSplitContainer
            // 
            this.MainSplitContainer.Dock = System.Windows.Forms.DockStyle.Fill;
            this.MainSplitContainer.Location = new System.Drawing.Point(0, 0);
            this.MainSplitContainer.Name = "MainSplitContainer";
            // 
            // MainSplitContainer.Panel1
            // 
            this.MainSplitContainer.Panel1.Controls.Add(this.SearchOnlyTextBox);
            this.MainSplitContainer.Panel1.Controls.Add(this.SearchOnlyCheckBox);
            this.MainSplitContainer.Panel1.Controls.Add(this.SearchSaveResultsButton);
            this.MainSplitContainer.Panel1.Controls.Add(this.SearchIgnoreTextBox);
            this.MainSplitContainer.Panel1.Controls.Add(this.SearchIgnoreCheckBox);
            this.MainSplitContainer.Panel1.Controls.Add(this.SearchBothDirectionsCheckBox);
            this.MainSplitContainer.Panel1.Controls.Add(this.SearchCaseSensitiveCheckBox);
            this.MainSplitContainer.Panel1.Controls.Add(this.SearchHexRadioButton);
            this.MainSplitContainer.Panel1.Controls.Add(this.SearchTextRadioButton);
            this.MainSplitContainer.Panel1.Controls.Add(this.SearchResultsListView);
            this.MainSplitContainer.Panel1.Controls.Add(this.SearchAbortButton);
            this.MainSplitContainer.Panel1.Controls.Add(this.SearchButton);
            this.MainSplitContainer.Panel1.Controls.Add(this.label3);
            this.MainSplitContainer.Panel1.Controls.Add(this.SearchTextBox);
            // 
            // MainSplitContainer.Panel2
            // 
            this.MainSplitContainer.Panel2.Controls.Add(this.FileInfoLabel);
            this.MainSplitContainer.Panel2.Controls.Add(this.ShowLargeFileContentsCheckBox);
            this.MainSplitContainer.Panel2.Controls.Add(this.DataHexLineCombo);
            this.MainSplitContainer.Panel2.Controls.Add(this.DataTextRadio);
            this.MainSplitContainer.Panel2.Controls.Add(this.DataHexRadio);
            this.MainSplitContainer.Panel2.Controls.Add(this.DataTextBox);
            this.MainSplitContainer.Size = new System.Drawing.Size(824, 526);
            this.MainSplitContainer.SplitterDistance = 274;
            this.MainSplitContainer.TabIndex = 1;
            // 
            // SearchOnlyTextBox
            // 
            this.SearchOnlyTextBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.SearchOnlyTextBox.Enabled = false;
            this.SearchOnlyTextBox.Location = new System.Drawing.Point(65, 95);
            this.SearchOnlyTextBox.Name = "SearchOnlyTextBox";
            this.SearchOnlyTextBox.Size = new System.Drawing.Size(206, 20);
            this.SearchOnlyTextBox.TabIndex = 80;
            this.SearchOnlyTextBox.Text = ".txt, .xml";
            // 
            // SearchOnlyCheckBox
            // 
            this.SearchOnlyCheckBox.AutoSize = true;
            this.SearchOnlyCheckBox.Location = new System.Drawing.Point(7, 97);
            this.SearchOnlyCheckBox.Name = "SearchOnlyCheckBox";
            this.SearchOnlyCheckBox.Size = new System.Drawing.Size(50, 17);
            this.SearchOnlyCheckBox.TabIndex = 79;
            this.SearchOnlyCheckBox.Text = "Only:";
            this.SearchOnlyCheckBox.UseVisualStyleBackColor = true;
            this.SearchOnlyCheckBox.CheckedChanged += new System.EventHandler(this.SearchOnlyCheckBox_CheckedChanged);
            // 
            // SearchSaveResultsButton
            // 
            this.SearchSaveResultsButton.Enabled = false;
            this.SearchSaveResultsButton.Location = new System.Drawing.Point(175, 121);
            this.SearchSaveResultsButton.Name = "SearchSaveResultsButton";
            this.SearchSaveResultsButton.Size = new System.Drawing.Size(86, 22);
            this.SearchSaveResultsButton.TabIndex = 76;
            this.SearchSaveResultsButton.Text = "Save results...";
            this.SearchSaveResultsButton.UseVisualStyleBackColor = true;
            this.SearchSaveResultsButton.Click += new System.EventHandler(this.SearchSaveResultsButton_Click);
            // 
            // SearchIgnoreTextBox
            // 
            this.SearchIgnoreTextBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.SearchIgnoreTextBox.Enabled = false;
            this.SearchIgnoreTextBox.Location = new System.Drawing.Point(65, 71);
            this.SearchIgnoreTextBox.Name = "SearchIgnoreTextBox";
            this.SearchIgnoreTextBox.Size = new System.Drawing.Size(206, 20);
            this.SearchIgnoreTextBox.TabIndex = 73;
            this.SearchIgnoreTextBox.Text = ".dat";
            // 
            // SearchIgnoreCheckBox
            // 
            this.SearchIgnoreCheckBox.AutoSize = true;
            this.SearchIgnoreCheckBox.Location = new System.Drawing.Point(7, 73);
            this.SearchIgnoreCheckBox.Name = "SearchIgnoreCheckBox";
            this.SearchIgnoreCheckBox.Size = new System.Drawing.Size(59, 17);
            this.SearchIgnoreCheckBox.TabIndex = 72;
            this.SearchIgnoreCheckBox.Text = "Ignore:";
            this.SearchIgnoreCheckBox.UseVisualStyleBackColor = true;
            this.SearchIgnoreCheckBox.CheckedChanged += new System.EventHandler(this.SearchIgnoreCheckBox_CheckedChanged);
            // 
            // SearchBothDirectionsCheckBox
            // 
            this.SearchBothDirectionsCheckBox.AutoSize = true;
            this.SearchBothDirectionsCheckBox.Location = new System.Drawing.Point(119, 49);
            this.SearchBothDirectionsCheckBox.Name = "SearchBothDirectionsCheckBox";
            this.SearchBothDirectionsCheckBox.Size = new System.Drawing.Size(96, 17);
            this.SearchBothDirectionsCheckBox.TabIndex = 71;
            this.SearchBothDirectionsCheckBox.Text = "Both directions";
            this.SearchBothDirectionsCheckBox.UseVisualStyleBackColor = true;
            // 
            // SearchCaseSensitiveCheckBox
            // 
            this.SearchCaseSensitiveCheckBox.AutoSize = true;
            this.SearchCaseSensitiveCheckBox.Location = new System.Drawing.Point(7, 49);
            this.SearchCaseSensitiveCheckBox.Name = "SearchCaseSensitiveCheckBox";
            this.SearchCaseSensitiveCheckBox.Size = new System.Drawing.Size(94, 17);
            this.SearchCaseSensitiveCheckBox.TabIndex = 70;
            this.SearchCaseSensitiveCheckBox.Text = "Case-sensitive";
            this.SearchCaseSensitiveCheckBox.UseVisualStyleBackColor = true;
            // 
            // SearchHexRadioButton
            // 
            this.SearchHexRadioButton.AutoSize = true;
            this.SearchHexRadioButton.Location = new System.Drawing.Point(172, 4);
            this.SearchHexRadioButton.Name = "SearchHexRadioButton";
            this.SearchHexRadioButton.Size = new System.Drawing.Size(44, 17);
            this.SearchHexRadioButton.TabIndex = 69;
            this.SearchHexRadioButton.Text = "Hex";
            this.SearchHexRadioButton.UseVisualStyleBackColor = true;
            // 
            // SearchTextRadioButton
            // 
            this.SearchTextRadioButton.AutoSize = true;
            this.SearchTextRadioButton.Checked = true;
            this.SearchTextRadioButton.Location = new System.Drawing.Point(120, 4);
            this.SearchTextRadioButton.Name = "SearchTextRadioButton";
            this.SearchTextRadioButton.Size = new System.Drawing.Size(46, 17);
            this.SearchTextRadioButton.TabIndex = 68;
            this.SearchTextRadioButton.TabStop = true;
            this.SearchTextRadioButton.Text = "Text";
            this.SearchTextRadioButton.UseVisualStyleBackColor = true;
            // 
            // SearchResultsListView
            // 
            this.SearchResultsListView.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.SearchResultsListView.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.columnHeader1,
            this.columnHeader2});
            this.SearchResultsListView.FullRowSelect = true;
            this.SearchResultsListView.HideSelection = false;
            this.SearchResultsListView.Location = new System.Drawing.Point(3, 149);
            this.SearchResultsListView.MultiSelect = false;
            this.SearchResultsListView.Name = "SearchResultsListView";
            this.SearchResultsListView.Size = new System.Drawing.Size(268, 374);
            this.SearchResultsListView.TabIndex = 77;
            this.SearchResultsListView.UseCompatibleStateImageBehavior = false;
            this.SearchResultsListView.View = System.Windows.Forms.View.Details;
            this.SearchResultsListView.VirtualMode = true;
            this.SearchResultsListView.ItemActivate += new System.EventHandler(this.SearchResultsListView_ItemActivate);
            this.SearchResultsListView.RetrieveVirtualItem += new System.Windows.Forms.RetrieveVirtualItemEventHandler(this.SearchResultsListView_RetrieveVirtualItem);
            this.SearchResultsListView.SelectedIndexChanged += new System.EventHandler(this.SearchResultsListView_SelectedIndexChanged);
            // 
            // columnHeader1
            // 
            this.columnHeader1.Text = "File";
            this.columnHeader1.Width = 182;
            // 
            // columnHeader2
            // 
            this.columnHeader2.Text = "Offset";
            // 
            // SearchAbortButton
            // 
            this.SearchAbortButton.Location = new System.Drawing.Point(82, 121);
            this.SearchAbortButton.Name = "SearchAbortButton";
            this.SearchAbortButton.Size = new System.Drawing.Size(75, 22);
            this.SearchAbortButton.TabIndex = 75;
            this.SearchAbortButton.Text = "Abort";
            this.SearchAbortButton.UseVisualStyleBackColor = true;
            this.SearchAbortButton.Click += new System.EventHandler(this.SearchAbortButton_Click);
            // 
            // SearchButton
            // 
            this.SearchButton.Location = new System.Drawing.Point(3, 121);
            this.SearchButton.Name = "SearchButton";
            this.SearchButton.Size = new System.Drawing.Size(75, 22);
            this.SearchButton.TabIndex = 74;
            this.SearchButton.Text = "Search";
            this.SearchButton.UseVisualStyleBackColor = true;
            this.SearchButton.Click += new System.EventHandler(this.SearchButton_Click);
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(4, 6);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(113, 13);
            this.label3.TabIndex = 78;
            this.label3.Text = "Search in archives for:";
            // 
            // SearchTextBox
            // 
            this.SearchTextBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.SearchTextBox.Location = new System.Drawing.Point(3, 25);
            this.SearchTextBox.Name = "SearchTextBox";
            this.SearchTextBox.Size = new System.Drawing.Size(268, 20);
            this.SearchTextBox.TabIndex = 67;
            // 
            // FileInfoLabel
            // 
            this.FileInfoLabel.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.FileInfoLabel.AutoEllipsis = true;
            this.FileInfoLabel.Location = new System.Drawing.Point(2, 28);
            this.FileInfoLabel.Name = "FileInfoLabel";
            this.FileInfoLabel.Size = new System.Drawing.Size(541, 16);
            this.FileInfoLabel.TabIndex = 118;
            this.FileInfoLabel.Text = "[Nothing selected]";
            // 
            // ShowLargeFileContentsCheckBox
            // 
            this.ShowLargeFileContentsCheckBox.AutoSize = true;
            this.ShowLargeFileContentsCheckBox.Location = new System.Drawing.Point(397, 5);
            this.ShowLargeFileContentsCheckBox.Name = "ShowLargeFileContentsCheckBox";
            this.ShowLargeFileContentsCheckBox.Size = new System.Drawing.Size(139, 17);
            this.ShowLargeFileContentsCheckBox.TabIndex = 117;
            this.ShowLargeFileContentsCheckBox.Text = "Show large file contents";
            this.ShowLargeFileContentsCheckBox.UseVisualStyleBackColor = true;
            this.ShowLargeFileContentsCheckBox.CheckedChanged += new System.EventHandler(this.ShowLargeFileContentsCheckBox_CheckedChanged);
            // 
            // DataHexLineCombo
            // 
            this.DataHexLineCombo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.DataHexLineCombo.FormattingEnabled = true;
            this.DataHexLineCombo.Items.AddRange(new object[] {
            "8",
            "16",
            "32"});
            this.DataHexLineCombo.Location = new System.Drawing.Point(55, 3);
            this.DataHexLineCombo.Name = "DataHexLineCombo";
            this.DataHexLineCombo.Size = new System.Drawing.Size(49, 21);
            this.DataHexLineCombo.TabIndex = 114;
            this.DataHexLineCombo.SelectedIndexChanged += new System.EventHandler(this.DataHexLineCombo_SelectedIndexChanged);
            // 
            // DataTextRadio
            // 
            this.DataTextRadio.AutoSize = true;
            this.DataTextRadio.Location = new System.Drawing.Point(134, 4);
            this.DataTextRadio.Name = "DataTextRadio";
            this.DataTextRadio.Size = new System.Drawing.Size(46, 17);
            this.DataTextRadio.TabIndex = 115;
            this.DataTextRadio.Text = "Text";
            this.DataTextRadio.UseVisualStyleBackColor = true;
            this.DataTextRadio.CheckedChanged += new System.EventHandler(this.DataTextRadio_CheckedChanged);
            // 
            // DataHexRadio
            // 
            this.DataHexRadio.AutoSize = true;
            this.DataHexRadio.Checked = true;
            this.DataHexRadio.Location = new System.Drawing.Point(5, 4);
            this.DataHexRadio.Name = "DataHexRadio";
            this.DataHexRadio.Size = new System.Drawing.Size(44, 17);
            this.DataHexRadio.TabIndex = 113;
            this.DataHexRadio.TabStop = true;
            this.DataHexRadio.Text = "Hex";
            this.DataHexRadio.UseVisualStyleBackColor = true;
            this.DataHexRadio.CheckedChanged += new System.EventHandler(this.DataHexRadio_CheckedChanged);
            // 
            // DataTextBox
            // 
            this.DataTextBox.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.DataTextBox.Font = new System.Drawing.Font("Courier New", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.DataTextBox.HideSelection = false;
            this.DataTextBox.Location = new System.Drawing.Point(3, 49);
            this.DataTextBox.Multiline = true;
            this.DataTextBox.Name = "DataTextBox";
            this.DataTextBox.ScrollBars = System.Windows.Forms.ScrollBars.Both;
            this.DataTextBox.Size = new System.Drawing.Size(540, 474);
            this.DataTextBox.TabIndex = 116;
            this.DataTextBox.Text = "[Select a search result]";
            this.DataTextBox.WordWrap = false;
            // 
            // BinarySearchForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(824, 548);
            this.Controls.Add(this.MainSplitContainer);
            this.Controls.Add(this.MainStatusStrip);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Name = "BinarySearchForm";
            this.Text = "Binary Search - CodeX by dexyfex";
            this.Load += new System.EventHandler(this.BinarySearchForm_Load);
            this.MainStatusStrip.ResumeLayout(false);
            this.MainStatusStrip.PerformLayout();
            this.MainSplitContainer.Panel1.ResumeLayout(false);
            this.MainSplitContainer.Panel1.PerformLayout();
            this.MainSplitContainer.Panel2.ResumeLayout(false);
            this.MainSplitContainer.Panel2.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.MainSplitContainer)).EndInit();
            this.MainSplitContainer.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.FolderBrowserDialog FolderBrowserDialog;
        private System.Windows.Forms.SaveFileDialog SaveFileDialog;
        private System.Windows.Forms.StatusStrip MainStatusStrip;
        private System.Windows.Forms.ToolStripStatusLabel StatusLabel;
        private System.Windows.Forms.SplitContainer MainSplitContainer;
        private System.Windows.Forms.TextBox SearchOnlyTextBox;
        private System.Windows.Forms.CheckBox SearchOnlyCheckBox;
        private System.Windows.Forms.Button SearchSaveResultsButton;
        private System.Windows.Forms.TextBox SearchIgnoreTextBox;
        private System.Windows.Forms.CheckBox SearchIgnoreCheckBox;
        private System.Windows.Forms.CheckBox SearchBothDirectionsCheckBox;
        private System.Windows.Forms.CheckBox SearchCaseSensitiveCheckBox;
        private System.Windows.Forms.RadioButton SearchHexRadioButton;
        private System.Windows.Forms.RadioButton SearchTextRadioButton;
        private System.Windows.Forms.ListView SearchResultsListView;
        private System.Windows.Forms.ColumnHeader columnHeader1;
        private System.Windows.Forms.ColumnHeader columnHeader2;
        private System.Windows.Forms.Button SearchAbortButton;
        private System.Windows.Forms.Button SearchButton;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.TextBox SearchTextBox;
        private System.Windows.Forms.Label FileInfoLabel;
        private System.Windows.Forms.CheckBox ShowLargeFileContentsCheckBox;
        private System.Windows.Forms.ComboBox DataHexLineCombo;
        private System.Windows.Forms.RadioButton DataTextRadio;
        private System.Windows.Forms.RadioButton DataHexRadio;
        private System.Windows.Forms.TextBox DataTextBox;
    }
}