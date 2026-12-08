namespace CafeTest3
{
    partial class MenuPage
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
            pnlMenuHero = new Panel();
            lblMenuSubHead2 = new Label();
            lblMenuSubHeadUpper = new Label();
            pbMenuHero = new PictureBox();
            lblMenuSubHead = new Label();
            lblMenuHeadline = new Label();
            CategoryPanel = new Panel();
            pnlCatIndicator = new Panel();
            lblCatBeverages = new Label();
            lblCatDesserts = new Label();
            lblCatFood = new Label();
            lblCatCoffee = new Label();
            lblCatTrends = new Label();
            lblSectionTitle = new Label();
            roundedBtnFilterAll = new RoundedButton();
            roundedBtnFilterPlant = new RoundedButton();
            roundedBtnFilterDecaf = new RoundedButton();
            flpMenuGrid = new FlowLayoutPanel();
            pnlMenuHero.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)pbMenuHero).BeginInit();
            CategoryPanel.SuspendLayout();
            SuspendLayout();
            // 
            // pnlMenuHero
            // 
            pnlMenuHero.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            pnlMenuHero.BackColor = Color.FromArgb(34, 24, 18);
            pnlMenuHero.BackgroundImageLayout = ImageLayout.None;
            pnlMenuHero.Controls.Add(lblMenuSubHead2);
            pnlMenuHero.Controls.Add(lblMenuSubHeadUpper);
            pnlMenuHero.Controls.Add(pbMenuHero);
            pnlMenuHero.Controls.Add(lblMenuSubHead);
            pnlMenuHero.Controls.Add(lblMenuHeadline);
            pnlMenuHero.Location = new Point(0, 0);
            pnlMenuHero.Name = "pnlMenuHero";
            pnlMenuHero.Size = new Size(1249, 340);
            pnlMenuHero.TabIndex = 0;
            pnlMenuHero.Paint += pnlMenuHero_Paint;
            // 
            // lblMenuSubHead2
            // 
            lblMenuSubHead2.AutoSize = true;
            lblMenuSubHead2.BackColor = Color.Transparent;
            lblMenuSubHead2.Font = new Font("Segoe UI", 12F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblMenuSubHead2.ForeColor = Color.Tan;
            lblMenuSubHead2.Location = new Point(34, 290);
            lblMenuSubHead2.Name = "lblMenuSubHead2";
            lblMenuSubHead2.Size = new Size(252, 21);
            lblMenuSubHead2.TabIndex = 6;
            lblMenuSubHead2.Text = "———— THE  CAFEBREW MENU";
            // 
            // lblMenuSubHeadUpper
            // 
            lblMenuSubHeadUpper.AutoSize = true;
            lblMenuSubHeadUpper.BackColor = Color.Transparent;
            lblMenuSubHeadUpper.Font = new Font("Segoe UI", 12F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblMenuSubHeadUpper.ForeColor = Color.Tan;
            lblMenuSubHeadUpper.Location = new Point(34, 50);
            lblMenuSubHeadUpper.Name = "lblMenuSubHeadUpper";
            lblMenuSubHeadUpper.Size = new Size(327, 21);
            lblMenuSubHeadUpper.TabIndex = 5;
            lblMenuSubHeadUpper.Text = "CRAFTED WITH CARE, SERVED WITH LOVE";
            // 
            // pbMenuHero
            // 
            pbMenuHero.Dock = DockStyle.Right;
            pbMenuHero.Image = Properties.Resources.Warm_Café_Ambiance;
            pbMenuHero.Location = new Point(559, 0);
            pbMenuHero.Name = "pbMenuHero";
            pbMenuHero.Size = new Size(690, 340);
            pbMenuHero.SizeMode = PictureBoxSizeMode.StretchImage;
            pbMenuHero.TabIndex = 4;
            pbMenuHero.TabStop = false;
            // 
            // lblMenuSubHead
            // 
            lblMenuSubHead.AutoSize = true;
            lblMenuSubHead.BackColor = Color.Transparent;
            lblMenuSubHead.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblMenuSubHead.ForeColor = Color.FromArgb(209, 192, 172);
            lblMenuSubHead.Location = new Point(34, 240);
            lblMenuSubHead.Name = "lblMenuSubHead";
            lblMenuSubHead.Size = new Size(257, 17);
            lblMenuSubHead.TabIndex = 3;
            lblMenuSubHead.Text = "FRESHLY ROASTED, BREWED TO ORDER.";
            lblMenuSubHead.Click += lblMenuSubHead_Click;
            // 
            // lblMenuHeadline
            // 
            lblMenuHeadline.AutoSize = true;
            lblMenuHeadline.BackColor = Color.Transparent;
            lblMenuHeadline.Font = new Font("Georgia", 32.25F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblMenuHeadline.ForeColor = Color.FromArgb(255, 248, 238);
            lblMenuHeadline.Location = new Point(34, 80);
            lblMenuHeadline.Name = "lblMenuHeadline";
            lblMenuHeadline.Size = new Size(535, 147);
            lblMenuHeadline.TabIndex = 2;
            lblMenuHeadline.Text = "Craft in every cup, \nwarmth  in every sip, \nmoments made to stay.";
            lblMenuHeadline.Click += lblMenuHeadline_Click;
            // 
            // CategoryPanel
            // 
            CategoryPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            CategoryPanel.BackColor = Color.White;
            CategoryPanel.Controls.Add(pnlCatIndicator);
            CategoryPanel.Controls.Add(this.lblCatBeverages);
            CategoryPanel.Controls.Add(lblCatDesserts);
            CategoryPanel.Controls.Add(lblCatFood);
            CategoryPanel.Controls.Add(lblCatCoffee);
            CategoryPanel.Controls.Add(lblCatTrends);
            CategoryPanel.Location = new Point(0, 340);
            CategoryPanel.Name = "CategoryPanel";
            CategoryPanel.Size = new Size(1249, 55);
            CategoryPanel.TabIndex = 1;
            CategoryPanel.Paint += CategoryPanel_Paint;
            // 
            // pnlCatIndicator
            // 
            pnlCatIndicator.BackColor = Color.FromArgb(166, 108, 62);
            pnlCatIndicator.Location = new Point(122, 52);
            pnlCatIndicator.Name = "pnlCatIndicator";
            pnlCatIndicator.Size = new Size(166, 3);
            pnlCatIndicator.TabIndex = 7;
            pnlCatIndicator.Paint += pnlCatIndicator_Paint;
            // 
            // lblCatBeverages
            // 
            lblCatBeverages.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblCatBeverages.Cursor = Cursors.Hand;
            lblCatBeverages.Font = new Font("Segoe UI", 11.25F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblCatBeverages.Location = new Point(988, 21);
            lblCatBeverages.Name = "lblCatBeverages";
            lblCatBeverages.Size = new Size(145, 20);
            lblCatBeverages.TabIndex = 6;
            lblCatBeverages.Text = "OTHER BEVERAGES";
            lblCatBeverages.TextAlign = ContentAlignment.MiddleCenter;
            lblCatBeverages.Click += lblCatBeverages_Click;
            // 
            // lblCatDesserts
            // 
            lblCatDesserts.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblCatDesserts.Cursor = Cursors.Hand;
            lblCatDesserts.Font = new Font("Segoe UI", 11.25F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblCatDesserts.Location = new Point(785, 21);
            lblCatDesserts.Name = "lblCatDesserts";
            lblCatDesserts.Size = new Size(79, 20);
            lblCatDesserts.TabIndex = 5;
            lblCatDesserts.Text = "DESSERTS";
            lblCatDesserts.TextAlign = ContentAlignment.MiddleCenter;
            lblCatDesserts.Click += lblCatDesserts_Click;
            // 
            // lblCatFood
            // 
            lblCatFood.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblCatFood.Cursor = Cursors.Hand;
            lblCatFood.Font = new Font("Segoe UI", 11.25F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblCatFood.Location = new Point(611, 21);
            lblCatFood.Name = "lblCatFood";
            lblCatFood.Size = new Size(50, 20);
            lblCatFood.TabIndex = 4;
            lblCatFood.Text = "FOOD";
            lblCatFood.TextAlign = ContentAlignment.MiddleCenter;
            lblCatFood.Click += lblCatFood_Click;
            // 
            // lblCatCoffee
            // 
            lblCatCoffee.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblCatCoffee.Cursor = Cursors.Hand;
            lblCatCoffee.Font = new Font("Segoe UI", 11.25F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblCatCoffee.Location = new Point(426, 21);
            lblCatCoffee.Name = "lblCatCoffee";
            lblCatCoffee.Size = new Size(61, 20);
            lblCatCoffee.TabIndex = 3;
            lblCatCoffee.Text = "COFFEE";
            lblCatCoffee.TextAlign = ContentAlignment.MiddleCenter;
            lblCatCoffee.Click += lblCatCoffee_Click;
            // 
            // lblCatTrends
            // 
            lblCatTrends.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblCatTrends.Cursor = Cursors.Hand;
            lblCatTrends.Font = new Font("Segoe UI", 11.25F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblCatTrends.Location = new Point(122, 21);
            lblCatTrends.Name = "lblCatTrends";
            lblCatTrends.Size = new Size(164, 20);
            lblCatTrends.TabIndex = 2;
            lblCatTrends.Text = "TRENDS AND COMBO";
            lblCatTrends.TextAlign = ContentAlignment.MiddleCenter;
            lblCatTrends.Click += lblCatTrends_Click;
            // 
            // lblSectionTitle
            // 
            lblSectionTitle.AutoSize = true;
            lblSectionTitle.BackColor = Color.Transparent;
            lblSectionTitle.Font = new Font("Georgia", 21.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblSectionTitle.ForeColor = Color.FromArgb(34, 24, 18);
            lblSectionTitle.Location = new Point(122, 445);
            lblSectionTitle.Name = "lblSectionTitle";
            lblSectionTitle.Size = new Size(255, 34);
            lblSectionTitle.TabIndex = 2;
            lblSectionTitle.Text = "But first, coffee.";
            // 
            // roundedBtnFilterAll
            // 
            roundedBtnFilterAll.BackColor = Color.White;
            roundedBtnFilterAll.BorderColor = Color.FromArgb(215, 208, 200);
            roundedBtnFilterAll.BorderRadius = 8;
            roundedBtnFilterAll.BorderSize = 1;
            roundedBtnFilterAll.Cursor = Cursors.Hand;
            roundedBtnFilterAll.FlatAppearance.BorderSize = 0;
            roundedBtnFilterAll.FlatStyle = FlatStyle.Flat;
            roundedBtnFilterAll.Font = new Font("Segoe UI", 12F, FontStyle.Bold, GraphicsUnit.Point, 0);
            roundedBtnFilterAll.ForeColor = Color.FromArgb(80, 70, 65);
            roundedBtnFilterAll.Location = new Point(869, 449);
            roundedBtnFilterAll.Name = "roundedBtnFilterAll";
            roundedBtnFilterAll.Size = new Size(56, 34);
            roundedBtnFilterAll.TabIndex = 3;
            roundedBtnFilterAll.Text = "All";
            roundedBtnFilterAll.UseVisualStyleBackColor = false;
            // 
            // btnFilterPlant
            // 
            roundedBtnFilterPlant.BackColor = Color.White;
            roundedBtnFilterPlant.BorderColor = Color.FromArgb(215, 208, 200);
            roundedBtnFilterPlant.BorderRadius = 8;
            roundedBtnFilterPlant.BorderSize = 1;
            roundedBtnFilterPlant.Cursor = Cursors.Hand;
            roundedBtnFilterPlant.FlatAppearance.BorderSize = 0;
            roundedBtnFilterPlant.FlatStyle = FlatStyle.Flat;
            roundedBtnFilterPlant.Font = new Font("Segoe UI", 12F, FontStyle.Bold, GraphicsUnit.Point, 0);
            roundedBtnFilterPlant.ForeColor = Color.FromArgb(80, 70, 65);
            roundedBtnFilterPlant.Location = new Point(931, 449);
            roundedBtnFilterPlant.Name = "roundedBtnFilterPlant";
            roundedBtnFilterPlant.Size = new Size(108, 34);
            roundedBtnFilterPlant.TabIndex = 4;
            roundedBtnFilterPlant.Text = "Plant-based";
            roundedBtnFilterPlant.UseVisualStyleBackColor = false;
            // 
            // btnFilterDecaf
            // 
            roundedBtnFilterDecaf.BackColor = Color.White;
            roundedBtnFilterDecaf.BorderColor = Color.FromArgb(215, 208, 200);
            roundedBtnFilterDecaf.BorderRadius = 8;
            roundedBtnFilterDecaf.BorderSize = 1;
            roundedBtnFilterDecaf.Cursor = Cursors.Hand;
            roundedBtnFilterDecaf.FlatAppearance.BorderSize = 0;
            roundedBtnFilterDecaf.FlatStyle = FlatStyle.Flat;
            roundedBtnFilterDecaf.Font = new Font("Segoe UI", 12F, FontStyle.Bold, GraphicsUnit.Point, 0);
            roundedBtnFilterDecaf.ForeColor = Color.FromArgb(80, 70, 65);
            roundedBtnFilterDecaf.Location = new Point(1045, 449);
            roundedBtnFilterDecaf.Name = "roundedBtnFilterDecaf";
            roundedBtnFilterDecaf.Size = new Size(149, 34);
            roundedBtnFilterDecaf.TabIndex = 5;
            roundedBtnFilterDecaf.Text = "Decaf Available";
            roundedBtnFilterDecaf.UseVisualStyleBackColor = false;
            roundedBtnFilterDecaf.Click += roundedBtnMenuFilterDecaf_Click;
            // 
            // flpMenuGrid
            // 
            flpMenuGrid.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            flpMenuGrid.BackColor = Color.Transparent;
            flpMenuGrid.Location = new Point(100, 505);
            flpMenuGrid.Name = "flpMenuGrid";
            flpMenuGrid.Size = new Size(1080, 450);
            flpMenuGrid.TabIndex = 6;
            // 
            // MenuPage
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            BackColor = Color.FromArgb(247, 244, 239);
            Controls.Add(flpMenuGrid);
            Controls.Add(roundedBtnFilterDecaf);
            Controls.Add(roundedBtnFilterPlant);
            Controls.Add(roundedBtnFilterAll);
            Controls.Add(lblSectionTitle);
            Controls.Add(CategoryPanel);
            Controls.Add(pnlMenuHero);
            Cursor = Cursors.Hand;
            Name = "MenuPage";
            Size = new Size(1249, 1400);
            pnlMenuHero.ResumeLayout(false);
            pnlMenuHero.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)pbMenuHero).EndInit();
            CategoryPanel.ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Panel pnlMenuHero;
        private Label lblMenuSubHead;
        private Label lblMenuHeadline;
        private PictureBox pbMenuHero;
        private Label lblMenuSubHeadUpper;
        private Label lblMenuSubHead2;
        private Panel CategoryPanel;
        private Label lblCatTrends;
        private Label lblCatBeverages;
        private Label lblCatDesserts;
        private Label lblCatFood;
        private Label lblCatCoffee;
        private Panel pnlCatIndicator;
        private Label lblSectionTitle;
        private RoundedButton roundedBtnFilterAll;
        private RoundedButton roundedBtnFilterPlant;
        private RoundedButton roundedBtnFilterDecaf;
        private FlowLayoutPanel flpMenuGrid;
    }
}
