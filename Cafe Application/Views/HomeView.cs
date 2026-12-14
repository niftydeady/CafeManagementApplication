using CafeApplication.UI;

namespace CafeApplication.Views
{
    public class HomeView : BasePageView
    {
        public event Action<string>? NavigateToMenuCategory;
        public event Action? NavigateToAbout;

        private readonly Image? _heroImage;
        private readonly Image? _storyImage;
        private readonly Image? _leafArt;

        private BufferedPanel _contentCanvas = null!;
        private BufferedPanel _heroPanel = null!;
        private Label _lblHeroHeadline = null!;
        private Label _lblHeroSub = null!;
        private RoundedButton _btnHeroOrder = null!;
        private RoundedButton _btnHeroMore = null!;
        private Label _lblScrollCue = null!;

        private BufferedPanel _storyPanel = null!;
        private BufferedPanel _storyInner = null!;

        private BufferedPanel _explorePanel = null!;
        private Label _lblExplore = null!;
        private readonly List<PictureBox> _categoryCards = new();

        private BufferedPanel _footerBanner = null!;
        private BufferedPanel _footerInner = null!;
        private BufferedPanel _bottomBar = null!;

        private bool _isLayingOut;
        private Size _lastLayoutViewport = Size.Empty;

        public HomeView() : base(ThemePalette.CreamBg)
        {
            EnableVerticalAutoScroll();
            _heroImage = AssetLoader.Load("warm-cafe-ambiance.jpg");
            _storyImage = AssetLoader.Load("our_story.jpg") ?? _heroImage;
            _leafArt = AssetLoader.Load("NewsLeafDesign.png");

            InitializeLayout();
            Resize += (s, e) => LayoutSections();
            HandleCreated += (s, e) => LayoutSections();
        }

        public override void OnViewActivated()
        {
            base.OnViewActivated();
            LayoutSections(force: true);
        }

        private void InitializeLayout()
        {
            _contentCanvas = new BufferedPanel
            {
                Location = new Point(0, 0),
                BackColor = ThemePalette.CreamBg
            };

            _heroPanel = new BufferedPanel { Margin = new Padding(0), BackColor = ThemePalette.EspressoDark };
            _heroPanel.Paint += (s, e) =>
            {
                var rect = new Rectangle(0, 0, _heroPanel.Width, _heroPanel.Height);
                if (_heroImage != null)
                    AssetLoader.DrawImageCover(e.Graphics, _heroImage, rect);
                else
                    e.Graphics.Clear(ThemePalette.EspressoDark);

                using var overlay = new SolidBrush(Color.FromArgb(148, 18, 12, 9));
                e.Graphics.FillRectangle(overlay, rect);
            };

            _lblHeroHeadline = new Label
            {
                Text = "Craft in every cup,\nwarmth in every sip,\nmoments made to stay.",
                Font = new Font("Georgia", 34f, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Size = new Size(880, 195),
                TextAlign = ContentAlignment.MiddleCenter
            };

            _lblHeroSub = new Label
            {
                Text = "FRESHLY ROASTED, BREWED TO ORDER.",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(235, 226, 214),
                BackColor = Color.Transparent,
                Size = new Size(560, 28),
                TextAlign = ContentAlignment.MiddleCenter
            };

            _btnHeroOrder = new RoundedButton
            {
                Text = "ORDER NOW",
                Size = new Size(156, 44),
                CornerRadius = 8,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                NormalBackColor = ThemePalette.PillCream,
                HoverBackColor = Color.White,
                ForeColor = ThemePalette.TextDark
            };
            _btnHeroOrder.Click += (s, e) => NavigateToMenuCategory?.Invoke("All");

            _btnHeroMore = new RoundedButton
            {
                Text = "VIEW MORE",
                Size = new Size(156, 44),
                CornerRadius = 8,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                NormalBackColor = Color.FromArgb(95, 27, 20, 16),
                HoverBackColor = Color.FromArgb(165, 27, 20, 16),
                BorderColor = Color.FromArgb(215, 205, 192),
                BorderThickness = 1,
                ForeColor = Color.White
            };
            _btnHeroMore.Click += (s, e) => NavigateToAbout?.Invoke();

            _lblScrollCue = new Label
            {
                Text = "SCROLL TO EXPLORE  ↓",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(218, 206, 192),
                BackColor = Color.Transparent,
                Size = new Size(220, 26),
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand
            };
            _lblScrollCue.Click += (s, e) => ScrollToY(_heroPanel.Height);

            _heroPanel.Controls.AddRange(new Control[]
            {
                _lblHeroHeadline, _lblHeroSub, _btnHeroOrder, _btnHeroMore, _lblScrollCue
            });
            _contentCanvas.Controls.Add(_heroPanel);

            _storyPanel = new BufferedPanel { Height = 410, BackColor = ThemePalette.CreamBg };
            _storyInner = new BufferedPanel { Size = new Size(960, 310), BackColor = ThemePalette.CreamBg };

            var picStory = new BufferedPanel
            {
                Size = new Size(440, 290),
                Location = new Point(0, 10),
                BackColor = ThemePalette.EspressoDark
            };
            picStory.Paint += (s, e) =>
            {
                if (_storyImage != null)
                    AssetLoader.DrawImageCover(e.Graphics, _storyImage, new Rectangle(0, 0, picStory.Width, picStory.Height));
            };

            var lblStoryTag = new Label
            {
                Text = "OUR STORY",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = ThemePalette.CaramelTitle,
                Location = new Point(495, 22),
                Size = new Size(200, 22)
            };

            var lblStoryTitle = new Label
            {
                Text = "Crafted with care.\nShared with warmth",
                Font = new Font("Georgia", 22f, FontStyle.Bold),
                ForeColor = ThemePalette.TextDark,
                Location = new Point(492, 48),
                Size = new Size(450, 76)
            };

            var lblStoryBody = new Label
            {
                Text = "At CafeBrew, every roast begins with ethically sourced beans and a simple promise: to serve coffee that feels like home. Whether you're grabbing a morning espresso or lingering over fresh pastries, we brew every cup to slow down your day.",
                Font = new Font("Segoe UI", 10f),
                ForeColor = ThemePalette.TextMuted,
                Location = new Point(495, 134),
                Size = new Size(450, 86)
            };

            var btnLearnMore = new RoundedButton
            {
                Text = "LEARN MORE",
                Location = new Point(495, 234),
                Size = new Size(148, 42),
                CornerRadius = 6,
                NormalBackColor = ThemePalette.EspressoDark,
                HoverBackColor = ThemePalette.CaramelTitle,
                ForeColor = Color.White
            };
            btnLearnMore.Click += (s, e) => NavigateToAbout?.Invoke();

            _storyInner.Controls.AddRange(new Control[]
            {
                picStory, lblStoryTag, lblStoryTitle, lblStoryBody, btnLearnMore
            });
            _storyPanel.Controls.Add(_storyInner);
            _contentCanvas.Controls.Add(_storyPanel);

            _explorePanel = new BufferedPanel { Height = 410, BackColor = ThemePalette.WarmCanvas };

            _lblExplore = new Label
            {
                Text = "EXPLORE OUR MENU",
                Font = new Font("Segoe UI", 14.5f, FontStyle.Bold),
                ForeColor = ThemePalette.TextDark,
                Height = 40,
                Location = new Point(0, 34),
                TextAlign = ContentAlignment.MiddleCenter
            };
            _explorePanel.Controls.Add(_lblExplore);

            var categories = new[]
            {
                ("Beverages", "cat_beverages.jpg"),
                ("Food", "cat_food.jpg"),
                ("Desserts", "cat_desserts.jpg"),
                ("Coffee", "cat_coffee.jpg")
            };

            foreach (var (filterKey, imgFile) in categories)
            {
                string capturedKey = filterKey;
                var catCard = new PictureBox
                {
                    Size = new Size(220, 265),
                    SizeMode = PictureBoxSizeMode.StretchImage,
                    Image = AssetLoader.Load(imgFile) ?? _heroImage,
                    Cursor = Cursors.Hand
                };
                catCard.Click += (s, e) => NavigateToMenuCategory?.Invoke(capturedKey);
                _categoryCards.Add(catCard);
                _explorePanel.Controls.Add(catCard);
            }
            _contentCanvas.Controls.Add(_explorePanel);

            _footerBanner = new BufferedPanel { Height = 180, BackColor = ThemePalette.CreamBg };
            _footerInner = new BufferedPanel { Size = new Size(760, 180), BackColor = ThemePalette.CreamBg };
            _footerInner.Paint += (s, e) =>
            {
                if (_leafArt != null)
                    e.Graphics.DrawImage(_leafArt, 0, -15, 250, 210);
            };

            var lblNews = new Label
            {
                Text = "Stay brewed with CafeBrew updates & seasonal roasts",
                Font = new Font("Georgia", 13f, FontStyle.Bold),
                ForeColor = ThemePalette.TextDark,
                Location = new Point(280, 44),
                Size = new Size(480, 30)
            };
            var txtEmail = new TextBox
            {
                Location = new Point(280, 84),
                Size = new Size(280, 32),
                Font = new Font("Segoe UI", 10f),
                PlaceholderText = "Enter your email address..."
            };
            var btnSub = new RoundedButton
            {
                Text = "JOIN",
                Location = new Point(570, 83),
                Size = new Size(96, 32),
                CornerRadius = 6,
                NormalBackColor = ThemePalette.EspressoDark,
                HoverBackColor = ThemePalette.CaramelTitle,
                ForeColor = Color.White
            };
            btnSub.Click += (s, e) => MessageBox.Show("Thank you for subscribing to CafeBrew!", "CafeBrew");

            _footerInner.Controls.AddRange(new Control[] { lblNews, txtEmail, btnSub });
            _footerBanner.Controls.Add(_footerInner);
            _contentCanvas.Controls.Add(_footerBanner);

            _bottomBar = new BufferedPanel { Height = 52, BackColor = ThemePalette.EspressoDark };
            var lblCopy = new Label
            {
                Text = "© 2026 CafeBrew Coffee Co.  |  Craft in every cup, warmth in every sip.",
                ForeColor = Color.FromArgb(205, 196, 185),
                Font = new Font("Segoe UI", 9f),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };
            _bottomBar.Controls.Add(lblCopy);
            _contentCanvas.Controls.Add(_bottomBar);

            Controls.Add(_contentCanvas);
        }

        private void LayoutSections(bool force = false)
        {
            if (_isLayingOut || _contentCanvas == null || _heroPanel == null) return;
            if (ClientSize.Width < 200 || ClientSize.Height < 200) return;

            int effectiveW = VerticalScroll.Visible
                ? ClientSize.Width
                : Math.Max(200, ClientSize.Width - SystemInformation.VerticalScrollBarWidth);
            int effectiveH = ClientSize.Height;

            var viewport = new Size(effectiveW, effectiveH);
            if (!force && viewport == _lastLayoutViewport) return;

            _isLayingOut = true;
            _lastLayoutViewport = viewport;

            try
            {
                int savedScrollY = -AutoScrollPosition.Y;

                SuspendLayout();
                _contentCanvas.SuspendLayout();

                int viewW = effectiveW;
                int viewH = Math.Max(520, effectiveH);

                int y = 0;
                _heroPanel.SetBounds(0, y, viewW, viewH);

                int centerX = viewW / 2;
                int contentCenterY = Math.Max(90, (viewH - 310) / 2);

                _lblHeroHeadline.Location = new Point(centerX - _lblHeroHeadline.Width / 2, contentCenterY);
                _lblHeroSub.Location = new Point(centerX - _lblHeroSub.Width / 2, _lblHeroHeadline.Bottom + 10);
                _btnHeroOrder.Location = new Point(centerX - _btnHeroOrder.Width - 10, _lblHeroSub.Bottom + 26);
                _btnHeroMore.Location = new Point(centerX + 10, _lblHeroSub.Bottom + 26);
                _lblScrollCue.Location = new Point(centerX - _lblScrollCue.Width / 2, viewH - 46);
                y += _heroPanel.Height;

                _storyPanel.SetBounds(0, y, viewW, 410);
                _storyInner.Location = new Point(Math.Max(24, (viewW - _storyInner.Width) / 2), 50);
                y += _storyPanel.Height;

                _explorePanel.SetBounds(0, y, viewW, 410);
                _lblExplore.SetBounds(0, 34, viewW, 40);
                int cardW = 220, gap = 26;
                int totalCardsW = _categoryCards.Count * cardW + Math.Max(0, _categoryCards.Count - 1) * gap;
                int startX = Math.Max(24, (viewW - totalCardsW) / 2);
                for (int i = 0; i < _categoryCards.Count; i++)
                {
                    _categoryCards[i].Location = new Point(startX + i * (cardW + gap), 96);
                }
                y += _explorePanel.Height;

                _footerBanner.SetBounds(0, y, viewW, 180);
                _footerInner.Location = new Point(Math.Max(24, (viewW - _footerInner.Width) / 2), 0);
                y += _footerBanner.Height;

                _bottomBar.SetBounds(0, y, viewW, 52);
                y += _bottomBar.Height;

                _contentCanvas.SetBounds(0, -savedScrollY, viewW, y);
                AutoScrollMinSize = new Size(0, y);

                _contentCanvas.ResumeLayout(true);
                ResumeLayout(true);

                _heroPanel.Invalidate();
            }
            finally
            {
                _isLayingOut = false;
            }
        }
    }
}
