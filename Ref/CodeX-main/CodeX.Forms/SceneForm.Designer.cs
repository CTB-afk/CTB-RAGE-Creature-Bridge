namespace CodeX.Forms
{
    partial class SceneForm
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
            components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(SceneForm));
            ScenePanel = new System.Windows.Forms.Panel();
            ConsolePanel = new Panels.ConsolePanel();
            StatusStrip = new System.Windows.Forms.StatusStrip();
            StatusLabel = new System.Windows.Forms.ToolStripStatusLabel();
            MousedLabel = new System.Windows.Forms.ToolStripStatusLabel();
            StatsLabel = new System.Windows.Forms.ToolStripStatusLabel();
            StatsUpdateTimer = new System.Windows.Forms.Timer(components);
            MainContainer = new System.Windows.Forms.ToolStripContainer();
            ScenePanel.SuspendLayout();
            StatusStrip.SuspendLayout();
            MainContainer.ContentPanel.SuspendLayout();
            MainContainer.SuspendLayout();
            SuspendLayout();
            // 
            // ScenePanel
            // 
            ScenePanel.BackColor = System.Drawing.SystemColors.AppWorkspace;
            ScenePanel.Controls.Add(ConsolePanel);
            ScenePanel.Dock = System.Windows.Forms.DockStyle.Fill;
            ScenePanel.Location = new System.Drawing.Point(0, 0);
            ScenePanel.Name = "ScenePanel";
            ScenePanel.Size = new System.Drawing.Size(1008, 682);
            ScenePanel.TabIndex = 0;
            ScenePanel.ClientSizeChanged += ScenePanel_ClientSizeChanged;
            ScenePanel.MouseDown += ScenePanel_MouseDown;
            ScenePanel.MouseMove += ScenePanel_MouseMove;
            ScenePanel.MouseUp += ScenePanel_MouseUp;
            // 
            // ConsolePanel
            // 
            ConsolePanel.BackColor = System.Drawing.SystemColors.ControlDark;
            ConsolePanel.Dock = System.Windows.Forms.DockStyle.Top;
            ConsolePanel.Location = new System.Drawing.Point(0, 0);
            ConsolePanel.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            ConsolePanel.Name = "ConsolePanel";
            ConsolePanel.Size = new System.Drawing.Size(1008, 208);
            ConsolePanel.TabIndex = 0;
            ConsolePanel.Visible = false;
            // 
            // StatusStrip
            // 
            StatusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { StatusLabel, MousedLabel, StatsLabel });
            StatusStrip.Location = new System.Drawing.Point(0, 707);
            StatusStrip.Name = "StatusStrip";
            StatusStrip.Size = new System.Drawing.Size(1008, 22);
            StatusStrip.TabIndex = 1;
            StatusStrip.Text = "StatusStrip";
            // 
            // StatusLabel
            // 
            StatusLabel.BackColor = System.Drawing.SystemColors.Control;
            StatusLabel.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
            StatusLabel.Name = "StatusLabel";
            StatusLabel.Size = new System.Drawing.Size(940, 17);
            StatusLabel.Spring = true;
            StatusLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // MousedLabel
            // 
            MousedLabel.BackColor = System.Drawing.SystemColors.Control;
            MousedLabel.Name = "MousedLabel";
            MousedLabel.Size = new System.Drawing.Size(16, 17);
            MousedLabel.Text = "   ";
            // 
            // StatsLabel
            // 
            StatsLabel.BackColor = System.Drawing.SystemColors.Control;
            StatsLabel.DoubleClickEnabled = true;
            StatsLabel.Name = "StatsLabel";
            StatsLabel.Size = new System.Drawing.Size(37, 17);
            StatsLabel.Text = "Fps: 0";
            StatsLabel.DoubleClick += StatsLabel_DoubleClick;
            // 
            // StatsUpdateTimer
            // 
            StatsUpdateTimer.Enabled = true;
            StatsUpdateTimer.Interval = 500;
            StatsUpdateTimer.Tick += StatsUpdateTimer_Tick;
            // 
            // MainContainer
            // 
            // 
            // MainContainer.ContentPanel
            // 
            MainContainer.ContentPanel.Controls.Add(ScenePanel);
            MainContainer.ContentPanel.Size = new System.Drawing.Size(1008, 682);
            MainContainer.Dock = System.Windows.Forms.DockStyle.Fill;
            MainContainer.Location = new System.Drawing.Point(0, 0);
            MainContainer.Margin = new System.Windows.Forms.Padding(0);
            MainContainer.Name = "MainContainer";
            MainContainer.Size = new System.Drawing.Size(1008, 707);
            MainContainer.TabIndex = 4;
            MainContainer.Text = "MainToolStripContainer";
            // 
            // SceneForm
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            BackColor = System.Drawing.SystemColors.AppWorkspace;
            ClientSize = new System.Drawing.Size(1008, 729);
            Controls.Add(MainContainer);
            Controls.Add(StatusStrip);
            Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
            KeyPreview = true;
            MinimumSize = new System.Drawing.Size(800, 600);
            Name = "SceneForm";
            Text = "SceneForm";
            Deactivate += SceneForm_Deactivate;
            FormClosing += SceneForm_FormClosing;
            Load += SceneForm_Load;
            ResizeBegin += SceneForm_ResizeBegin;
            ResizeEnd += SceneForm_ResizeEnd;
            KeyDown += SceneForm_KeyDown;
            KeyPress += SceneForm_KeyPress;
            KeyUp += SceneForm_KeyUp;
            ScenePanel.ResumeLayout(false);
            StatusStrip.ResumeLayout(false);
            StatusStrip.PerformLayout();
            MainContainer.ContentPanel.ResumeLayout(false);
            MainContainer.ResumeLayout(false);
            MainContainer.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion
        private System.Windows.Forms.StatusStrip StatusStrip;
        private System.Windows.Forms.ToolStripStatusLabel StatusLabel;
        private System.Windows.Forms.ToolStripStatusLabel MousedLabel;
        private System.Windows.Forms.ToolStripStatusLabel StatsLabel;
        private System.Windows.Forms.Timer StatsUpdateTimer;
        private Panels.ConsolePanel ConsolePanel;
        public System.Windows.Forms.Panel ScenePanel;
        private System.Windows.Forms.ToolStripContainer MainContainer;
    }
}