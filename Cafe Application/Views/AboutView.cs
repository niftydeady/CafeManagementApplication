using CafeApplication.UI;

namespace CafeApplication.Views
{
    public class AboutView : BasePageView
    {
        public event Action? NavigateToMenu;
        private readonly BufferedPanel _container;

        public AboutView() : base(ThemePalette.CreamBg)
        {
            EnableVerticalAutoScroll();

            _container = new BufferedPanel { Size = new Size(1080, 620), BackColor = ThemePalette.CreamBg };
            var interiorImg = AssetLoader.Load("our_story.jpg") ?? AssetLoader.Load("warm-cafe-ambiance.jpg");

            var lblTag = new Label
            {
                Text = "ABOUT CAFEBREW",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = ThemePalette.CaramelTitle,
                Location = new Point(10, 40),
                Size = new Size(300, 22)
            };

            var lblHeading = new Label
            {
                Text = "Small-Batch Roasting.\nCrafted With Care & Warmth.",
                Font = new Font("Georgia", 28f, FontStyle.Bold),
                ForeColor = ThemePalette.TextDark,
                Location = new Point(6, 68),
                Size = new Size(700, 102)
            };

            var picInterior = new BufferedPanel
            {
                Size = new Size(500, 350),
                Location = new Point(10, 195),
                BackColor = ThemePalette.EspressoDark
            };
            picInterior.Paint += (s, e) =>
            {
                if (interiorImg != null)
                    AssetLoader.DrawImageCover(e.Graphics, interiorImg, new Rectangle(0, 0, picInterior.Width, picInterior.Height));
            };

            var lblStory = new Label
            {
                Text = "At CafeBrew, every roast begins with ethically sourced beans from partner highlands and a simple promise: to serve coffee that feels like home.\n\n" +
                       "From our signature Whisker Velvet Latte to plant-based Oat Milk Cortados and Swiss-water decaf pours, every cup is dialed in fresh to order.\n\n" +
                       "Our kitchen bakes artisanal pastries before sunrise each morning so your favorite drink always has its ideal companion.",
                Font = new Font("Segoe UI", 10.5f),
                ForeColor = ThemePalette.TextMuted,
                Location = new Point(550, 200),
                Size = new Size(510, 235)
            };

            var btnOrder = new RoundedButton
            {
                Text = "EXPLORE THE CAFEBREW MENU",
                Location = new Point(550, 455),
                Size = new Size(255, 44),
                CornerRadius = 8,
                NormalBackColor = ThemePalette.EspressoDark,
                HoverBackColor = ThemePalette.CaramelTitle,
                ForeColor = Color.White
            };
            btnOrder.Click += (s, e) => NavigateToMenu?.Invoke();

            _container.Controls.AddRange(new Control[] { lblTag, lblHeading, picInterior, lblStory, btnOrder });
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
            int baseY = Math.Max(24, (ClientSize.Height - _container.Height) / 3);
            _container.Location = new Point(
                Math.Max(24, (ClientSize.Width - _container.Width) / 2),
                baseY + AutoScrollPosition.Y);
            AutoScrollMinSize = new Size(0, baseY + _container.Height + 36);
        }
    }
}
