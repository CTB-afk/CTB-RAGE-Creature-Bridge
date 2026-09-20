namespace CodeX.Forms
{
    partial class ExportForm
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(ExportForm));
            ButtonExport = new System.Windows.Forms.Button();
            ButtonCancel = new System.Windows.Forms.Button();
            XmlCheckBox = new System.Windows.Forms.CheckBox();
            SelectionLabel = new System.Windows.Forms.Label();
            XmlPathTextBox = new System.Windows.Forms.TextBox();
            XmlBrowseButton = new System.Windows.Forms.Button();
            TexturesBrowseButton = new System.Windows.Forms.Button();
            TexturesPathTextBox = new System.Windows.Forms.TextBox();
            TexturesCheckBox = new System.Windows.Forms.CheckBox();
            StatusLabel = new System.Windows.Forms.Label();
            FolderBrowserDialog = new System.Windows.Forms.FolderBrowserDialog();
            TexturesXmlCheckBox = new System.Windows.Forms.CheckBox();
            SuspendLayout();
            // 
            // ButtonExport
            // 
            ButtonExport.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
            ButtonExport.Location = new System.Drawing.Point(284, 244);
            ButtonExport.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            ButtonExport.Name = "ButtonExport";
            ButtonExport.Size = new System.Drawing.Size(88, 27);
            ButtonExport.TabIndex = 4;
            ButtonExport.Text = "Export";
            ButtonExport.UseVisualStyleBackColor = true;
            ButtonExport.Click += ButtonExport_Click;
            // 
            // ButtonCancel
            // 
            ButtonCancel.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
            ButtonCancel.Location = new System.Drawing.Point(407, 244);
            ButtonCancel.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            ButtonCancel.Name = "ButtonCancel";
            ButtonCancel.Size = new System.Drawing.Size(88, 27);
            ButtonCancel.TabIndex = 3;
            ButtonCancel.Text = "Cancel";
            ButtonCancel.UseVisualStyleBackColor = true;
            ButtonCancel.Click += ButtonCancel_Click;
            // 
            // XmlCheckBox
            // 
            XmlCheckBox.AutoSize = true;
            XmlCheckBox.Checked = true;
            XmlCheckBox.CheckState = System.Windows.Forms.CheckState.Checked;
            XmlCheckBox.Location = new System.Drawing.Point(20, 36);
            XmlCheckBox.Name = "XmlCheckBox";
            XmlCheckBox.Size = new System.Drawing.Size(98, 19);
            XmlCheckBox.TabIndex = 5;
            XmlCheckBox.Text = "Export: (XML)";
            XmlCheckBox.UseVisualStyleBackColor = true;
            XmlCheckBox.CheckedChanged += XmlCheckBox_CheckedChanged;
            // 
            // SelectionLabel
            // 
            SelectionLabel.AutoSize = true;
            SelectionLabel.Location = new System.Drawing.Point(12, 9);
            SelectionLabel.Name = "SelectionLabel";
            SelectionLabel.Size = new System.Drawing.Size(96, 15);
            SelectionLabel.TabIndex = 6;
            SelectionLabel.Text = "Selection: (none)";
            // 
            // XmlPathTextBox
            // 
            XmlPathTextBox.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            XmlPathTextBox.Location = new System.Drawing.Point(40, 60);
            XmlPathTextBox.Name = "XmlPathTextBox";
            XmlPathTextBox.Size = new System.Drawing.Size(400, 23);
            XmlPathTextBox.TabIndex = 7;
            // 
            // XmlBrowseButton
            // 
            XmlBrowseButton.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            XmlBrowseButton.Location = new System.Drawing.Point(446, 60);
            XmlBrowseButton.Name = "XmlBrowseButton";
            XmlBrowseButton.Size = new System.Drawing.Size(30, 23);
            XmlBrowseButton.TabIndex = 8;
            XmlBrowseButton.Text = "...";
            XmlBrowseButton.UseVisualStyleBackColor = true;
            XmlBrowseButton.Click += XmlBrowseButton_Click;
            // 
            // TexturesBrowseButton
            // 
            TexturesBrowseButton.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            TexturesBrowseButton.Location = new System.Drawing.Point(446, 121);
            TexturesBrowseButton.Name = "TexturesBrowseButton";
            TexturesBrowseButton.Size = new System.Drawing.Size(30, 23);
            TexturesBrowseButton.TabIndex = 11;
            TexturesBrowseButton.Text = "...";
            TexturesBrowseButton.UseVisualStyleBackColor = true;
            TexturesBrowseButton.Click += TexturesBrowseButton_Click;
            // 
            // TexturesPathTextBox
            // 
            TexturesPathTextBox.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            TexturesPathTextBox.Location = new System.Drawing.Point(40, 121);
            TexturesPathTextBox.Name = "TexturesPathTextBox";
            TexturesPathTextBox.Size = new System.Drawing.Size(400, 23);
            TexturesPathTextBox.TabIndex = 10;
            // 
            // TexturesCheckBox
            // 
            TexturesCheckBox.AutoSize = true;
            TexturesCheckBox.Checked = true;
            TexturesCheckBox.CheckState = System.Windows.Forms.CheckState.Checked;
            TexturesCheckBox.Location = new System.Drawing.Point(20, 97);
            TexturesCheckBox.Name = "TexturesCheckBox";
            TexturesCheckBox.Size = new System.Drawing.Size(215, 19);
            TexturesCheckBox.TabIndex = 9;
            TexturesCheckBox.Text = "Export required textures as .dds files";
            TexturesCheckBox.UseVisualStyleBackColor = true;
            TexturesCheckBox.CheckedChanged += TexturesCheckBox_CheckedChanged;
            // 
            // StatusLabel
            // 
            StatusLabel.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            StatusLabel.Location = new System.Drawing.Point(12, 160);
            StatusLabel.Name = "StatusLabel";
            StatusLabel.Size = new System.Drawing.Size(484, 81);
            StatusLabel.TabIndex = 12;
            StatusLabel.Text = "Ready";
            // 
            // TexturesXmlCheckBox
            // 
            TexturesXmlCheckBox.AutoSize = true;
            TexturesXmlCheckBox.Checked = true;
            TexturesXmlCheckBox.CheckState = System.Windows.Forms.CheckState.Checked;
            TexturesXmlCheckBox.Location = new System.Drawing.Point(261, 97);
            TexturesXmlCheckBox.Name = "TexturesXmlCheckBox";
            TexturesXmlCheckBox.Size = new System.Drawing.Size(131, 19);
            TexturesXmlCheckBox.TabIndex = 13;
            TexturesXmlCheckBox.Text = "XML and subfolders";
            TexturesXmlCheckBox.UseVisualStyleBackColor = true;
            // 
            // ExportForm
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(508, 283);
            Controls.Add(TexturesXmlCheckBox);
            Controls.Add(StatusLabel);
            Controls.Add(TexturesBrowseButton);
            Controls.Add(TexturesPathTextBox);
            Controls.Add(TexturesCheckBox);
            Controls.Add(XmlBrowseButton);
            Controls.Add(XmlPathTextBox);
            Controls.Add(SelectionLabel);
            Controls.Add(XmlCheckBox);
            Controls.Add(ButtonExport);
            Controls.Add(ButtonCancel);
            Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
            Name = "ExportForm";
            Text = "Export Selection - CodeX by dexyfex";
            FormClosing += ExportForm_FormClosing;
            Load += ExportForm_Load;
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Button ButtonExport;
        private System.Windows.Forms.Button ButtonCancel;
        private System.Windows.Forms.CheckBox XmlCheckBox;
        private System.Windows.Forms.Label SelectionLabel;
        private System.Windows.Forms.TextBox XmlPathTextBox;
        private System.Windows.Forms.Button XmlBrowseButton;
        private System.Windows.Forms.Button TexturesBrowseButton;
        private System.Windows.Forms.TextBox TexturesPathTextBox;
        private System.Windows.Forms.CheckBox TexturesCheckBox;
        private System.Windows.Forms.Label StatusLabel;
        private System.Windows.Forms.FolderBrowserDialog FolderBrowserDialog;
        private System.Windows.Forms.CheckBox TexturesXmlCheckBox;
    }
}