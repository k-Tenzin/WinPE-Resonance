namespace ResonanceInjector
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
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
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1));
            pictureBox1 = new PictureBox();
            label1 = new Label();
            label2 = new Label();
            label3 = new Label();
            txtHlDir = new TextBox();
            txtWindowsIso = new TextBox();
            txtExportLoc = new TextBox();
            btnBrowseHl = new Button();
            btnBrowseIso = new Button();
            btnBrowseExport = new Button();
            label4 = new Label();
            btnInject = new Button();
            btnCancel = new Button();
            lnkGithub = new LinkLabel();
            progressBar = new ProgressBar();
            ((System.ComponentModel.ISupportInitialize)pictureBox1).BeginInit();
            SuspendLayout();
            // 
            // pictureBox1
            // 
            pictureBox1.Image = Properties.Resources.hl_lambda;
            pictureBox1.Location = new Point(12, 12);
            pictureBox1.Name = "pictureBox1";
            pictureBox1.Size = new Size(120, 120);
            pictureBox1.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox1.TabIndex = 0;
            pictureBox1.TabStop = false;
            pictureBox1.Click += pictureBox1_Click;
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Font = new Font("Segoe UI", 12F);
            label1.Location = new Point(148, 12);
            label1.Name = "label1";
            label1.Size = new Size(138, 21);
            label1.TabIndex = 1;
            label1.Text = "Half-Life directory:";
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Font = new Font("Segoe UI", 12F);
            label2.Location = new Point(161, 59);
            label2.Name = "label2";
            label2.Size = new Size(125, 21);
            label2.TabIndex = 2;
            label2.Text = "Windows image:";
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Font = new Font("Segoe UI", 12F);
            label3.Location = new Point(170, 111);
            label3.Name = "label3";
            label3.Size = new Size(116, 21);
            label3.TabIndex = 3;
            label3.Text = "Export location:";
            // 
            // txtHlDir
            // 
            txtHlDir.Location = new Point(292, 12);
            txtHlDir.Name = "txtHlDir";
            txtHlDir.ReadOnly = true;
            txtHlDir.Size = new Size(253, 23);
            txtHlDir.TabIndex = 4;
            // 
            // txtWindowsIso
            // 
            txtWindowsIso.Location = new Point(292, 57);
            txtWindowsIso.Name = "txtWindowsIso";
            txtWindowsIso.ReadOnly = true;
            txtWindowsIso.Size = new Size(253, 23);
            txtWindowsIso.TabIndex = 5;
            // 
            // txtExportLoc
            // 
            txtExportLoc.Location = new Point(292, 109);
            txtExportLoc.Name = "txtExportLoc";
            txtExportLoc.ReadOnly = true;
            txtExportLoc.Size = new Size(253, 23);
            txtExportLoc.TabIndex = 6;
            // 
            // btnBrowseHl
            // 
            btnBrowseHl.Location = new Point(551, 13);
            btnBrowseHl.Name = "btnBrowseHl";
            btnBrowseHl.Size = new Size(44, 23);
            btnBrowseHl.TabIndex = 7;
            btnBrowseHl.Text = "...";
            btnBrowseHl.UseVisualStyleBackColor = true;
            btnBrowseHl.Click += btnBrowseHl_Click;
            // 
            // btnBrowseIso
            // 
            btnBrowseIso.Location = new Point(551, 57);
            btnBrowseIso.Name = "btnBrowseIso";
            btnBrowseIso.Size = new Size(44, 23);
            btnBrowseIso.TabIndex = 8;
            btnBrowseIso.Text = "...";
            btnBrowseIso.UseVisualStyleBackColor = true;
            btnBrowseIso.Click += btnBrowseIso_Click;
            // 
            // btnBrowseExport
            // 
            btnBrowseExport.Location = new Point(551, 109);
            btnBrowseExport.Name = "btnBrowseExport";
            btnBrowseExport.Size = new Size(44, 23);
            btnBrowseExport.TabIndex = 9;
            btnBrowseExport.Text = "...";
            btnBrowseExport.UseVisualStyleBackColor = true;
            btnBrowseExport.Click += btnBrowseExport_Click;
            // 
            // label4
            // 
            label4.BorderStyle = BorderStyle.Fixed3D;
            label4.Location = new Point(148, 146);
            label4.Name = "label4";
            label4.Size = new Size(447, 2);
            label4.TabIndex = 10;
            // 
            // btnInject
            // 
            btnInject.Location = new Point(439, 151);
            btnInject.Name = "btnInject";
            btnInject.Size = new Size(75, 23);
            btnInject.TabIndex = 11;
            btnInject.Text = "Inject";
            btnInject.UseVisualStyleBackColor = true;
            btnInject.Click += btnInject_Click;
            // 
            // btnCancel
            // 
            btnCancel.Location = new Point(520, 151);
            btnCancel.Name = "btnCancel";
            btnCancel.Size = new Size(75, 23);
            btnCancel.TabIndex = 12;
            btnCancel.Text = "Cancel";
            btnCancel.UseVisualStyleBackColor = true;
            btnCancel.Click += btnCancel_Click;
            // 
            // lnkGithub
            // 
            lnkGithub.AutoSize = true;
            lnkGithub.Location = new Point(12, 159);
            lnkGithub.Name = "lnkGithub";
            lnkGithub.Size = new Size(120, 15);
            lnkGithub.TabIndex = 13;
            lnkGithub.TabStop = true;
            lnkGithub.Text = "v1.0 | View on GitHub";
            lnkGithub.LinkClicked += lnkGithub_LinkClicked;
            // 
            // progressBar
            // 
            progressBar.Location = new Point(148, 152);
            progressBar.Name = "progressBar";
            progressBar.Size = new Size(285, 23);
            progressBar.Style = ProgressBarStyle.Continuous;
            progressBar.TabIndex = 14;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(618, 187);
            Controls.Add(progressBar);
            Controls.Add(lnkGithub);
            Controls.Add(btnCancel);
            Controls.Add(btnInject);
            Controls.Add(label4);
            Controls.Add(btnBrowseExport);
            Controls.Add(btnBrowseIso);
            Controls.Add(btnBrowseHl);
            Controls.Add(txtExportLoc);
            Controls.Add(txtWindowsIso);
            Controls.Add(txtHlDir);
            Controls.Add(label3);
            Controls.Add(label2);
            Controls.Add(label1);
            Controls.Add(pictureBox1);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            Icon = (Icon)resources.GetObject("$this.Icon");
            Name = "Form1";
            Text = "WinPE-Resonance: HL1 Injection Tool";
            Load += Form1_Load;
            ((System.ComponentModel.ISupportInitialize)pictureBox1).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private PictureBox pictureBox1;
        private Label label1;
        private Label label2;
        private Label label3;
        private TextBox txtHlDir;
        private TextBox txtWindowsIso;
        private TextBox txtExportLoc;
        private Button btnBrowseHl;
        private Button btnBrowseIso;
        private Button btnBrowseExport;
        private Label label4;
        private Button btnInject;
        private Button btnCancel;
        private LinkLabel lnkGithub;
        private ProgressBar progressBar;
    }
}
