namespace CafeTest3
{
    partial class Location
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Location));
            aboutuspanel1 = new Panel();
            AboutusLogo = new PictureBox();
            btnClose = new Button();
            pictureBox1 = new PictureBox();
            label1 = new Label();
            label2 = new Label();
            aboutuspanel1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)AboutusLogo).BeginInit();
            ((System.ComponentModel.ISupportInitialize)pictureBox1).BeginInit();
            SuspendLayout();
            // 
            // aboutuspanel1
            // 
            aboutuspanel1.BackColor = Color.FromArgb(43, 39, 38);
            aboutuspanel1.Controls.Add(AboutusLogo);
            aboutuspanel1.Controls.Add(btnClose);
            aboutuspanel1.Dock = DockStyle.Top;
            aboutuspanel1.Location = new Point(0, 0);
            aboutuspanel1.Name = "aboutuspanel1";
            aboutuspanel1.Size = new Size(800, 60);
            aboutuspanel1.TabIndex = 3;
            aboutuspanel1.Paint += aboutuspanel1_Paint;
            aboutuspanel1.MouseDown += locationpanel1_MouseDown;
            // 
            // AboutusLogo
            // 
            AboutusLogo.Image = Properties.Resources.coffeicon;
            AboutusLogo.Location = new Point(3, 4);
            AboutusLogo.Margin = new Padding(3, 4, 3, 4);
            AboutusLogo.Name = "AboutusLogo";
            AboutusLogo.Size = new Size(58, 52);
            AboutusLogo.SizeMode = PictureBoxSizeMode.Zoom;
            AboutusLogo.TabIndex = 1;
            AboutusLogo.TabStop = false;
            // 
            // btnClose
            // 
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.FlatStyle = FlatStyle.Flat;
            btnClose.Font = new Font("Segoe UI", 10.2F, FontStyle.Bold, GraphicsUnit.Point, 0);
            btnClose.ForeColor = Color.White;
            btnClose.Location = new Point(754, 12);
            btnClose.Name = "btnClose";
            btnClose.Size = new Size(34, 29);
            btnClose.TabIndex = 0;
            btnClose.Text = "X";
            btnClose.UseVisualStyleBackColor = true;
            btnClose.Click += btnClose_Click;
            // 
            // pictureBox1
            // 
            pictureBox1.Image = (Image)resources.GetObject("pictureBox1.Image");
            pictureBox1.Location = new Point(-3, 47);
            pictureBox1.Name = "pictureBox1";
            pictureBox1.Size = new Size(800, 405);
            pictureBox1.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox1.TabIndex = 7;
            pictureBox1.TabStop = false;
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Font = new Font("Segoe UI", 18F, FontStyle.Bold, GraphicsUnit.Point, 0);
            label1.Location = new Point(330, 63);
            label1.Name = "label1";
            label1.Size = new Size(138, 41);
            label1.TabIndex = 8;
            label1.Text = "Location";
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Font = new Font("Segoe UI", 10.8F, FontStyle.Regular, GraphicsUnit.Point, 0);
            label2.Location = new Point(202, 119);
            label2.Name = "label2";
            label2.Size = new Size(406, 25);
            label2.TabIndex = 9;
            label2.Text = "In the city of teyvat, it is somewhere in snezhnaya.";
            // 
            // Location
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 450);
            Controls.Add(label2);
            Controls.Add(label1);
            Controls.Add(aboutuspanel1);
            Controls.Add(pictureBox1);
            FormBorderStyle = FormBorderStyle.None;
            Name = "Location";
            Text = "Location";
            aboutuspanel1.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)AboutusLogo).EndInit();
            ((System.ComponentModel.ISupportInitialize)pictureBox1).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Panel aboutuspanel1;
        private PictureBox AboutusLogo;
        private Button btnClose;
        private PictureBox pictureBox1;
        private Label label1;
        private Label label2;
    }
}