namespace CodeX.Forms.Docking
{
    partial class DockPanel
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

        #region Component Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(DockPanel));
            TitleLabel = new System.Windows.Forms.Label();
            ContentPanel = new System.Windows.Forms.Panel();
            CloseButton = new System.Windows.Forms.Button();
            TitlePanel = new System.Windows.Forms.Panel();
            TitlePanel.SuspendLayout();
            SuspendLayout();
            // 
            // TitleLabel
            // 
            TitleLabel.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            TitleLabel.AutoEllipsis = true;
            TitleLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point);
            TitleLabel.Location = new System.Drawing.Point(0, 0);
            TitleLabel.Name = "TitleLabel";
            TitleLabel.Size = new System.Drawing.Size(224, 20);
            TitleLabel.TabIndex = 0;
            TitleLabel.Text = "DockPanel";
            // 
            // ContentPanel
            // 
            ContentPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            ContentPanel.Location = new System.Drawing.Point(0, 20);
            ContentPanel.Name = "ContentPanel";
            ContentPanel.Size = new System.Drawing.Size(250, 230);
            ContentPanel.TabIndex = 1;
            // 
            // CloseButton
            // 
            CloseButton.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            CloseButton.FlatAppearance.BorderSize = 0;
            CloseButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            CloseButton.Image = (System.Drawing.Image)resources.GetObject("CloseButton.Image");
            CloseButton.Location = new System.Drawing.Point(231, 1);
            CloseButton.Name = "CloseButton";
            CloseButton.Size = new System.Drawing.Size(18, 18);
            CloseButton.TabIndex = 0;
            CloseButton.UseVisualStyleBackColor = true;
            CloseButton.Click += CloseButton_Click;
            // 
            // TitlePanel
            // 
            TitlePanel.Controls.Add(CloseButton);
            TitlePanel.Controls.Add(TitleLabel);
            TitlePanel.Dock = System.Windows.Forms.DockStyle.Top;
            TitlePanel.Location = new System.Drawing.Point(0, 0);
            TitlePanel.Name = "TitlePanel";
            TitlePanel.Size = new System.Drawing.Size(250, 20);
            TitlePanel.TabIndex = 2;
            // 
            // DockPanel
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            Controls.Add(ContentPanel);
            Controls.Add(TitlePanel);
            Name = "DockPanel";
            Size = new System.Drawing.Size(250, 250);
            TitlePanel.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion
        private System.Windows.Forms.Panel ContentPanel;
        private System.Windows.Forms.Button CloseButton;
        private System.Windows.Forms.Label TitleLabel;
        private System.Windows.Forms.Panel TitlePanel;
    }
}
