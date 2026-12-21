using CafeApplication.UI;

namespace CafeApplication.Views
{
    public class AboutView : BasePageView
    {
        public event Action? NavigateToMenu;
        private readonly BufferedPanel _container;
        private readonly Label _lblTag;
        private readonly Label _lblHeading;
        private readonly CoverImagePanel _picInterior;
        private readonly Label _lblStory;
        private readonly RoundedButton _btnOrder;

        public AboutView() : base(ThemePalette.CreamBg)
        {
            EnableVerticalAutoScroll();

            _container = new BufferedPanel { Size = new Size(1080, 620), BackColor = ThemePalette.CreamBg };
            var interiorImg = AssetLoader.Load("our_story.jpg") ?? AssetLoader.Load("warm-cafe-ambiance.jpg");

            _lblTag = new Label
            {
                Text = "ABOUT CAFEBREW",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = ThemePalette.CaramelTitle,
                Location = new Point(10, 40),
                Size = new Size(300, 22)
            };

            _lblHeading = new Label
            {
                Text = "Small-Batch Roasting.\nCrafted With Care & Warmth.",
                Font = new Font("Georgia", 28f, FontStyle.Bold),
                ForeColor = ThemePalette.TextDark,
                Location = new Point(6, 68),
                Size = new Size(700, 102)
            };

            _picInterior = new CoverImagePanel
            {
                Size = new Size(500, 350),
                Location = new Point(10, 195),
                CoverImage = interiorImg,
                CornerRadius = 14
            };

            _lblStory = new Label
            {
                Text = "At CafeBrew, every roast begins with ethically sourced beans from partner highlands and a simple promise: to serve coffee that feels like home.\n\n" +
                       "From our signature Whisker Velvet Latte to plant-based Oat Milk Cortados and Swiss-water decaf pours, every cup is dialed in fresh to order.\n\n" +
                       "Our kitchen bakes artisanal pastries before sunrise each morning so your favorite drink always has its ideal companion.",
                Font = new Font("Segoe UI", 10.5f),
                ForeColor = ThemePalette.TextMuted,
                Location = new Point(550, 200),
                Size = new Size(510, 235)
            };

            _btnOrder = new RoundedButton
            {
                Text = "EXPLORE THE CAFEBREW MENU",
                Location = new Point(550, 455),
                Size = new Size(260, 44),
                CornerRadius = 22,
                NormalBackColor = ThemePalette.EspressoDark,
                HoverBackColor = ThemePalette.CaramelTitle,
                ForeColor = Color.White
            };
            _btnOrder.Click += (s, e) => NavigateToMenu?.Invoke();

            _container.Controls.AddRange(new Control[] { _lblTag, _lblHeading, _picInterior, _lblStory, _btnOrder });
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

            int containerW = Math.Min(1080, Math.Max(560, ClientSize.Width - 48));
            int picW = Math.Clamp((int)(containerW * 0.46), 240, 500);
            int textX = 10 + picW + Math.Clamp(containerW / 28, 22, 40);
            int textW = Math.Max(220, containerW - textX - 10);

            _container.Size = new Size(containerW, 580);
            _lblHeading.Width = Math.Min(700, containerW - 16);
            _picInterior.SetBounds(10, 195, picW, 350);
            _lblStory.SetBounds(textX, 200, textW, 240);
            _btnOrder.Location = new Point(textX, 455);

            int baseY = Math.Max(24, (ClientSize.Height - _container.Height) / 3);
            int totalH = baseY + _container.Height + 36;
            int maxScrollY = Math.Max(0, totalH - ClientSize.Height);
            int scrollY = Math.Clamp(-AutoScrollPosition.Y, 0, maxScrollY);

            _container.Location = new Point(
                Math.Max(24, (ClientSize.Width - _container.Width) / 2),
                baseY - scrollY);
            AutoScrollMinSize = new Size(0, totalH);
        }
    }
}
