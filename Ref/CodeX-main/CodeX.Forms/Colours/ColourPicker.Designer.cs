namespace CodeX.Forms.Colours
{
    partial class ColourPicker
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
            components = new System.ComponentModel.Container();
            HRadio = new System.Windows.Forms.RadioButton();
            HTextBox = new System.Windows.Forms.TextBox();
            HLabel = new System.Windows.Forms.Label();
            SLabel = new System.Windows.Forms.Label();
            STextBox = new System.Windows.Forms.TextBox();
            SRadio = new System.Windows.Forms.RadioButton();
            VLabel = new System.Windows.Forms.Label();
            VTextBox = new System.Windows.Forms.TextBox();
            VRadio = new System.Windows.Forms.RadioButton();
            RTextBox = new System.Windows.Forms.TextBox();
            RRadio = new System.Windows.Forms.RadioButton();
            GTextBox = new System.Windows.Forms.TextBox();
            GRadio = new System.Windows.Forms.RadioButton();
            BTextBox = new System.Windows.Forms.TextBox();
            BRadio = new System.Windows.Forms.RadioButton();
            HexTextBox = new System.Windows.Forms.TextBox();
            HexLabel = new System.Windows.Forms.Label();
            ATextBox = new System.Windows.Forms.TextBox();
            ARadio = new System.Windows.Forms.RadioButton();
            NewLabel = new System.Windows.Forms.Label();
            OldLabel = new System.Windows.Forms.Label();
            PaletteLabel = new System.Windows.Forms.Label();
            UpdateTimer = new System.Windows.Forms.Timer(components);
            SuspendLayout();
            // 
            // HRadio
            // 
            HRadio.AutoSize = true;
            HRadio.Checked = true;
            HRadio.Location = new System.Drawing.Point(334, 39);
            HRadio.Name = "HRadio";
            HRadio.Size = new System.Drawing.Size(34, 19);
            HRadio.TabIndex = 0;
            HRadio.TabStop = true;
            HRadio.Text = "H";
            HRadio.UseVisualStyleBackColor = true;
            HRadio.CheckedChanged += HRadio_CheckedChanged;
            // 
            // HTextBox
            // 
            HTextBox.Location = new System.Drawing.Point(372, 38);
            HTextBox.Name = "HTextBox";
            HTextBox.Size = new System.Drawing.Size(35, 23);
            HTextBox.TabIndex = 1;
            HTextBox.Text = "0";
            HTextBox.TextChanged += HTextBox_TextChanged;
            // 
            // HLabel
            // 
            HLabel.AutoSize = true;
            HLabel.Location = new System.Drawing.Point(410, 41);
            HLabel.Name = "HLabel";
            HLabel.Size = new System.Drawing.Size(12, 15);
            HLabel.TabIndex = 2;
            HLabel.Text = "°";
            // 
            // SLabel
            // 
            SLabel.AutoSize = true;
            SLabel.Location = new System.Drawing.Point(410, 70);
            SLabel.Name = "SLabel";
            SLabel.Size = new System.Drawing.Size(17, 15);
            SLabel.TabIndex = 5;
            SLabel.Text = "%";
            // 
            // STextBox
            // 
            STextBox.Location = new System.Drawing.Point(372, 67);
            STextBox.Name = "STextBox";
            STextBox.Size = new System.Drawing.Size(35, 23);
            STextBox.TabIndex = 4;
            STextBox.Text = "0";
            STextBox.TextChanged += STextBox_TextChanged;
            // 
            // SRadio
            // 
            SRadio.AutoSize = true;
            SRadio.Location = new System.Drawing.Point(334, 68);
            SRadio.Name = "SRadio";
            SRadio.Size = new System.Drawing.Size(31, 19);
            SRadio.TabIndex = 3;
            SRadio.Text = "S";
            SRadio.UseVisualStyleBackColor = true;
            SRadio.CheckedChanged += SRadio_CheckedChanged;
            // 
            // VLabel
            // 
            VLabel.AutoSize = true;
            VLabel.Location = new System.Drawing.Point(410, 99);
            VLabel.Name = "VLabel";
            VLabel.Size = new System.Drawing.Size(17, 15);
            VLabel.TabIndex = 8;
            VLabel.Text = "%";
            // 
            // VTextBox
            // 
            VTextBox.Location = new System.Drawing.Point(372, 96);
            VTextBox.Name = "VTextBox";
            VTextBox.Size = new System.Drawing.Size(35, 23);
            VTextBox.TabIndex = 7;
            VTextBox.Text = "0";
            VTextBox.TextChanged += VTextBox_TextChanged;
            // 
            // VRadio
            // 
            VRadio.AutoSize = true;
            VRadio.Location = new System.Drawing.Point(334, 97);
            VRadio.Name = "VRadio";
            VRadio.Size = new System.Drawing.Size(32, 19);
            VRadio.TabIndex = 6;
            VRadio.Text = "B";
            VRadio.UseVisualStyleBackColor = true;
            VRadio.CheckedChanged += VRadio_CheckedChanged;
            // 
            // RTextBox
            // 
            RTextBox.Location = new System.Drawing.Point(372, 129);
            RTextBox.Name = "RTextBox";
            RTextBox.Size = new System.Drawing.Size(35, 23);
            RTextBox.TabIndex = 10;
            RTextBox.Text = "0";
            RTextBox.TextChanged += RTextBox_TextChanged;
            // 
            // RRadio
            // 
            RRadio.AutoSize = true;
            RRadio.Location = new System.Drawing.Point(334, 130);
            RRadio.Name = "RRadio";
            RRadio.Size = new System.Drawing.Size(32, 19);
            RRadio.TabIndex = 9;
            RRadio.Text = "R";
            RRadio.UseVisualStyleBackColor = true;
            RRadio.CheckedChanged += RRadio_CheckedChanged;
            // 
            // GTextBox
            // 
            GTextBox.Location = new System.Drawing.Point(372, 158);
            GTextBox.Name = "GTextBox";
            GTextBox.Size = new System.Drawing.Size(35, 23);
            GTextBox.TabIndex = 12;
            GTextBox.Text = "0";
            GTextBox.TextChanged += GTextBox_TextChanged;
            // 
            // GRadio
            // 
            GRadio.AutoSize = true;
            GRadio.Location = new System.Drawing.Point(334, 159);
            GRadio.Name = "GRadio";
            GRadio.Size = new System.Drawing.Size(33, 19);
            GRadio.TabIndex = 11;
            GRadio.Text = "G";
            GRadio.UseVisualStyleBackColor = true;
            GRadio.CheckedChanged += GRadio_CheckedChanged;
            // 
            // BTextBox
            // 
            BTextBox.Location = new System.Drawing.Point(372, 187);
            BTextBox.Name = "BTextBox";
            BTextBox.Size = new System.Drawing.Size(35, 23);
            BTextBox.TabIndex = 14;
            BTextBox.Text = "0";
            BTextBox.TextChanged += BTextBox_TextChanged;
            // 
            // BRadio
            // 
            BRadio.AutoSize = true;
            BRadio.Location = new System.Drawing.Point(334, 188);
            BRadio.Name = "BRadio";
            BRadio.Size = new System.Drawing.Size(32, 19);
            BRadio.TabIndex = 13;
            BRadio.Text = "B";
            BRadio.UseVisualStyleBackColor = true;
            BRadio.CheckedChanged += BRadio_CheckedChanged;
            // 
            // HexTextBox
            // 
            HexTextBox.Location = new System.Drawing.Point(372, 249);
            HexTextBox.Name = "HexTextBox";
            HexTextBox.Size = new System.Drawing.Size(58, 23);
            HexTextBox.TabIndex = 18;
            HexTextBox.Text = "000000";
            HexTextBox.TextChanged += HexTextBox_TextChanged;
            // 
            // HexLabel
            // 
            HexLabel.AutoSize = true;
            HexLabel.Location = new System.Drawing.Point(350, 252);
            HexLabel.Name = "HexLabel";
            HexLabel.Size = new System.Drawing.Size(14, 15);
            HexLabel.TabIndex = 17;
            HexLabel.Text = "#";
            // 
            // ATextBox
            // 
            ATextBox.Location = new System.Drawing.Point(372, 216);
            ATextBox.Name = "ATextBox";
            ATextBox.Size = new System.Drawing.Size(35, 23);
            ATextBox.TabIndex = 16;
            ATextBox.Text = "255";
            ATextBox.TextChanged += ATextBox_TextChanged;
            // 
            // ARadio
            // 
            ARadio.AutoSize = true;
            ARadio.Location = new System.Drawing.Point(333, 217);
            ARadio.Name = "ARadio";
            ARadio.Size = new System.Drawing.Size(33, 19);
            ARadio.TabIndex = 15;
            ARadio.Text = "A";
            ARadio.UseVisualStyleBackColor = true;
            ARadio.CheckedChanged += ARadio_CheckedChanged;
            // 
            // NewLabel
            // 
            NewLabel.AutoSize = true;
            NewLabel.Location = new System.Drawing.Point(24, 278);
            NewLabel.Name = "NewLabel";
            NewLabel.Size = new System.Drawing.Size(31, 15);
            NewLabel.TabIndex = 19;
            NewLabel.Text = "New";
            // 
            // OldLabel
            // 
            OldLabel.AutoSize = true;
            OldLabel.Location = new System.Drawing.Point(75, 278);
            OldLabel.Name = "OldLabel";
            OldLabel.Size = new System.Drawing.Size(26, 15);
            OldLabel.TabIndex = 20;
            OldLabel.Text = "Old";
            // 
            // PaletteLabel
            // 
            PaletteLabel.AutoSize = true;
            PaletteLabel.Location = new System.Drawing.Point(143, 278);
            PaletteLabel.Name = "PaletteLabel";
            PaletteLabel.Size = new System.Drawing.Size(90, 15);
            PaletteLabel.TabIndex = 21;
            PaletteLabel.Text = "Palette / Recent";
            // 
            // UpdateTimer
            // 
            UpdateTimer.Interval = 50;
            UpdateTimer.Tick += UpdateTimer_Tick;
            // 
            // ColourPicker
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            Controls.Add(PaletteLabel);
            Controls.Add(OldLabel);
            Controls.Add(NewLabel);
            Controls.Add(ARadio);
            Controls.Add(ATextBox);
            Controls.Add(HexLabel);
            Controls.Add(HexTextBox);
            Controls.Add(BTextBox);
            Controls.Add(BRadio);
            Controls.Add(GTextBox);
            Controls.Add(GRadio);
            Controls.Add(RTextBox);
            Controls.Add(RRadio);
            Controls.Add(VLabel);
            Controls.Add(VTextBox);
            Controls.Add(VRadio);
            Controls.Add(SLabel);
            Controls.Add(STextBox);
            Controls.Add(SRadio);
            Controls.Add(HLabel);
            Controls.Add(HTextBox);
            Controls.Add(HRadio);
            DoubleBuffered = true;
            Name = "ColourPicker";
            Size = new System.Drawing.Size(450, 360);
            MouseDown += ColourPicker_MouseDown;
            MouseMove += ColourPicker_MouseMove;
            MouseUp += ColourPicker_MouseUp;
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.RadioButton HRadio;
        private System.Windows.Forms.TextBox HTextBox;
        private System.Windows.Forms.Label HLabel;
        private System.Windows.Forms.Label SLabel;
        private System.Windows.Forms.TextBox STextBox;
        private System.Windows.Forms.RadioButton SRadio;
        private System.Windows.Forms.Label VLabel;
        private System.Windows.Forms.TextBox VTextBox;
        private System.Windows.Forms.RadioButton VRadio;
        private System.Windows.Forms.TextBox RTextBox;
        private System.Windows.Forms.RadioButton RRadio;
        private System.Windows.Forms.TextBox GTextBox;
        private System.Windows.Forms.RadioButton GRadio;
        private System.Windows.Forms.TextBox BTextBox;
        private System.Windows.Forms.RadioButton BRadio;
        private System.Windows.Forms.TextBox HexTextBox;
        private System.Windows.Forms.Label HexLabel;
        private System.Windows.Forms.TextBox ATextBox;
        private System.Windows.Forms.RadioButton ARadio;
        private System.Windows.Forms.Label NewLabel;
        private System.Windows.Forms.Label OldLabel;
        private System.Windows.Forms.Label PaletteLabel;
        private System.Windows.Forms.Timer UpdateTimer;
    }
}
