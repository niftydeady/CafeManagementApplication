using CafeApplication.Data;
using CafeApplication.Models;
using CafeApplication.UI;

namespace CafeApplication.Views
{
    public class MenuView : BasePageView
    {
        public event Action<MenuItemBase>? ItemAddedToCart;

        private readonly ICafeRepository _repository;
        private readonly Image? _bannerImg;
        private readonly Image? _coffeeCardArt;
        private List<MenuItemBase> _allItems;
        private string _activeFilter = "All";

        private BufferedPanel _contentCanvas = null!;
        private BufferedPanel _splitBanner = null!;
        private BufferedPanel _leftDark = null!;
        private CoverImagePanel _rightPhoto = null!;
        private BufferedPanel _filterHeader = null!;
        private Label _lblSectionTitle = null!;
        private BufferedFlowLayoutPanel _cardsFlow = null!;
        private readonly List<RoundedButton> _orderedFilterButtons = new();
        private readonly Dictionary<string, RoundedButton> _filterButtons = new();
        private readonly List<(MenuItemBase Item, Control Card)> _cardEntries = new();

        private bool _isLayingOut;
        private Size _lastLayoutViewport = Size.Empty;

        public MenuView(ICafeRepository repository) : base(ThemePalette.WarmCanvas)
        {
            _repository = repository;
            EnableVerticalAutoScroll();
            _bannerImg = AssetLoader.Load("warm-cafe-ambiance.jpg");
            _coffeeCardArt = AssetLoader.Load("menu_coffee_art.png");
            _allItems = _repository.GetMenuItems();

            InitializeLayout();

            Resize += (s, e) => LayoutMenuPage();
            HandleCreated += (s, e) => LayoutMenuPage(force: true);
        }

        public override void OnViewActivated()
        {
            base.OnViewActivated();
            LayoutMenuPage(force: true);
        }

        public void ReloadMenu()
        {
            using (RedrawHelper.SuspendRedraw(this))
            {
                _allItems = _repository.GetMenuItems();

                _cardsFlow.SuspendLayout();
                foreach (var (_, card) in _cardEntries)
                {
                    _cardsFlow.Controls.Remove(card);
                    card.Dispose();
                }
                _cardEntries.Clear();

                foreach (var item in _allItems)
                {
                    var card = CreateMenuCard(item);
                    bool matches = MatchesActiveFilter(item);
                    card.Visible = matches;
                    _cardEntries.Add((item, card));
                    _cardsFlow.Controls.Add(card);
                }
                _cardsFlow.ResumeLayout(false);

                LayoutMenuPage(force: true);
            }
        }

        public void ApplyFilter(string filter)
        {
            _activeFilter = string.IsNullOrWhiteSpace(filter) ? "All" : filter;

            using (RedrawHelper.SuspendRedraw(this))
            {
                UpdateFilterButtonStyles();

                _cardsFlow.SuspendLayout();
                foreach (var (item, card) in _cardEntries)
                {
                    card.Visible = MatchesActiveFilter(item);
                }
                _cardsFlow.ResumeLayout(false);

                ResetScroll();
                LayoutMenuPage(force: true);
            }
        }

        private bool MatchesActiveFilter(MenuItemBase item)
        {
            return _activeFilter.Equals("All", StringComparison.OrdinalIgnoreCase)
                || item.Category.Equals(_activeFilter, StringComparison.OrdinalIgnoreCase)
                || item.DietaryTag.Equals(_activeFilter, StringComparison.OrdinalIgnoreCase);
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

            _rightPhoto = new CoverImagePanel
            {
                Height = 260,
                BackColor = ThemePalette.EspressoDark,
                CoverImage = _bannerImg
            };

            _splitBanner.Controls.Add(_leftDark);
            _splitBanner.Controls.Add(_rightPhoto);

            _filterHeader = new BufferedPanel { Location = new Point(0, 260), Height = 84, BackColor = ThemePalette.WarmCanvas };

            _lblSectionTitle = new Label
            {
                Text = "But first, coffee.",
                Font = new Font("Georgia", 17f, FontStyle.Bold),
                ForeColor = ThemePalette.TextDark,
                Location = new Point(72, 26),
                Size = new Size(250, 34)
            };
            _filterHeader.Controls.Add(_lblSectionTitle);

            string[] filters = { "All", "Coffee", "Plant-based", "Decaf Available", "Beverages", "Food", "Desserts" };
            foreach (var f in filters)
            {
                int btnW = f switch
                {
                    "All" => 58,
                    "Food" => 74,
                    "Coffee" => 82,
                    "Desserts" => 92,
                    "Beverages" => 102,
                    "Plant-based" => 108,
                    _ => 128
                };
                var btn = new RoundedButton
                {
                    Text = f,
                    Size = new Size(btnW, 32),
                    CornerRadius = 16,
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

            _cardsFlow.SuspendLayout();
            foreach (var item in _allItems)
            {
                var card = CreateMenuCard(item);
                _cardEntries.Add((item, card));
                _cardsFlow.Controls.Add(card);
            }
            _cardsFlow.ResumeLayout(false);

            _contentCanvas.Controls.Add(_splitBanner);
            _contentCanvas.Controls.Add(_filterHeader);
            _contentCanvas.Controls.Add(_cardsFlow);
            Controls.Add(_contentCanvas);

            UpdateFilterButtonStyles();
        }

        private (int FilterHeaderH, int GridH, int TotalH) ComputeMetrics(int viewW, int cardCount)
        {
            int totalBtnW = _orderedFilterButtons.Sum(b => b.Width) + Math.Max(0, _orderedFilterButtons.Count - 1) * 8;
            bool twoRowHeader = viewW < totalBtnW + 390;
            int filterHeaderH = twoRowHeader ? 116 : 84;

            const int cardCellW = 295;
            const int cardCellH = 383;
            int usableGridW = Math.Max(cardCellW, viewW - 96);
            int cols = Math.Max(1, usableGridW / cardCellW);
            int rows = cardCount == 0 ? 1 : (int)Math.Ceiling((double)cardCount / cols);
            int gridH = rows * cardCellH + 74;
            int totalH = 260 + filterHeaderH + gridH;
            return (filterHeaderH, gridH, totalH);
        }

        private void LayoutMenuPage(bool force = false)
        {
            if (_isLayingOut || _contentCanvas == null || _splitBanner == null) return;
            if (ClientSize.Width < 200 || ClientSize.Height < 200) return;

            int cardCount = _cardEntries.Count(e => e.Card.Visible);
            int baseW = VerticalScroll.Visible
                ? ClientSize.Width + SystemInformation.VerticalScrollBarWidth
                : ClientSize.Width;

            var (_, _, candidateH) = ComputeMetrics(baseW, cardCount);
            bool needsVScroll = candidateH > ClientSize.Height;
            int viewW = needsVScroll
                ? Math.Max(200, baseW - SystemInformation.VerticalScrollBarWidth)
                : Math.Max(200, baseW);

            var viewport = new Size(viewW, ClientSize.Height);
            if (!force && viewport == _lastLayoutViewport) return;

            _isLayingOut = true;
            _lastLayoutViewport = viewport;

            try
            {
                SuspendLayout();
                _contentCanvas.SuspendLayout();

                _splitBanner.SetBounds(0, 0, viewW, 260);
                int leftW = (int)(viewW * 0.58);
                _leftDark.SetBounds(0, 0, leftW, 260);
                _rightPhoto.SetBounds(leftW, 0, viewW - leftW, 260);

                var (filterHeaderH, gridH, totalH) = ComputeMetrics(viewW, cardCount);
                _filterHeader.SetBounds(0, 260, viewW, filterHeaderH);

                int totalBtnW = _orderedFilterButtons.Sum(b => b.Width) + Math.Max(0, _orderedFilterButtons.Count - 1) * 8;
                int headerPadX = Math.Clamp((viewW - Math.Min(viewW - 48, 1200)) / 2, 28, 72);

                if (filterHeaderH > 84)
                {
                    _lblSectionTitle.Location = new Point(headerPadX, 16);
                    int fx = headerPadX;
                    int fy = 60;
                    foreach (var btn in _orderedFilterButtons)
                    {
                        if (fx + btn.Width > viewW - headerPadX && fx > headerPadX)
                        {
                            fx = headerPadX;
                            fy += 38;
                        }
                        btn.Location = new Point(fx, fy);
                        fx += btn.Width + 8;
                    }
                    int neededHeaderH = fy + 44;
                    if (neededHeaderH > filterHeaderH)
                    {
                        filterHeaderH = neededHeaderH;
                        _filterHeader.Height = filterHeaderH;
                        totalH = 260 + filterHeaderH + gridH;
                    }
                }
                else
                {
                    _lblSectionTitle.Location = new Point(headerPadX, 26);
                    int fx = Math.Max(_lblSectionTitle.Right + 16, viewW - totalBtnW - headerPadX);
                    foreach (var btn in _orderedFilterButtons)
                    {
                        btn.Location = new Point(fx, 26);
                        fx += btn.Width + 8;
                    }
                }

                const int cardCellW = 295;
                int usableGridW = Math.Max(cardCellW, viewW - 96);
                int cols = Math.Max(1, usableGridW / cardCellW);
                int usedCols = cardCount == 0 ? 1 : Math.Min(cardCount, cols);
                int sidePad = Math.Max(24, (viewW - Math.Max(usedCols, cols) * cardCellW) / 2);
                _cardsFlow.Padding = new Padding(sidePad, 10, Math.Max(16, sidePad - 12), 40);
                _cardsFlow.SetBounds(0, 260 + filterHeaderH, viewW, gridH);

                int maxScrollY = Math.Max(0, totalH - ClientSize.Height);
                int clampedScrollY = Math.Clamp(-AutoScrollPosition.Y, 0, maxScrollY);

                _contentCanvas.SetBounds(0, -clampedScrollY, viewW, totalH);
                AutoScrollMinSize = new Size(0, totalH);

                _contentCanvas.ResumeLayout(true);
                ResumeLayout(true);

                if (clampedScrollY != -AutoScrollPosition.Y)
                {
                    AutoScrollPosition = new Point(0, clampedScrollY);
                }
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

        private Control CreateMenuCard(MenuItemBase item)
        {
            var card = new RoundedPanel
            {
                Size = new Size(265, 355),
                CornerRadius = 14,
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

            var picCup = new BufferedPictureBox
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
                Size = new Size(165, 24),
                AutoEllipsis = true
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
                Size = new Size(122, 24),
                TextAlign = ContentAlignment.MiddleLeft
            };

            var btnAdd = new RoundedButton
            {
                Text = "ADD TO BAG +",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Location = new Point(140, 310),
                Size = new Size(110, 30),
                CornerRadius = 15,
                NormalBackColor = Color.White,
                HoverBackColor = ThemePalette.EspressoDark,
                BorderColor = ThemePalette.BorderSubtle,
                ForeColor = ThemePalette.CaramelTitle,
                HoverForeColor = Color.White
            };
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
