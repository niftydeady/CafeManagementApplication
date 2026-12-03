namespace CafeTest3
{
    public partial class Homepage : Form
    {

        private MenuPage menuPage;

        private Label currentActiveTab;

        public Homepage()
        {
            InitializeComponent();
            SetActiveTab(lblHome);
        }

        private void SetActiveTab(Label activeLabel)
        {
            currentActiveTab = activeLabel;
            Label[] navLabels = { lblHome, lblAboutUs, lblMENU, lblLocations, lblContact, lblOrderOnline };
            foreach (Label lbl in navLabels)
            {
                lbl.ForeColor = Color.FromArgb(209, 192, 172);
                lbl.Font = new Font(lbl.Font, FontStyle.Bold);
            }

            activeLabel.ForeColor = Color.White;
            activeLabel.Font = new Font(activeLabel.Font, FontStyle.Bold | FontStyle.Underline);

        }



        private void pictureBox1_Click(object sender, EventArgs e)
        {

        }

        private void lblLogoName_Click(object sender, EventArgs e)
        {

        }

        private void flowLayoutPanel1_Paint(object sender, PaintEventArgs e)
        {

        }

        private void panelNavigation_Paint(object sender, PaintEventArgs e)
        {

        }

        private void lblContact_Click(object sender, EventArgs e)
        {
            Contact Contact = new Contact();
            Contact.ShowDialog();
        }

        private void lblHome_Click(object sender, EventArgs e)
        {
            SetActiveTab(lblHome);

            // Hide MenuPage and bring back HomePage
            if (menuPage != null)
                menuPage.Visible = false;

            pnlHomeContent.Visible = true;
            pnlPageContainer.AutoScrollPosition = new Point(0, 0);
        }

        private void lblOrderOnline_Click(object sender, EventArgs e)
        {

        }

        private void roundedBtnOrderNow_Click(object sender, EventArgs e)
        {
            LoginForm loginForm = new LoginForm();
            loginForm.ShowDialog();
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void lblHeadline_Click(object sender, EventArgs e)
        {

        }

        private void lblSubHead_Click(object sender, EventArgs e)
        {

        }

        private void pnlHero_Paint(object sender, PaintEventArgs e)
        {
            using (var brush = new System.Drawing.Drawing2D.LinearGradientBrush(
        pnlHero.ClientRectangle,
        Color.FromArgb(190, 20, 14, 10), // Dark espresso on the left
        Color.FromArgb(20, 20, 14, 10),  // Nearly transparent on the right (keeps latte bright)
        0f))
            {
                e.Graphics.FillRectangle(brush, pnlHero.ClientRectangle);
            }
        }

        private void lblOurStory_Click(object sender, EventArgs e)
        {

        }

        private void lblSubStory_Click(object sender, EventArgs e)
        {

        }

        private void pnlPageContainer_Paint(object sender, PaintEventArgs e)
        {

        }

        private void lblHomeMenu_Click(object sender, EventArgs e)
        {

        }

        private void pnlTableMenu2_Paint(object sender, PaintEventArgs e)
        {

        }

        private void lblTabViewAll1_Click(object sender, EventArgs e)
        {

        }

        private void pnlHomeMenu_Paint(object sender, PaintEventArgs e)
        {

        }

        private void lblTblNewsSub1_Click(object sender, EventArgs e)
        {

        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void label2_Click(object sender, EventArgs e)
        {

        }

        private void lbltblFreshIngredients_Click(object sender, EventArgs e)
        {

        }

        private void lblFooterSubtitle_Click(object sender, EventArgs e)
        {

        }

        private void lblFooterFindSub_Click(object sender, EventArgs e)
        {

        }

        private void lblAboutUs_MouseEnter(object sender, EventArgs e)
        {
            if (sender is Label lbl)
                lbl.ForeColor = Color.White;
        }

        private void lblAboutUs_MouseLeave(object sender, EventArgs e)
        {
            if (sender is Label lbl)
                lbl.ForeColor = Color.FromArgb(209, 192, 172);
        }

        private void appCloseBtn_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show(
                "Are you sure you want to exit CafeBrew?", "Confirm Exit",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
                );

            if (result == DialogResult.Yes)
            {
                Application.Exit();
            }
        }

        private void lblAboutUs_Click(object sender, EventArgs e)
        {
            About_us AboutUs = new About_us();
            AboutUs.ShowDialog();
        }

        private void lblLocations_Click(object sender, EventArgs e)
        {
            Location Location = new Location();
            Location.ShowDialog();
        }

        private void roundedBtnOrderNowTwo_Click(object sender, EventArgs e)
        {
            LoginForm loginForm = new LoginForm();
            loginForm.ShowDialog();
        }

        private void lblFooterLinkAboutUs_Click(object sender, EventArgs e)
        {
            About_us AboutUs = new About_us();
            AboutUs.ShowDialog();
        }

        private void lblLinkFooterMenu_Click(object sender, EventArgs e)
        {

        }
        private void lblFooterLinkLocations_Click(object sender, EventArgs e)
        {
            Location Location = new Location();
            Location.ShowDialog();
        }

        private void lblFooterLinkContact_Click(object sender, EventArgs e)
        {
            Contact Contact = new Contact();
            Contact.ShowDialog();
        }

        private void lblFooterLinkOrderOnline_Click(object sender, EventArgs e)
        {

        }

        private void lblFooterLinkAboutUs_MouseEnter(object sender, EventArgs e)
        {
            if (sender is Label lbl)
                lbl.ForeColor = Color.SkyBlue;
        }
        private void lblFooterLinkAboutUs_MouseLeave(object sender, EventArgs e)
        {
            if (sender is Label lbl)
                lbl.ForeColor = Color.White;
        }
        private void lblLinkFooterMenu_MouseEnter(object sender, EventArgs e)
        {
            if (sender is Label lbl)
                lbl.ForeColor = Color.SkyBlue;
        }
        private void lblLinkFooterMenu_MouseLeave(object sender, EventArgs e)
        {
            if (sender is Label lbl)
                lbl.ForeColor = Color.White;
        }

        private void lblFooterLinkLocations_MouseEnter(object sender, EventArgs e)
        {
            if (sender is Label lbl)
                lbl.ForeColor = Color.SkyBlue;
        }

        private void lblFooterLinkLocations_MouseLeave(object sender, EventArgs e)
        {
            if (sender is Label lbl)
                lbl.ForeColor = Color.White;
        }

        private void lblFooterLinkOrderOnline_MouseEnter(object sender, EventArgs e)
        {
            if (sender is Label lbl)
                lbl.ForeColor = Color.SkyBlue;
        }

        private void lblFooterLinkOrderOnline_MouseLeave(object sender, EventArgs e)
        {
            if (sender is Label lbl)
                lbl.ForeColor = Color.White;
        }

        private void lblFooterLinkContact_MouseEnter(object sender, EventArgs e)
        {
            if (sender is Label lbl)
                lbl.ForeColor = Color.SkyBlue;
        }

        private void lblFooterLinkContact_MouseLeave(object sender, EventArgs e)
        {
            if (sender is Label lbl)
                lbl.ForeColor = Color.White;
        }

        private void roundedbtnViewLocations_Click(object sender, EventArgs e)
        {
            Location Location = new Location();
            Location.ShowDialog();
        }


        private void lblMENU_Click(object sender, EventArgs e)
        {
            SetActiveTab(lblMENU);

            // Hide the HomePage wrapper panel
            pnlHomeContent.Visible = false;

            // Create MenuPage the first time it is clicked
            if (menuPage == null)
            {
                menuPage = new MenuPage
                {
                    Width = pnlPageContainer.ClientSize.Width,
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                };

                pnlPageContainer.Controls.Add(menuPage);
            }

            menuPage.Visible = true;
            menuPage.BringToFront();
            pnlPageContainer.AutoScrollPosition = new Point(0, 0);
        }
    }
}
