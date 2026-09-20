namespace CodeX.Forms.Explorer
{
    partial class InfoForm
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(InfoForm));
            InfoPropertyGrid = new System.Windows.Forms.PropertyGrid();
            SuspendLayout();
            // 
            // InfoPropertyGrid
            // 
            InfoPropertyGrid.Dock = System.Windows.Forms.DockStyle.Fill;
            InfoPropertyGrid.HelpVisible = false;
            InfoPropertyGrid.Location = new System.Drawing.Point(0, 0);
            InfoPropertyGrid.Name = "InfoPropertyGrid";
            InfoPropertyGrid.Size = new System.Drawing.Size(955, 647);
            InfoPropertyGrid.TabIndex = 0;
            // 
            // InfoForm
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(955, 647);
            Controls.Add(InfoPropertyGrid);
            Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
            Name = "InfoForm";
            Text = "InfoForm";
            ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.PropertyGrid InfoPropertyGrid;
    }
}