using CafeApplication.Data;
using CafeApplication.Models;
using CafeApplication.UI;
using CafeApplication.Views;

namespace CafeApplication.Forms
{
    public class MainForm : Form
    {
        private CafeUserBase _currentUser;
        private readonly ICafeRepository _repository;
        private readonly ShoppingCart _cart = new();

        private BufferedPanel _navbar = null!;
        private BufferedPanel _contentHost = null!;
        private CartPanel _cartPanel = null!;
        private RoundedBadge _lblBagBadge = null!;
        private Label _lblUserStatus = null!;
        private RoundedButton _btnChangeAccount = null!;
        private RoundedButton _btnOrderNow = null!;
        private BufferedPictureBox _picBag = null!;
        private RoundedButton _btnMinimize = null!;
        private RoundedButton _btnFullScreen = null!;
        private RoundedButton _btnExit = null!;

        private readonly List<Label> _orderedNavLinks = new();
        private readonly Dictionary<string, Label> _navLinks = new();
        private readonly Dictionary<string, BasePageView> _pageCache = new();
        private BasePageView? _activeView;
        private string _activePageKey = string.Empty;

        private readonly Font _navFontNormal = new("Segoe UI", 8.5f, FontStyle.Bold);
        private readonly Font _navFontActive = new("Segoe UI", 8.5f, FontStyle.Bold | FontStyle.Underline);

        private Point _dragStart;
        private bool _isFullScreen = true;

        public MainForm(CafeUserBase authenticatedUser, ICafeRepository repository)
        {
            _currentUser = authenticatedUser;
            _repository = repository;
            _cart.CartChanged += UpdateBagBadge;

            Text = "CafeBrew — Cafe Management & Ordering System";
            MinimumSize = new Size(1100, 680);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            BackColor = ThemePalette.CreamBg;
            DoubleBuffered = true;
            KeyPreview = true;

            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.F11)
                {
                    ToggleFullScreen();
                    e.Handled = true;
                }
            };

            InitializeShell();
            SyncUserSessionUi();

            Shown += (s, e) =>
            {
                using (RedrawHelper.SuspendRedraw(this))
                {
                    LayoutNavbar();
                    _activeView?.OnViewActivated();
                }
            };

            ShowPage(_currentUser.IsAdmin ? "ADMIN" : "HOME");
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _navFontNormal.Dispose();
            _navFontActive.Dispose();
            base.OnFormClosed(e);
        }

        private void ToggleFullScreen()
        {
            using (RedrawHelper.SuspendRedraw(this))
            {
                _isFullScreen = !_isFullScreen;
                if (_isFullScreen)
                {
                    FormBorderStyle = FormBorderStyle.None;
                    WindowState = FormWindowState.Maximized;
                    _btnFullScreen.Text = "❐";
                }
                else
                {
                    WindowState = FormWindowState.Normal;
                    FormBorderStyle = FormBorderStyle.None;
                    Size = new Size(1360, 820);
                    CenterToScreen();
                    _btnFullScreen.Text = "□";
                }
                LayoutNavbar();
                _activeView?.OnViewActivated();
            }
        }

        private void InitializeShell()
        {
            _navbar = new BufferedPanel { Dock = DockStyle.Top, Height = 64, BackColor = ThemePalette.EspressoDark };
            _navbar.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left && WindowState == FormWindowState.Normal)
                    _dragStart = e.Location;
            };
            _navbar.MouseMove += (s, e) =>
            {
                if (e.Button == MouseButtons.Left && WindowState == FormWindowState.Normal)
                    Location = new Point(Left + e.X - _dragStart.X, Top + e.Y - _dragStart.Y);
            };
            _navbar.DoubleClick += (s, e) => ToggleFullScreen();
            _navbar.Resize += (s, e) => LayoutNavbar();

            var picLogo = new BufferedPictureBox
            {
                Size = new Size(34, 34),
                Location = new Point(26, 15),
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = AssetLoader.Load("cup_logo.png"),
                BackColor = ThemePalette.EspressoDark,
                Cursor = Cursors.Hand
            };
            picLogo.Click += (s, e) => ShowPage(_currentUser.IsAdmin ? "ADMIN" : "HOME");

            var lblBrand = new Label
            {
                Text = "CafeBrew",
                Font = new Font("Georgia", 13.5f, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(66, 16),
                Size = new Size(120, 32),
                TextAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.Hand
            };
            lblBrand.Click += (s, e) => ShowPage(_currentUser.IsAdmin ? "ADMIN" : "HOME");

            _navbar.Controls.Add(picLogo);
            _navbar.Controls.Add(lblBrand);

            string[] links = { "HOME", "ABOUT US", "MENU", "LOCATIONS", "CONTACT", "ADMIN DASHBOARD" };
            foreach (var linkText in links)
            {
                string key = linkText == "ADMIN DASHBOARD" ? "ADMIN" : linkText;
                int w = linkText == "ADMIN DASHBOARD" ? 148 : linkText.Length * 8 + 20;
                var lbl = new Label
                {
                    Text = linkText,
                    Font = _navFontNormal,
                    ForeColor = key == "ADMIN" ? Color.FromArgb(245, 206, 146) : Color.FromArgb(228, 220, 210),
                    Size = new Size(w, 28),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Cursor = Cursors.Hand
                };
                lbl.Click += (s, e) => ShowPage(key);
                _navLinks[key] = lbl;
                _orderedNavLinks.Add(lbl);
                _navbar.Controls.Add(lbl);
            }

            _lblUserStatus = new Label
            {
                Text = _currentUser.GetNavbarLabel(),
                Font = _navFontNormal,
                ForeColor = Color.FromArgb(228, 212, 188),
                Size = new Size(135, 28),
                TextAlign = ContentAlignment.MiddleRight,
                Cursor = Cursors.Hand
            };
            _lblUserStatus.Click += (s, e) =>
            {
                if (!_currentUser.IsRegisteredMember)
                {
                    SwitchAccount();
                }
                else
                {
                    ShowPage("ORDERS");
                }
            };

            _btnChangeAccount = new RoundedButton
            {
                Text = "Change Account",
                Font = _navFontNormal,
                Size = new Size(118, 30),
                CornerRadius = 15,
                NormalBackColor = Color.FromArgb(56, 44, 36),
                HoverBackColor = ThemePalette.CaramelTitle,
                ForeColor = ThemePalette.PillCream
            };
            _btnChangeAccount.Click += (s, e) => SwitchAccount();

            _btnOrderNow = new RoundedButton
            {
                Text = "ORDER NOW",
                Font = _navFontNormal,
                Size = new Size(112, 32),
                CornerRadius = 16,
                NormalBackColor = ThemePalette.PillCream,
                HoverBackColor = Color.White,
                ForeColor = ThemePalette.TextDark
            };
            _btnOrderNow.Click += (s, e) => ShowPage("MENU");

            _picBag = new BufferedPictureBox
            {
                Size = new Size(26, 26),
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = AssetLoader.Load("bag_white.png"),
                BackColor = ThemePalette.EspressoDark,
                Cursor = Cursors.Hand
            };
            _picBag.Click += (s, e) => ToggleCart();

            _lblBagBadge = new RoundedBadge
            {
                Text = "0",
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                ForeColor = ThemePalette.EspressoDark,
                FillColor = ThemePalette.PillCream,
                Size = new Size(20, 20)
            };
            _lblBagBadge.Click += (s, e) => ToggleCart();

            _btnMinimize = new RoundedButton
            {
                Text = "—",
                Font = _navFontNormal,
                Size = new Size(32, 28),
                CornerRadius = 14,
                NormalBackColor = Color.FromArgb(56, 44, 36),
                HoverBackColor = Color.FromArgb(84, 67, 55),
                ForeColor = Color.White
            };
            _btnMinimize.Click += (s, e) => WindowState = FormWindowState.Minimized;

            _btnFullScreen = new RoundedButton
            {
                Text = "❐",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Size = new Size(32, 28),
                CornerRadius = 14,
                NormalBackColor = Color.FromArgb(56, 44, 36),
                HoverBackColor = Color.FromArgb(84, 67, 55),
                ForeColor = Color.White
            };
            _btnFullScreen.Click += (s, e) => ToggleFullScreen();

            _btnExit = new RoundedButton
            {
                Text = "Exit  ✕",
                Font = _navFontNormal,
                Size = new Size(70, 28),
                CornerRadius = 14,
                NormalBackColor = ThemePalette.PillCream,
                HoverBackColor = Color.FromArgb(225, 190, 185),
                ForeColor = ThemePalette.TextDark
            };
            _btnExit.Click += (s, e) => Application.Exit();

            _navbar.Controls.AddRange(new Control[]
            {
                _lblUserStatus, _btnChangeAccount, _btnOrderNow, _picBag, _lblBagBadge, _btnMinimize, _btnFullScreen, _btnExit
            });
            _lblBagBadge.BringToFront();

            _contentHost = new BufferedPanel { Dock = DockStyle.Fill, BackColor = ThemePalette.CreamBg };
            _cartPanel = new CartPanel(_cart);
            _cartPanel.CheckoutRequested += OpenCheckout;
            _cartPanel.CloseRequested += () =>
            {
                using (RedrawHelper.SuspendRedraw(this))
                {
                    PerformLayout();
                    _activeView?.OnViewActivated();
                }
            };

            Controls.Add(_contentHost);
            Controls.Add(_cartPanel);
            Controls.Add(_navbar);

            LayoutNavbar();
        }

        private void SyncUserSessionUi()
        {
            bool isAdmin = _currentUser.IsAdmin;

            foreach (var kv in _navLinks)
            {
                kv.Value.Visible = isAdmin ? kv.Key == "ADMIN" : kv.Key != "ADMIN";
            }

            _lblUserStatus.Visible = !isAdmin && _currentUser.IsRegisteredMember;
            _lblUserStatus.Text = _currentUser.GetNavbarLabel();
            _lblUserStatus.Width = Math.Clamp(TextRenderer.MeasureText(_lblUserStatus.Text, _navFontNormal).Width + 12, 82, 138);

            _btnChangeAccount.Text = (!isAdmin && !_currentUser.IsRegisteredMember) ? "Sign In" : "Change Account";
            _btnChangeAccount.Visible = true;

            _btnOrderNow.Visible = !isAdmin;
            _picBag.Visible = !isAdmin;
            _lblBagBadge.Visible = !isAdmin;

            if (isAdmin && _cartPanel.Visible)
            {
                _cartPanel.Visible = false;
            }

            if (_pageCache.TryGetValue("ORDERS", out var ordersPage) && ordersPage is OrderHistoryView historyView)
            {
                historyView.UpdateUser(_currentUser);
            }
            if (_pageCache.TryGetValue("ADMIN", out var adminPage) && adminPage is AdminView adminView)
            {
                adminView.UpdateUser(_currentUser);
            }

            LayoutNavbar();
        }

        private void SwitchAccount()
        {
            using var login = new LoginForm(_repository);
            if (login.ShowDialog(this) == DialogResult.OK)
            {
                _currentUser = login.AuthenticatedUser;
                SyncUserSessionUi();
                ShowPage(_currentUser.IsAdmin ? "ADMIN" : "HOME");
            }
        }

        private void LayoutNavbar()
        {
            if (_navbar == null || _btnExit == null) return;

            int w = _navbar.ClientSize.Width;
            int right = w - 20;

            _btnExit.Location = new Point(right - _btnExit.Width, 18);
            right -= _btnExit.Width + 6;

            _btnFullScreen.Location = new Point(right - _btnFullScreen.Width, 18);
            right -= _btnFullScreen.Width + 6;

            _btnMinimize.Location = new Point(right - _btnMinimize.Width, 18);
            right -= _btnMinimize.Width + 14;

            if (_picBag.Visible)
            {
                _picBag.Location = new Point(right - _picBag.Width - 10, 19);
                _lblBagBadge.Location = new Point(_picBag.Right - 7, 11);
                right = _picBag.Left - 12;
            }

            if (_btnOrderNow.Visible)
            {
                _btnOrderNow.Location = new Point(right - _btnOrderNow.Width, 16);
                right = _btnOrderNow.Left - 10;
            }

            _btnChangeAccount.Location = new Point(right - _btnChangeAccount.Width, 17);
            right = _btnChangeAccount.Left - 10;

            if (_lblUserStatus.Visible)
            {
                _lblUserStatus.Location = new Point(right - _lblUserStatus.Width, 18);
                right = _lblUserStatus.Left - 12;
            }

            var visibleLinks = _orderedNavLinks.Where(l => l.Visible).ToList();
            int navGap = 8;
            int totalLinksW = visibleLinks.Sum(l => l.Width) + Math.Max(0, visibleLinks.Count - 1) * navGap;
            int minLeft = 195;
            int maxRight = right;
            int startX = Math.Max(minLeft, (w - totalLinksW) / 2);
            if (startX + totalLinksW > maxRight)
                startX = Math.Max(minLeft, maxRight - totalLinksW);

            int nx = startX;
            foreach (var lbl in visibleLinks)
            {
                lbl.Location = new Point(nx, 18);
                nx += lbl.Width + navGap;
            }
        }

        private BasePageView GetOrCreateView(string pageKey)
        {
            if (_pageCache.TryGetValue(pageKey, out var cached))
                return cached;

            BasePageView view = pageKey switch
            {
                "HOME" => CreateHomeView(),
                "MENU" => CreateMenuView(),
                "ABOUT US" => CreateAboutView(),
                "LOCATIONS" => new LocationsView(),
                "CONTACT" => new ContactView(),
                "ORDERS" => CreateOrderHistoryView(),
                "ADMIN" => CreateAdminView(),
                _ => CreateHomeView()
            };

            view.Dock = DockStyle.Fill;
            view.Visible = false;
            _pageCache[pageKey] = view;
            _contentHost.Controls.Add(view);
            return view;
        }

        private void ShowPage(string pageKey, string? menuFilter = null)
        {
            if (_currentUser.IsAdmin)
            {
                pageKey = "ADMIN";
            }
            else if (pageKey == "ADMIN")
            {
                pageKey = "HOME";
            }

            using (RedrawHelper.SuspendRedraw(this))
            {
                foreach (var kv in _navLinks)
                {
                    bool isActive = kv.Key == pageKey;
                    if (kv.Key == "ADMIN")
                    {
                        kv.Value.ForeColor = isActive ? Color.White : Color.FromArgb(245, 206, 146);
                    }
                    else
                    {
                        kv.Value.ForeColor = isActive ? Color.White : Color.FromArgb(195, 186, 175);
                    }
                    kv.Value.Font = isActive ? _navFontActive : _navFontNormal;
                }

                bool isSamePage = _activePageKey == pageKey && _activeView != null;
                var targetView = GetOrCreateView(pageKey);

                _contentHost.SuspendLayout();
                try
                {
                    if (!isSamePage)
                    {
                        targetView.Visible = true;
                        targetView.BringToFront();

                        if (_activeView != null && _activeView != targetView)
                        {
                            _activeView.Visible = false;
                        }
                    }

                    _activeView = targetView;
                    _activePageKey = pageKey;
                }
                finally
                {
                    _contentHost.ResumeLayout(true);
                }

                if (targetView is MenuView menuView)
                {
                    if (!string.IsNullOrWhiteSpace(menuFilter))
                        menuView.ApplyFilter(menuFilter);
                    else if (!isSamePage)
                        menuView.ResetScroll();
                }
                else
                {
                    targetView.ResetScroll();
                }

                targetView.OnViewActivated();
                ActiveControl = null;
            }
        }

        private HomeView CreateHomeView()
        {
            var home = new HomeView();
            home.NavigateToMenuCategory += cat => ShowPage("MENU", cat);
            home.NavigateToAbout += () => ShowPage("ABOUT US");
            return home;
        }

        private MenuView CreateMenuView()
        {
            var menu = new MenuView(_repository);
            menu.ItemAddedToCart += item =>
            {
                using (RedrawHelper.SuspendRedraw(this))
                {
                    _cart.AddItem(item);
                    if (!_cartPanel.Visible)
                    {
                        _cartPanel.Visible = true;
                        PerformLayout();
                        _activeView?.OnViewActivated();
                    }
                }
            };
            return menu;
        }

        private AboutView CreateAboutView()
        {
            var about = new AboutView();
            about.NavigateToMenu += () => ShowPage("MENU");
            return about;
        }

        private OrderHistoryView CreateOrderHistoryView()
        {
            var history = new OrderHistoryView(_currentUser, _repository);
            history.SwitchAccountRequested += SwitchAccount;
            return history;
        }

        private AdminView CreateAdminView()
        {
            var admin = new AdminView(_currentUser, _repository);
            admin.MenuDataChanged += () =>
            {
                if (_pageCache.TryGetValue("MENU", out var menuPage) && menuPage is MenuView menuView)
                {
                    menuView.ReloadMenu();
                }
            };
            admin.SwitchAccountRequested += SwitchAccount;
            return admin;
        }

        private void ToggleCart()
        {
            if (_currentUser.IsAdmin) return;

            using (RedrawHelper.SuspendRedraw(this))
            {
                _cartPanel.RefreshCart();
                _cartPanel.Visible = !_cartPanel.Visible;
                PerformLayout();
                _activeView?.OnViewActivated();
            }
        }

        private void UpdateBagBadge()
        {
            _lblBagBadge.Text = _cart.TotalQuantity.ToString();
        }

        private void OpenCheckout()
        {
            if (_cart.IsEmpty)
            {
                MessageBox.Show("Your CafeBrew bag is empty.", "Checkout");
                return;
            }

            using var checkout = new CheckoutForm(_cart, _currentUser, _repository);
            if (checkout.ShowDialog(this) == DialogResult.OK)
            {
                using (RedrawHelper.SuspendRedraw(this))
                {
                    _cart.Clear();
                    _cartPanel.Visible = false;
                    PerformLayout();
                    if (_activeView is OrderHistoryView history)
                    {
                        history.OnViewActivated();
                    }
                    else if (_activeView is AdminView admin)
                    {
                        admin.OnViewActivated();
                    }
                    else
                    {
                        _activeView?.OnViewActivated();
                    }
                }
            }
        }
    }
}
