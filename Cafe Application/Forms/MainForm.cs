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
        private Label _lblBagBadge = null!;
        private Label _lblUserStatus = null!;
        private RoundedButton _btnOrderNow = null!;
        private PictureBox _picBag = null!;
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
        private readonly MouseWheelMessageFilter _wheelFilter;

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

            _wheelFilter = new MouseWheelMessageFilter(this);
            Application.AddMessageFilter(_wheelFilter);

            InitializeShell();
            Shown += (s, e) =>
            {
                LayoutNavbar();
                _activeView?.OnViewActivated();
            };

            ShowPage("HOME");
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            Application.RemoveMessageFilter(_wheelFilter);
            _navFontNormal.Dispose();
            _navFontActive.Dispose();
            base.OnFormClosed(e);
        }

        private void ToggleFullScreen()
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

            var picLogo = new PictureBox
            {
                Size = new Size(34, 34),
                Location = new Point(26, 15),
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = AssetLoader.Load("cup_logo.png"),
                Cursor = Cursors.Hand
            };
            picLogo.Click += (s, e) => ShowPage("HOME");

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
            lblBrand.Click += (s, e) => ShowPage("HOME");

            _navbar.Controls.Add(picLogo);
            _navbar.Controls.Add(lblBrand);

            string[] links = { "HOME", "ABOUT US", "MENU", "LOCATIONS", "CONTACT" };
            foreach (var linkText in links)
            {
                int w = linkText.Length * 9 + 24;
                var lbl = new Label
                {
                    Text = linkText,
                    Font = _navFontNormal,
                    ForeColor = Color.FromArgb(228, 220, 210),
                    Size = new Size(w, 28),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Cursor = Cursors.Hand
                };
                string key = linkText;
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
                    using var login = new LoginForm(_repository);
                    if (login.ShowDialog(this) == DialogResult.OK)
                    {
                        _currentUser = login.AuthenticatedUser;
                        _lblUserStatus.Text = _currentUser.GetNavbarLabel();
                        if (_pageCache.TryGetValue("ORDERS", out var ordersPage) && ordersPage is OrderHistoryView historyView)
                        {
                            historyView.UpdateUser(_currentUser);
                        }
                    }
                }
                else
                {
                    ShowPage("ORDERS");
                }
            };

            _btnOrderNow = new RoundedButton
            {
                Text = "ORDER NOW",
                Font = _navFontNormal,
                Size = new Size(106, 32),
                CornerRadius = 6,
                NormalBackColor = ThemePalette.PillCream,
                HoverBackColor = Color.White,
                ForeColor = ThemePalette.TextDark
            };
            _btnOrderNow.Click += (s, e) => ShowPage("MENU");

            _picBag = new PictureBox
            {
                Size = new Size(26, 26),
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = AssetLoader.Load("bag_white.png"),
                Cursor = Cursors.Hand
            };
            _picBag.Click += (s, e) => ToggleCart();

            _lblBagBadge = new Label
            {
                Text = "0",
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                ForeColor = ThemePalette.EspressoDark,
                BackColor = ThemePalette.PillCream,
                Size = new Size(18, 18),
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand
            };
            _lblBagBadge.Click += (s, e) => ToggleCart();

            _btnMinimize = new RoundedButton
            {
                Text = "—",
                Font = _navFontNormal,
                Size = new Size(32, 28),
                CornerRadius = 6,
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
                CornerRadius = 6,
                NormalBackColor = Color.FromArgb(56, 44, 36),
                HoverBackColor = Color.FromArgb(84, 67, 55),
                ForeColor = Color.White
            };
            _btnFullScreen.Click += (s, e) => ToggleFullScreen();

            _btnExit = new RoundedButton
            {
                Text = "Exit  ✕",
                Font = _navFontNormal,
                Size = new Size(64, 28),
                CornerRadius = 6,
                NormalBackColor = ThemePalette.PillCream,
                HoverBackColor = Color.FromArgb(225, 190, 185),
                ForeColor = ThemePalette.TextDark
            };
            _btnExit.Click += (s, e) => Application.Exit();

            _navbar.Controls.AddRange(new Control[]
            {
                _lblUserStatus, _btnOrderNow, _picBag, _lblBagBadge, _btnMinimize, _btnFullScreen, _btnExit
            });

            _contentHost = new BufferedPanel { Dock = DockStyle.Fill, BackColor = ThemePalette.CreamBg };
            _cartPanel = new CartPanel(_cart);
            _cartPanel.CheckoutRequested += OpenCheckout;

            Controls.Add(_contentHost);
            Controls.Add(_cartPanel);
            Controls.Add(_navbar);

            LayoutNavbar();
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

            _picBag.Location = new Point(right - _picBag.Width - 8, 19);
            _lblBagBadge.Location = new Point(_picBag.Right - 6, 12);
            right = _picBag.Left - 14;

            _btnOrderNow.Location = new Point(right - _btnOrderNow.Width, 16);
            right = _btnOrderNow.Left - 12;

            _lblUserStatus.Location = new Point(right - _lblUserStatus.Width, 18);

            int navGap = 10;
            int totalLinksW = _orderedNavLinks.Sum(l => l.Width) + Math.Max(0, _orderedNavLinks.Count - 1) * navGap;
            int minLeft = 205;
            int maxRight = _lblUserStatus.Left - 14;
            int startX = Math.Max(minLeft, (w - totalLinksW) / 2);
            if (startX + totalLinksW > maxRight)
                startX = Math.Max(minLeft, maxRight - totalLinksW);

            int nx = startX;
            foreach (var lbl in _orderedNavLinks)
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
                "ORDERS" => new OrderHistoryView(_currentUser, _repository),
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
            foreach (var kv in _navLinks)
            {
                bool isActive = kv.Key == pageKey;
                kv.Value.ForeColor = isActive ? Color.White : Color.FromArgb(195, 186, 175);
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
            targetView.Focus();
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
                _cart.AddItem(item);
                _cartPanel.Visible = true;
            };
            return menu;
        }

        private AboutView CreateAboutView()
        {
            var about = new AboutView();
            about.NavigateToMenu += () => ShowPage("MENU");
            return about;
        }

        private void ToggleCart()
        {
            _cartPanel.RefreshCart();
            _cartPanel.Visible = !_cartPanel.Visible;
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
                _cart.Clear();
                _cartPanel.Visible = false;
                if (_activeView is OrderHistoryView history)
                {
                    history.OnViewActivated();
                }
            }
        }

        private sealed class MouseWheelMessageFilter : IMessageFilter
        {
            private const int WM_MOUSEWHEEL = 0x020A;
            private readonly MainForm _owner;

            public MouseWheelMessageFilter(MainForm owner) => _owner = owner;

            public bool PreFilterMessage(ref Message m)
            {
                if (m.Msg != WM_MOUSEWHEEL) return false;
                if (!_owner.Visible || Form.ActiveForm != _owner) return false;

                Point screenPos = Cursor.Position;
                if (!_owner.Bounds.Contains(screenPos)) return false;

                Control? hovered = FindDeepestChildAtScreenPoint(_owner, screenPos);
                if (hovered == null) return false;

                if (hovered is DataGridView or ComboBox or ListBox || (hovered is TextBox tb && tb.Multiline))
                    return false;

                ScrollableControl? scrollTarget = FindScrollableAncestor(hovered);
                if (scrollTarget == null) return false;

                int maxY = Math.Max(0, scrollTarget.DisplayRectangle.Height - scrollTarget.ClientSize.Height);
                if (maxY <= 0) return false;

                int delta = (short)(((long)m.WParam >> 16) & 0xFFFF);
                if (delta == 0) return false;

                int step = (int)Math.Round(-delta * 0.6);
                if (step == 0) step = delta > 0 ? -1 : 1;

                int currentY = -scrollTarget.AutoScrollPosition.Y;
                int newY = Math.Clamp(currentY + step, 0, maxY);

                if (newY != currentY)
                {
                    scrollTarget.AutoScrollPosition = new Point(-scrollTarget.AutoScrollPosition.X, newY);
                }

                return true;
            }

            private static Control? FindDeepestChildAtScreenPoint(Control root, Point screenPoint)
            {
                Control current = root;
                while (true)
                {
                    Point clientPt = current.PointToClient(screenPoint);
                    Control? child = current.GetChildAtPoint(clientPt, GetChildAtPointSkip.Invisible | GetChildAtPointSkip.Disabled);
                    if (child == null || child == current)
                        return current;
                    current = child;
                }
            }

            private static ScrollableControl? FindScrollableAncestor(Control? control)
            {
                while (control != null)
                {
                    if (control is ScrollableControl sc && sc.AutoScroll)
                        return sc;
                    control = control.Parent;
                }
                return null;
            }
        }
    }
}
