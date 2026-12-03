using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace CafeTest3
{
    public partial class MenuPage : UserControl
    {
        public MenuPage()
        {
            InitializeComponent();


        }

        private void SelectCategory(Label activeLbl, string categoryName) //Sliding Indicator
        {
            Label[] catLabels = { lblCatTrends, lblCatCoffee, lblCatFood, lblCatDesserts, lblCatBeverages };

            // Reset all category labels to muted gray
            foreach (Label lbl in catLabels)
            {
                lbl.ForeColor = Color.FromArgb(130, 120, 115);
            }

            // Highlight the selected label in dark espresso
            activeLbl.ForeColor = Color.FromArgb(34, 24, 18);

            // Move and resize the underline panel to match the selected label
            pnlCatIndicator.Width = activeLbl.Width;
            pnlCatIndicator.Left = activeLbl.Left;
        }

        private void lblCatTrends_Click(object sender, EventArgs e)
        {
            SelectCategory(lblCatTrends, "TRENDS AND COMBO");
        }

        private void lblCatCoffee_Click(object sender, EventArgs e)
        {
            SelectCategory(lblCatCoffee, "COFFEE");
        }

        private void lblCatFood_Click(object sender, EventArgs e)
        {
            SelectCategory(lblCatFood, "FOOD");
        }

        private void lblCatDesserts_Click(object sender, EventArgs e)
        {
            SelectCategory(lblCatDesserts, "DESSERTS");
        }

        private void lblCatBeverages_Click(object sender, EventArgs e)
        {
            SelectCategory(lblCatBeverages, "OTHER BEVERAGE");
        }

        private void lblMenuHeadline_Click(object sender, EventArgs e)
        {

        }

        private void lblMenuSubHead_Click(object sender, EventArgs e)
        {

        }

        private void pnlMenuHero_Paint(object sender, PaintEventArgs e)
        {

        }

    }
}
