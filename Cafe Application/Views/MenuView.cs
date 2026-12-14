using CafeApplication.Data;
using CafeApplication.Models;
using CafeApplication.UI;

namespace CafeApplication.Views
{
    public class MenuView : BasePageView
    {
        public event Action<MenuItemBase>? ItemAddedToCart;

        private readonly Image? _bannerImg;
        private readonly Image? _coffeeCardArt;
        private readonly List<MenuItemBase> _allItems;
        private string _activeFilter = "All";

        private BufferedPanel _contentCanvas = null!;
        private BufferedPanel _splitBanner = null!;
        private BufferedPanel _leftDark = null!;
        private BufferedPanel _rightPhoto = null!;
        private BufferedPanel _filterHeader = null!;
        private BufferedFlowLayoutPanel _cardsFlow = null!;
        private readonly List<RoundedButton> _orderedFilterButtons = new();
        private readonly Dictionary<string, RoundedButton> _filterButtons = new();

        private bool _isLayingOut;
        private int _lastLayoutWidth;

        public MenuView(ICafeRepository repository) : base(ThemePalette.WarmCanvas)
        {
            EnableVerticalAutoScroll();
            _bannerImg = AssetLoader.Load("warm-cafe-ambiance.jpg");
            _coffeeCardArt = AssetLoader.Load("menu_coffee_art.png");
            _allItems = repository.GetMenuItems();

            InitializeLayout();
            RenderCards();

            Resize += (s, e) => LayoutMenuPage();
            HandleCreated += (s, e) => LayoutMenuPage(force: true);
        }

        public override void OnViewActivated()
        {
            base.OnViewActivated();
            LayoutMenuPage(force: true);
        }

        public void ApplyFilter(string filter)
        {
            _activeFilter = string.IsNullOrWhiteSpace(filter) ? "All" : filter;
            UpdateFilterButtonStyles();
            RenderCards();
            ResetScroll();
            LayoutMenuPage(force: true);
        }

        private void InitializeLayout()
        {
            _contentCanvas = new BufferedPanel
            {
                Location = new Point(0, 0),
                BackColor = ThemePalette.WarmCanvas
            };

            _splitBanner = new BufferedPanel { Location = new Point(0, 0), Height = 260, BackColor = ThemePalette.EspressoDark };
            _leftDark = new BufferedPanel { Location = new Point(0, 0), Height = 260, BackColor = ThemePalette.EspressoDark };

            var lblTopTag = new Label
            {
                Text = "CRAFTED WITH CARE, SERVED WITH LOVE",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(215, 198, 175),
                Location = new Point(56, 28),
                Size = new Size(400, 20)
            };

            var lblHero = new Label
            {
                Text = "Craft in every cup,\nwarmth in every sip,\nmoments made to stay.",
                Font = new Font("Georgia", 23f, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(52, 54),
                Size = new Size(600, 122)
            };

            var lblSub = new Label
            {
                Text = "FRESHLY ROASTED, BREWED TO ORDER.",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(195, 184, 170),
                Location = new Point(56, 180),
                Size = new Size(340, 18)
            };

            var lblMenuTag = new Label
            {
                Text = "————  THE CAFEBREW MENU",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(215, 192, 162),
                Location = new Point(56, 212),
                Size = new Size(300, 20)
            };

            _leftDark.Controls.AddRange(new Control[] { lblTopTag, lblHero, lblSub, lblMenuTag });

            _rightPhoto = new BufferedPanel
            {
                Height = 260,
                BackColor = ThemePalette.EspressoDark
            };
            _rightPhoto.Paint += (s, e) =>
            {
                if (_bannerImg != null)
                    AssetLoader.DrawImageCover(e.Graphics, _bannerImg, new Rectangle(0, 0, _rightPhoto.Width, _rightPhoto.Height));
            };

            _splitBanner.Controls.Add(_leftDark);
            _splitBanner.Controls.Add(_rightPhoto);

            _filterHeader = new BufferedPanel { Location = new Point(0, 260), Height = 84, BackColor = ThemePalette.WarmCanvas };

            var lblSectionTitle = new Label
            {
                Text = "But first, coffee.",
                Font = new Font("Georgia", 17f, FontStyle.Bold),
                ForeColor = ThemePalette.TextDark,
                Location = new Point(72, 26),
                Size = new Size(280, 34)
            };
            _filterHeader.Controls.Add(lblSectionTitle);

            string[] filters = { "All", "Plant-based", "Decaf Available", "Beverages", "Food", "Desserts" };
            foreach (var f in filters)
            {
                int btnW = f.Length > 10 ? 128 : (f == "All" ? 56 : 104);
                var btn = new RoundedButton
                {
                    Text = f,
                    Size = new Size(btnW, 32),
                    CornerRadius = 6,
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
                };
                string captured = f;
                btn.Click += (s, e) => ApplyFilter(captured);
                _filterButtons[f] = btn;
                _orderedFilterButtons.Add(btn);
                _filterHeader.Controls.Add(btn);
            }

            _cardsFlow = new BufferedFlowLayoutPanel
            {
                Location = new Point(0, 344),
                AutoScroll = false,
                WrapContents = true,
                Padding = new Padding(60, 10, 60, 40),
                BackColor = ThemePalette.WarmCanvas
            };

            _contentCanvas.Controls.Add(_splitBanner);
            _contentCanvas.Controls.Add(_filterHeader);
            _contentCanvas.Controls.Add(_cardsFlow);
            Controls.Add(_contentCanvas);

            UpdateFilterButtonStyles();
        }

        private void LayoutMenuPage(bool force = false)
        {
            if (_isLayingOut || _contentCanvas == null || _splitBanner == null) return;
            if (ClientSize.Width < 200) return;

            int viewW = VerticalScroll.Visible
                ? ClientSize.Width
                : Math.Max(200, ClientSize.Width - SystemInformation.VerticalScrollBarWidth);

            if (!force && viewW == _lastLayoutWidth) return;

            _isLayingOut = true;
            _lastLayoutWidth = viewW;

            try
            {
                int savedScrollY = -AutoScrollPosition.Y;

                SuspendLayout();
                _contentCanvas.SuspendLayout();

                _splitBanner.SetBounds(0, 0, viewW, 260);
                int leftW = (int)(viewW * 0.58);
                _leftDark.SetBounds(0, 0, leftW, 260);
                _rightPhoto.SetBounds(leftW, 0, viewW - leftW, 260);
                _rightPhoto.Invalidate();

                _filterHeader.SetBounds(0, 260, viewW, 84);
                int totalBtnW = _orderedFilterButtons.Sum(b => b.Width) + (_orderedFilterButtons.Count - 1) * 8;
                int fx = Math.Max(350, viewW - totalBtnW - 72);
                foreach (var btn in _orderedFilterButtons)
                {
                    btn.Location = new Point(fx, 26);
                    fx += btn.Width + 8;
                }

                int cardCount = _cardsFlow.Controls.Count;
                const int cardCellW = 295;
                const int cardCellH = 383;
                int usableGridW = Math.Max(cardCellW, viewW - _cardsFlow.Padding.Horizontal);
                int cols = Math.Max(1, usableGridW / cardCellW);
                int rows = cardCount == 0 ? 1 : (int)Math.Ceiling((double)cardCount / cols);
                int gridH = rows * cardCellH + _cardsFlow.Padding.Vertical + 24;

                int usedRowW = Math.Min(cardCount == 0 ? 1 : cardCount, cols) * cardCellW;
                int sidePad = Math.Max(48, (viewW - Math.Max(usedRowW, cols * cardCellW)) / 2);
                _cardsFlow.Padding = new Padding(sidePad, 10, Math.Max(24, sidePad - 12), 40);
                _cardsFlow.SetBounds(0, 344, viewW, gridH);

                int totalH = 344 + gridH;
                _contentCanvas.SetBounds(0, -savedScrollY, viewW, totalH);
                AutoScrollMinSize = new Size(0, totalH);

                _contentCanvas.ResumeLayout(true);
                ResumeLayout(true);
            }
            finally
            {
                _isLayingOut = false;
            }
        }

        private void UpdateFilterButtonStyles()
        {
            foreach (var kv in _filterButtons)
            {
                bool active = kv.Key.Equals(_activeFilter, StringComparison.OrdinalIgnoreCase);
                kv.Value.NormalBackColor = active ? ThemePalette.EspressoDark : Color.White;
                kv.Value.HoverBackColor = active ? ThemePalette.CaramelTitle : ThemePalette.CreamBg;
                kv.Value.ForeColor = active ? Color.White : ThemePalette.TextDark;
                kv.Value.BorderColor = active ? ThemePalette.EspressoDark : ThemePalette.BorderSubtle;
                kv.Value.Invalidate();
            }
        }

        private void RenderCards()
        {
            _cardsFlow.SuspendLayout();

            while (_cardsFlow.Controls.Count > 0)
            {
                var old = _cardsFlow.Controls[0];
                _cardsFlow.Controls.RemoveAt(0);
                old.Dispose();
            }

            IEnumerable<MenuItemBase> filtered = _allItems;
            if (!_activeFilter.Equals("All", StringComparison.OrdinalIgnoreCase))
            {
                filtered = _allItems.Where(m =>
                    m.Category.Equals(_activeFilter, StringComparison.OrdinalIgnoreCase) ||
                    m.DietaryTag.Equals(_activeFilter, StringComparison.OrdinalIgnoreCase));
            }

            foreach (var item in filtered)
            {
                _cardsFlow.Controls.Add(CreateMenuCard(item));
            }

            _cardsFlow.ResumeLayout(true);
        }

        private Control CreateMenuCard(MenuItemBase item)
        {
            var card = new RoundedPanel
            {
                Size = new Size(265, 355),
                CornerRadius = 12,
                FillColor = Color.White,
                BorderColor = ThemePalette.BorderSubtle,
                BorderThickness = 1,
                Margin = new Padding(12, 10, 18, 18)
            };

            if (!string.IsNullOrWhiteSpace(item.Badge))
            {
                var lblBadge = new Label
                {
                    Text = item.Badge,
                    Font = new Font("Segoe UI", 7.2f, FontStyle.Bold),
                    ForeColor = ThemePalette.TextMuted,
                    Location = new Point(16, 12),
                    Size = new Size(140, 18)
                };
                card.Controls.Add(lblBadge);
            }

            var picCup = new PictureBox
            {
                Location = new Point(22, 34),
                Size = new Size(220, 158),
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = GetCategoryImage(item.Category),
                BackColor = Color.White
            };

            var lblName = new Label
            {
                Text = item.Name,
                Font = new Font("Georgia", 10.5f, FontStyle.Bold),
                ForeColor = ThemePalette.TextDark,
                Location = new Point(16, 202),
                Size = new Size(165, 24)
            };

            var lblPrice = new Label
            {
                Text = item.GetDisplayPrice(),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = ThemePalette.TextDark,
                Location = new Point(178, 202),
                Size = new Size(72, 24),
                TextAlign = ContentAlignment.MiddleRight
            };

            var lblDesc = new Label
            {
                Text = item.Description,
                Font = new Font("Segoe UI", 8.2f),
                ForeColor = ThemePalette.TextMuted,
                Location = new Point(16, 230),
                Size = new Size(232, 48)
            };

            var lblPrep = new Label
            {
                Text = item.GetPreparationNote(),
                Font = new Font("Segoe UI", 7.5f, FontStyle.Italic),
                ForeColor = ThemePalette.CaramelTitle,
                Location = new Point(16, 280),
                Size = new Size(232, 18)
            };

            var divider = new Panel
            {
                Location = new Point(16, 302),
                Size = new Size(232, 1),
                BackColor = ThemePalette.BorderSubtle
            };

            var lblTag = new Label
            {
                Text = item.DietaryTag,
                Font = new Font("Segoe UI", 8f),
                ForeColor = ThemePalette.TextMuted,
                Location = new Point(16, 313),
                Size = new Size(125, 24),
                TextAlign = ContentAlignment.MiddleLeft
            };

            var btnAdd = new RoundedButton
            {
                Text = "ADD TO BAG +",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Location = new Point(144, 310),
                Size = new Size(106, 28),
                CornerRadius = 6,
                NormalBackColor = Color.White,
                HoverBackColor = ThemePalette.EspressoDark,
                BorderColor = ThemePalette.BorderSubtle,
                ForeColor = ThemePalette.CaramelTitle
            };
            btnAdd.MouseEnter += (s, e) => btnAdd.ForeColor = Color.White;
            btnAdd.MouseLeave += (s, e) => btnAdd.ForeColor = ThemePalette.CaramelTitle;
            btnAdd.Click += (s, e) => ItemAddedToCart?.Invoke(item);

            card.Controls.AddRange(new Control[]
            {
                picCup, lblName, lblPrice, lblDesc, lblPrep, divider, lblTag, btnAdd
            });

            return card;
        }

        private Image? GetCategoryImage(string category) => category.Trim().ToLowerInvariant() switch
        {
            "beverages" => AssetLoader.Load("cat_beverages.jpg") ?? _coffeeCardArt,
            "food" => AssetLoader.Load("cat_food.jpg") ?? _coffeeCardArt,
            "desserts" => AssetLoader.Load("cat_desserts.jpg") ?? _coffeeCardArt,
            _ => _coffeeCardArt
        };
    }
}
