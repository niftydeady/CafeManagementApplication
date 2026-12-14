using CafeApplication.UI;

namespace CafeApplication.Views
{
    public class LocationsView : BasePageView
    {
        private readonly BufferedPanel _container;

        public LocationsView() : base(ThemePalette.WarmCanvas)
        {
            EnableVerticalAutoScroll();

            _container = new BufferedPanel { Size = new Size(1120, 680), BackColor = ThemePalette.WarmCanvas };

            var lblTitle = new Label
            {
                Text = "Our CafeBrew Locations",
                Font = new Font("Georgia", 24f, FontStyle.Bold),
                ForeColor = ThemePalette.TextDark,
                Location = new Point(10, 32),
                Size = new Size(600, 44)
            };

            var lblSub = new Label
            {
                Text = "Visit our flagship roastery or neighborhood espresso bars for dine-in, counter pickup, or delivery.",
                Font = new Font("Segoe UI", 10.5f),
                ForeColor = ThemePalette.TextMuted,
                Location = new Point(12, 80),
                Size = new Size(760, 26)
            };

            var branches = new[]
            {
                ("CafeBrew Flagship Roastery", "Pioneer Avenue, General Santos City", "Daily: 7:00 AM – 10:00 PM", "+63 (083) 552-8810", "Full Espresso Bar • Bakery Kitchen • Garden Patio • Fast Wi-Fi"),
                ("CafeBrew Downtown Espresso Bar", "Santiago Boulevard, General Santos City", "Mon–Sat: 7:30 AM – 9:00 PM", "+63 (083) 554-1920", "Express Pickup Counter • Pour-Over Bar • Study Lounge"),
                ("CafeBrew Veranza Terrace", "J. Catolico Sr. Avenue, General Santos City", "Daily: 8:00 AM – 9:30 PM", "+63 (083) 553-7740", "Al Fresco Seating • Dessert & Coffee Pairings • F2F & Online Orders")
            };

            int y = 132;
            foreach (var (name, addr, hours, phone, perks) in branches)
            {
                var card = new RoundedPanel
                {
                    Location = new Point(10, y),
                    Size = new Size(1100, 145),
                    CornerRadius = 14,
                    FillColor = Color.White,
                    BorderColor = ThemePalette.BorderSubtle
                };

                var lName = new Label { Text = name, Font = new Font("Georgia", 14f, FontStyle.Bold), ForeColor = ThemePalette.CaramelTitle, Location = new Point(26, 18), Size = new Size(500, 28) };
                var lAddr = new Label { Text = "Address: " + addr, Font = new Font("Segoe UI", 10f, FontStyle.Bold), ForeColor = ThemePalette.TextDark, Location = new Point(26, 52), Size = new Size(540, 22) };
                var lPerks = new Label { Text = perks, Font = new Font("Segoe UI", 9.5f), ForeColor = ThemePalette.TextMuted, Location = new Point(26, 84), Size = new Size(700, 24) };
                var lHours = new Label { Text = hours + "\n" + phone, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = ThemePalette.EspressoDark, Location = new Point(780, 32), Size = new Size(290, 52), TextAlign = ContentAlignment.MiddleRight };

                card.Controls.AddRange(new Control[] { lName, lAddr, lPerks, lHours });
                _container.Controls.Add(card);
                y += 165;
            }

            _container.Controls.Add(lblTitle);
            _container.Controls.Add(lblSub);
            Controls.Add(_container);

            Resize += (s, e) => CenterContent();
            HandleCreated += (s, e) => CenterContent();
        }

        public override void OnViewActivated()
        {
            base.OnViewActivated();
            CenterContent();
        }

        private void CenterContent()
        {
            if (ClientSize.Width < 200) return;
            _container.Location = new Point(
                Math.Max(24, (ClientSize.Width - _container.Width) / 2),
                20 + AutoScrollPosition.Y);
            AutoScrollMinSize = new Size(0, _container.Height + 48);
        }
    }
}
