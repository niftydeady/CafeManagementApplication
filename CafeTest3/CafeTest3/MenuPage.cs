using System.Data;

namespace CafeTest3
{
    public partial class MenuPage : UserControl
    {
        private class MenuItemData
        {
            public string Category { get; set; }
            public string Name { get; set; }
            public string Price { get; set; }
            public string Description { get; set; }
            public string Tag { get; set; }
            public string Badge { get; set; }
            public Image Image { get; set; }
        }

        private List<MenuItemData> allMenuItems = new List<MenuItemData>();
        private string selectedCategory = "COFFEE";
        private string selectedFilter = "All";

        public MenuPage()
        {
            InitializeComponent();
            LoadMenuData();
            WireEvents();

            // Start on COFFEE by default
            SelectCategory(lblCatCoffee, "COFFEE", "But first, coffee.");
        }

        private void LoadMenuData()
        {
            // Sample COFFEE items (replace Properties.Resources.<Name> with your actual food/drink images)
            allMenuItems.Add(new MenuItemData
            {
                Category = "COFFEE",
                Name = "Whisker Velvet Latte",
                Price = "₱205.00",
                Description = "Rich double-shot house espresso topped with silky steamed milk and hand-poured foam art.",
                Tag = "Made to order",
                Badge = "HOUSE FAVORITE",
                Image = Properties.Resources.coffeicon
            });

            allMenuItems.Add(new MenuItemData
            {
                Category = "COFFEE",
                Name = "Oat Milk Cortado",
                Price = "₱185.00",
                Description = "Equal parts bold espresso and velvety steamed oat milk for a smooth, balanced finish.",
                Tag = "Plant-based",
                Badge = "",
                Image = Properties.Resources.coffeicon
            });

            allMenuItems.Add(new MenuItemData
            {
                Category = "COFFEE",
                Name = "Decaf Caramel Macchiato",
                Price = "₱215.00",
                Description = "Swiss-water decaf espresso layered with vanilla steamed milk and house caramel drizzle.",
                Tag = "Decaf available",
                Badge = "POPULAR",
                Image = Properties.Resources.coffeicon
            });

            // Sample FOOD item
            allMenuItems.Add(new MenuItemData
            {
                Category = "FOOD",
                Name = "Flaky Butter Croissant",
                Price = "₱145.00",
                Description = "Golden, crisp French-style pastry baked fresh every morning with cultured butter.",
                Tag = "Freshly baked",
                Badge = "BESTSELLER",
                Image = Properties.Resources.coffeicon
            });

            // Add more items for TRENDS AND COMBO, DESSERTS, and OTHER BEVERAGES here!
        }

        private void WireEvents()
        {
            lblCatTrends.Click += (s, e) => SelectCategory(lblCatTrends, "TRENDS AND COMBO", "Crowd favorites & pairings.");
            lblCatCoffee.Click += (s, e) => SelectCategory(lblCatCoffee, "COFFEE", "But first, coffee.");
            lblCatFood.Click += (s, e) => SelectCategory(lblCatFood, "FOOD", "Freshly baked & savory.");
            lblCatDesserts.Click += (s, e) => SelectCategory(lblCatDesserts, "DESSERTS", "Sweet endings.");
            lblCatBeverages.Click += (s, e) => SelectCategory(lblCatBeverages, "OTHER BEVERAGES", "Teas, refreshers & more.");

            roundedBtnFilterAll.Click += (s, e) => ApplyFilter("All", roundedBtnFilterAll);
            roundedBtnFilterPlant.Click += (s, e) => ApplyFilter("Plant-based", roundedBtnFilterPlant);
            roundedBtnFilterDecaf.Click += (s, e) => ApplyFilter("Decaf available", roundedBtnFilterDecaf);
        }

        private void SelectCategory(Label activeLbl, string category, string heading)
        {
            selectedCategory = category;
            lblSectionTitle.Text = heading;

            Label[] catLabels = { lblCatTrends, lblCatCoffee, lblCatFood, lblCatDesserts, lblCatBeverages };
            foreach (var lbl in catLabels)
                lbl.ForeColor = Color.FromArgb(130, 120, 115);

            activeLbl.ForeColor = Color.FromArgb(34, 24, 18);
            pnlCatIndicator.Width = activeLbl.Width;
            pnlCatIndicator.Left = activeLbl.Left;

            // Reset dietary filter to "All" whenever switching categories
            ApplyFilter("All", roundedBtnFilterAll);
        }

        private void ApplyFilter(string filter, Button activeBtn)
        {
            selectedFilter = filter;

            Button[] filterBtns = { roundedBtnFilterAll, roundedBtnFilterPlant, roundedBtnFilterDecaf };
            foreach (var btn in filterBtns)
            {
                btn.BackColor = Color.White;
                btn.ForeColor = Color.FromArgb(80, 70, 65);
            }

            activeBtn.BackColor = Color.FromArgb(34, 24, 18);
            activeBtn.ForeColor = Color.White;

            RenderCards();
        }

        private void RenderCards()
        {
            flpMenuGrid.SuspendLayout();
            flpMenuGrid.Controls.Clear();

            var filtered = allMenuItems.Where(item =>
                item.Category == selectedCategory &&
                (selectedFilter == "All" || item.Tag.Equals(selectedFilter, StringComparison.OrdinalIgnoreCase))
            );

            foreach (var item in filtered)
            {
                MenuCard card = new MenuCard
                {
                    ItemName = item.Name,
                    ItemPrice = item.Price,
                    ItemDescription = item.Description,
                    ItemTag = item.Tag,
                    BadgeText = item.Badge,
                    ItemImage = item.Image
                };

                card.AddToBagClicked += (s, e) =>
                {
                    MessageBox.Show($"{item.Name} ({item.Price}) added to your bag!", "CafeBrew");
                };

                flpMenuGrid.Controls.Add(card);
            }

            flpMenuGrid.ResumeLayout();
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

        private void CategoryPanel_Paint(object sender, PaintEventArgs e)
        {

        }

        private void pnlCatIndicator_Paint(object sender, PaintEventArgs e)
        {

        }

        private void roundedBtnMenuFilterDecaf_Click(object sender, EventArgs e)
        {

        }
    }
}
