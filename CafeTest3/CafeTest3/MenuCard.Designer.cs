namespace CafeTest3
{
    partial class MenuCard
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
            picBoxItemImage = new PictureBox();
            lblItemBadge = new Label();
            lblItemName = new Label();
            lblPrice = new Label();
            lblItemDescription = new Label();
            lblItemTag = new Label();
            lblAddToBag = new Label();
            ((System.ComponentModel.ISupportInitialize)picBoxItemImage).BeginInit();
            SuspendLayout();
            // 
            // picBoxItemImage
            // 
            picBoxItemImage.Dock = DockStyle.Top;
            picBoxItemImage.Image = Properties.Resources.CatLatte;
            picBoxItemImage.Location = new Point(0, 0);
            picBoxItemImage.Name = "picBoxItemImage";
            picBoxItemImage.Size = new Size(330, 220);
            picBoxItemImage.SizeMode = PictureBoxSizeMode.StretchImage;
            picBoxItemImage.TabIndex = 0;
            picBoxItemImage.TabStop = false;
            // 
            // lblItemBadge
            // 
            lblItemBadge.AutoSize = true;
            lblItemBadge.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblItemBadge.ForeColor = Color.FromArgb(80, 60, 45);
            lblItemBadge.Location = new Point(12, 12);
            lblItemBadge.Name = "lblItemBadge";
            lblItemBadge.Padding = new Padding(6, 3, 6, 3);
            lblItemBadge.Size = new Size(107, 19);
            lblItemBadge.TabIndex = 1;
            lblItemBadge.Text = "HOUSE FAVORITE";
            // 
            // lblItemName
            // 
            lblItemName.AutoSize = true;
            lblItemName.Font = new Font("Georgia", 15.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblItemName.ForeColor = Color.FromArgb(34, 24, 18);
            lblItemName.Location = new Point(16, 235);
            lblItemName.Name = "lblItemName";
            lblItemName.Size = new Size(170, 25);
            lblItemName.TabIndex = 2;
            lblItemName.Text = "Purr-fect Latte";
            // 
            // lblPrice
            // 
            lblPrice.AutoSize = true;
            lblPrice.Font = new Font("Segoe UI", 14.25F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblPrice.ForeColor = Color.FromArgb(34, 24, 18);
            lblPrice.Location = new Point(243, 235);
            lblPrice.Name = "lblPrice";
            lblPrice.Size = new Size(84, 25);
            lblPrice.TabIndex = 3;
            lblPrice.Text = "₱205.00";
            lblPrice.TextAlign = ContentAlignment.TopRight;
            // 
            // lblItemDescription
            // 
            lblItemDescription.Font = new Font("Segoe UI", 9.75F, FontStyle.Regular, GraphicsUnit.Point, 0);
            lblItemDescription.ForeColor = Color.FromArgb(110, 100, 95);
            lblItemDescription.Location = new Point(16, 275);
            lblItemDescription.Name = "lblItemDescription";
            lblItemDescription.Size = new Size(295, 45);
            lblItemDescription.TabIndex = 4;
            lblItemDescription.Text = "Rich double-shot house espresso topped with silky steamed milk and hand-poured foam art.";
            // 
            // lblItemTag
            // 
            lblItemTag.AutoSize = true;
            lblItemTag.Font = new Font("Segoe UI", 9.75F, FontStyle.Regular, GraphicsUnit.Point, 0);
            lblItemTag.ForeColor = Color.FromArgb(140, 130, 125);
            lblItemTag.Location = new Point(16, 365);
            lblItemTag.Name = "lblItemTag";
            lblItemTag.Size = new Size(95, 17);
            lblItemTag.TabIndex = 5;
            lblItemTag.Text = "Made to order";
            // 
            // lblAddToBag
            // 
            lblAddToBag.AutoSize = true;
            lblAddToBag.Cursor = Cursors.Hand;
            lblAddToBag.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblAddToBag.ForeColor = Color.FromArgb(166, 108, 62);
            lblAddToBag.Location = new Point(215, 365);
            lblAddToBag.Name = "lblAddToBag";
            lblAddToBag.Size = new Size(102, 17);
            lblAddToBag.TabIndex = 6;
            lblAddToBag.Text = "ADD TO BAG +";
            // 
            // MenuCard
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.White;
            Controls.Add(lblAddToBag);
            Controls.Add(lblItemTag);
            Controls.Add(lblItemDescription);
            Controls.Add(lblPrice);
            Controls.Add(lblItemName);
            Controls.Add(lblItemBadge);
            Controls.Add(picBoxItemImage);
            Margin = new Padding(15);
            Name = "MenuCard";
            Size = new Size(330, 410);
            ((System.ComponentModel.ISupportInitialize)picBoxItemImage).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private PictureBox picBoxItemImage;
        private Label lblItemBadge;
        private Label lblItemName;
        private Label lblPrice;
        private Label lblItemDescription;
        private Label lblItemTag;
        private Label lblAddToBag;
    }
}
