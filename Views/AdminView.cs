using CafeApplication.Data;
using CafeApplication.Models;
using CafeApplication.UI;

namespace CafeApplication.Views
{
    public class AdminView : BasePageView
    {
        public event Action? MenuDataChanged;
        public event Action? SwitchAccountRequested;

        private readonly ICafeRepository _repository;
        private CafeUserBase _currentUser;

        private BufferedPanel _headerBar = null!;
        private Label _lblHeaderTag = null!;
        private Label _lblHeaderTitle = null!;
        private Label _lblHeaderMeta = null!;
        private RoundedButton _btnTabSales = null!;
        private RoundedButton _btnTabMenu = null!;
        private RoundedButton _btnRefresh = null!;
        private RoundedButton _btnSwitchUser = null!;

        private BufferedPanel _bodyHost = null!;
        private BufferedPanel _salesTabPanel = null!;
        private BufferedPanel _menuTabPanel = null!;

        private readonly List<RoundedPanel> _kpiCards = new();
        private readonly List<Label> _kpiTitles = new();
        private readonly List<Label> _kpiValues = new();
        private readonly List<Label> _kpiSubs = new();

        private RoundedPanel _orderActionBar = null!;
        private Label _lblOrderFilter = null!;
        private ComboBox _cmbOrderFilter = null!;
        private Label _lblSelectedOrder = null!;
        private ComboBox _cmbEditOrderStatus = null!;
        private ComboBox _cmbEditPaymentStatus = null!;
        private RoundedButton _btnUpdateOrder = null!;
        private RoundedPanel _salesGridCard = null!;
        private DataGridView _gridSales = null!;
        private Label _lblSalesFeedback = null!;

        private RoundedPanel _menuListCard = null!;
        private Label _lblCatalogTitle = null!;
        private ComboBox _cmbMenuCategoryFilter = null!;
        private TextBox _txtMenuSearch = null!;
        private RoundedButton _btnNewItem = null!;
        private DataGridView _gridMenu = null!;

        private RoundedPanel _menuEditorCard = null!;
        private SmoothScrollPanel _editorScrollPanel = null!;
        private BufferedPanel _editorContent = null!;
        private Label _lblEditorMode = null!;
        private Label _lblEditorHint = null!;
        private Panel _editorDivider = null!;
        private Label _lblNameCaption = null!;
        private TextBox _txtItemName = null!;
        private Label _lblCatCaption = null!;
        private ComboBox _cmbItemCategory = null!;
        private Label _lblPriceCaption = null!;
        private NumericUpDown _numItemPrice = null!;
        private Label _lblBadgeCaption = null!;
        private ComboBox _cmbItemBadge = null!;
        private Label _lblDietaryCaption = null!;
        private ComboBox _cmbItemDietary = null!;
        private Label _lblDescCaption = null!;
        private TextBox _txtItemDescription = null!;
        private CheckBox _chkItemAvailable = null!;
        private Label _lblMenuFeedback = null!;
        private RoundedButton _btnAddMenuItem = null!;
        private RoundedButton _btnUpdateMenuItem = null!;
        private RoundedButton _btnDeleteMenuItem = null!;
        private RoundedButton _btnClearForm = null!;

        private List<OrderRecord> _allOrders = new();
        private List<MenuItemBase> _allMenuItems = new();
        private int? _selectedOrderId;
        private int? _selectedMenuItemId;
        private string _activeTab = "SALES";
        private bool _suppressSelectionEvents;

        public AdminView(CafeUserBase currentUser, ICafeRepository repository)
            : base(ThemePalette.WarmCanvas)
        {
            _currentUser = currentUser;
            _repository = repository;

            InitializeHeader();
            InitializeBody();
            InitializeSalesTab();
            InitializeMenuTab();

            Controls.Add(_bodyHost);
            Controls.Add(_headerBar);

            Resize += (s, e) => LayoutAdminView();
            HandleCreated += (s, e) => LayoutAdminView();

            SwitchTab("SALES");
        }

        public void UpdateUser(CafeUserBase user)
        {
            _currentUser = user;
            UpdateHeaderMeta();
        }

        public override void OnViewActivated()
        {
            base.OnViewActivated();
            RefreshAllData();
            LayoutAdminView();
        }

        private void InitializeHeader()
        {
            _headerBar = new BufferedPanel
            {
                Dock = DockStyle.Top,
                Height = 102,
                BackColor = ThemePalette.EspressoDark
            };

            _lblHeaderTag = new Label
            {
                Text = "CAFEBREW ADMINISTRATION  •  LIVE DATABASE CONTROL",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = Color.FromArgb(215, 192, 162),
                Location = new Point(36, 14),
                Size = new Size(420, 18)
            };

            _lblHeaderTitle = new Label
            {
                Text = "Admin Dashboard",
                Font = new Font("Georgia", 19.5f, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(34, 32),
                Size = new Size(340, 34)
            };

            _lblHeaderMeta = new Label
            {
                Font = new Font("Segoe UI", 8.8f),
                ForeColor = Color.FromArgb(196, 218, 196),
                Location = new Point(36, 68),
                Size = new Size(460, 20)
            };

            _btnTabSales = new RoundedButton
            {
                Text = "Sales Status",
                Size = new Size(122, 34),
                CornerRadius = 17,
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold)
            };
            _btnTabSales.Click += (s, e) => SwitchTab("SALES");

            _btnTabMenu = new RoundedButton
            {
                Text = "Menu Management",
                Size = new Size(154, 34),
                CornerRadius = 17,
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold)
            };
            _btnTabMenu.Click += (s, e) => SwitchTab("MENU");

            _btnRefresh = new RoundedButton
            {
                Text = "↻ Refresh",
                Size = new Size(96, 34),
                CornerRadius = 17,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                NormalBackColor = Color.FromArgb(58, 45, 37),
                HoverBackColor = Color.FromArgb(84, 66, 54),
                ForeColor = Color.White
            };
            _btnRefresh.Click += (s, e) => RefreshAllData();

            _btnSwitchUser = new RoundedButton
            {
                Text = "Change Account",
                Size = new Size(134, 34),
                CornerRadius = 17,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                NormalBackColor = Color.FromArgb(58, 45, 37),
                HoverBackColor = ThemePalette.CaramelTitle,
                ForeColor = ThemePalette.PillCream
            };
            _btnSwitchUser.Click += (s, e) => SwitchAccountRequested?.Invoke();

            _headerBar.Controls.AddRange(new Control[]
            {
                _lblHeaderTag, _lblHeaderTitle, _lblHeaderMeta,
                _btnTabSales, _btnTabMenu, _btnRefresh, _btnSwitchUser
            });

            UpdateHeaderMeta();
        }

        private void UpdateHeaderMeta()
        {
            string dbText = _repository.IsConnected
                ? "● MySQL Connected (CafeBrewDB)"
                : "● Local Session Mode (MySQL offline)";
            _lblHeaderMeta.Text = $"Signed in as {_currentUser.FullName}   |   {dbText}";
            _lblHeaderMeta.ForeColor = _repository.IsConnected
                ? Color.FromArgb(168, 224, 178)
                : Color.FromArgb(245, 206, 146);
        }

        private void InitializeBody()
        {
            _bodyHost = new BufferedPanel
            {
                Dock = DockStyle.Fill,
                BackColor = ThemePalette.WarmCanvas
            };

            _salesTabPanel = new BufferedPanel
            {
                Dock = DockStyle.Fill,
                BackColor = ThemePalette.WarmCanvas
            };

            _menuTabPanel = new BufferedPanel
            {
                Dock = DockStyle.Fill,
                BackColor = ThemePalette.WarmCanvas,
                Visible = false
            };

            _bodyHost.Controls.Add(_salesTabPanel);
            _bodyHost.Controls.Add(_menuTabPanel);
        }

        private void InitializeSalesTab()
        {
            string[] defaultTitles =
            {
                "TOTAL REVENUE",
                "TOTAL ORDERS",
                "ORDER PIPELINE",
                "TOP SELLER & MENU"
            };

            for (int i = 0; i < 4; i++)
            {
                var card = new RoundedPanel
                {
                    CornerRadius = 14,
                    FillColor = Color.White,
                    BorderColor = ThemePalette.BorderSubtle,
                    BorderThickness = 1
                };

                var lblT = new Label
                {
                    Text = defaultTitles[i],
                    Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                    ForeColor = ThemePalette.TextMuted,
                    Location = new Point(18, 14),
                    Size = new Size(210, 18)
                };

                var lblV = new Label
                {
                    Text = i == 0 ? "₱0.00" : "0",
                    Font = i == 3
                        ? new Font("Georgia", 13f, FontStyle.Bold)
                        : new Font("Georgia", 18f, FontStyle.Bold),
                    ForeColor = i == 0 ? ThemePalette.CaramelTitle : ThemePalette.TextDark,
                    Location = new Point(18, 36),
                    Size = new Size(210, 34),
                    AutoEllipsis = true
                };

                var lblS = new Label
                {
                    Text = "",
                    Font = new Font("Segoe UI", 8.5f),
                    ForeColor = ThemePalette.TextMuted,
                    Location = new Point(18, 76),
                    Size = new Size(210, 22),
                    AutoEllipsis = true
                };

                card.Controls.AddRange(new Control[] { lblT, lblV, lblS });
                _kpiCards.Add(card);
                _kpiTitles.Add(lblT);
                _kpiValues.Add(lblV);
                _kpiSubs.Add(lblS);
                _salesTabPanel.Controls.Add(card);
            }

            _orderActionBar = new RoundedPanel
            {
                CornerRadius = 14,
                FillColor = Color.White,
                BorderColor = ThemePalette.BorderSubtle,
                BorderThickness = 1
            };

            _lblOrderFilter = new Label
            {
                Text = "Filter Status:",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = ThemePalette.TextDark,
                Location = new Point(18, 20),
                Size = new Size(88, 26),
                TextAlign = ContentAlignment.MiddleLeft
            };

            _cmbOrderFilter = new ComboBox
            {
                Location = new Point(108, 19),
                Size = new Size(148, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.5f)
            };
            _cmbOrderFilter.Items.AddRange(new object[]
            {
                "All Orders", "Pending", "Preparing", "Ready for Pickup", "Out for Delivery", "On Hold", "Completed", "Cancelled"
            });
            _cmbOrderFilter.SelectedIndex = 0;
            _cmbOrderFilter.SelectedIndexChanged += (s, e) =>
            {
                if (!_suppressSelectionEvents) BindSalesGrid();
            };

            _lblSelectedOrder = new Label
            {
                Text = "Select an order row below to update its status.",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Italic),
                ForeColor = ThemePalette.TextMuted,
                TextAlign = ContentAlignment.MiddleRight,
                AutoEllipsis = true
            };

            _cmbEditOrderStatus = new ComboBox
            {
                Size = new Size(150, 28),
                DropDownStyle = ComboBoxStyle.DropDown,
                AutoCompleteMode = AutoCompleteMode.SuggestAppend,
                AutoCompleteSource = AutoCompleteSource.ListItems,
                MaxLength = 50,
                Font = new Font("Segoe UI", 9.2f),
                Enabled = false
            };
            _cmbEditOrderStatus.Items.AddRange(new object[]
            {
                "Pending", "Preparing", "Ready for Pickup", "Out for Delivery", "On Hold", "Completed", "Cancelled"
            });
            _cmbEditOrderStatus.SelectedIndex = 0;
            _cmbEditOrderStatus.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter && _btnUpdateOrder.Enabled)
                {
                    e.SuppressKeyPress = true;
                    OnUpdateOrderStatusClicked(s, EventArgs.Empty);
                }
            };

            _cmbEditPaymentStatus = new ComboBox
            {
                Size = new Size(182, 28),
                DropDownStyle = ComboBoxStyle.DropDown,
                AutoCompleteMode = AutoCompleteMode.SuggestAppend,
                AutoCompleteSource = AutoCompleteSource.ListItems,
                MaxLength = 50,
                Font = new Font("Segoe UI", 9.2f),
                Enabled = false
            };
            _cmbEditPaymentStatus.Items.AddRange(new object[]
            {
                "Paid (Cashless)", "Pending (Pay Cash at Store)", "Pending (F2F on Delivery)", "Paid", "Unpaid", "Refunded"
            });
            _cmbEditPaymentStatus.SelectedIndex = 0;
            _cmbEditPaymentStatus.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter && _btnUpdateOrder.Enabled)
                {
                    e.SuppressKeyPress = true;
                    OnUpdateOrderStatusClicked(s, EventArgs.Empty);
                }
            };

            _btnUpdateOrder = new RoundedButton
            {
                Text = "Update Status",
                Size = new Size(126, 34),
                CornerRadius = 17,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                NormalBackColor = ThemePalette.EspressoDark,
                HoverBackColor = ThemePalette.CaramelTitle,
                ForeColor = Color.White,
                Enabled = false
            };
            _btnUpdateOrder.Click += OnUpdateOrderStatusClicked;

            _orderActionBar.Controls.AddRange(new Control[]
            {
                _lblOrderFilter, _cmbOrderFilter, _lblSelectedOrder,
                _cmbEditOrderStatus, _cmbEditPaymentStatus, _btnUpdateOrder
            });

            _salesGridCard = new RoundedPanel
            {
                CornerRadius = 14,
                FillColor = Color.White,
                BorderColor = ThemePalette.BorderSubtle,
                BorderThickness = 1,
                Padding = new Padding(14, 14, 14, 10)
            };

            _gridSales = CreateStyledGrid();
            _gridSales.Columns.Add("OrderId", "ID");
            _gridSales.Columns["OrderId"]!.Visible = false;
            _gridSales.Columns.Add("OrderNumber", "Order #");
            _gridSales.Columns.Add("CustomerName", "Customer");
            _gridSales.Columns.Add("ItemsSummary", "Items Ordered");
            _gridSales.Columns.Add("OrderType", "Type");
            _gridSales.Columns.Add("PaymentMethod", "Payment");
            _gridSales.Columns.Add("PaymentStatus", "Payment Status");
            _gridSales.Columns.Add("OrderStatus", "Order Status");
            _gridSales.Columns.Add("TotalAmount", "Total");
            _gridSales.Columns.Add("CreatedAt", "Date");

            _gridSales.Columns["OrderNumber"]!.FillWeight = 95;
            _gridSales.Columns["CustomerName"]!.FillWeight = 95;
            _gridSales.Columns["ItemsSummary"]!.FillWeight = 165;
            _gridSales.Columns["OrderType"]!.FillWeight = 78;
            _gridSales.Columns["PaymentMethod"]!.FillWeight = 95;
            _gridSales.Columns["PaymentStatus"]!.FillWeight = 105;
            _gridSales.Columns["OrderStatus"]!.FillWeight = 85;
            _gridSales.Columns["TotalAmount"]!.FillWeight = 72;
            _gridSales.Columns["CreatedAt"]!.FillWeight = 100;

            _gridSales.SelectionChanged += OnSalesSelectionChanged;

            _lblSalesFeedback = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 24,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = ThemePalette.TextMuted,
                TextAlign = ContentAlignment.MiddleLeft,
                Text = "Live sales log synced with CafeBrewDB."
            };

            _salesGridCard.Controls.Add(_gridSales);
            _salesGridCard.Controls.Add(_lblSalesFeedback);

            _salesTabPanel.Controls.Add(_orderActionBar);
            _salesTabPanel.Controls.Add(_salesGridCard);
        }

        private void InitializeMenuTab()
        {
            _menuListCard = new RoundedPanel
            {
                CornerRadius = 14,
                FillColor = Color.White,
                BorderColor = ThemePalette.BorderSubtle,
                BorderThickness = 1
            };

            _lblCatalogTitle = new Label
            {
                Text = "Menu Catalog",
                Font = new Font("Georgia", 13.5f, FontStyle.Bold),
                ForeColor = ThemePalette.TextDark,
                Location = new Point(18, 18),
                Size = new Size(140, 28),
                TextAlign = ContentAlignment.MiddleLeft
            };

            _cmbMenuCategoryFilter = new ComboBox
            {
                Location = new Point(164, 19),
                Size = new Size(128, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.2f)
            };
            _cmbMenuCategoryFilter.Items.AddRange(new object[] { "All Categories", "Coffee", "Beverages", "Food", "Desserts" });
            _cmbMenuCategoryFilter.SelectedIndex = 0;
            _cmbMenuCategoryFilter.SelectedIndexChanged += (s, e) => BindMenuGrid();

            _txtMenuSearch = new TextBox
            {
                Location = new Point(302, 19),
                Size = new Size(180, 28),
                Font = new Font("Segoe UI", 9.5f),
                PlaceholderText = "Search menu items..."
            };
            _txtMenuSearch.TextChanged += (s, e) => BindMenuGrid();

            _btnNewItem = new RoundedButton
            {
                Text = "+ New Item",
                Size = new Size(106, 32),
                CornerRadius = 16,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                NormalBackColor = ThemePalette.EspressoDark,
                HoverBackColor = ThemePalette.CaramelTitle,
                ForeColor = Color.White
            };
            _btnNewItem.Click += (s, e) => ResetEditorForNewItem();

            _gridMenu = CreateStyledGrid();
            _gridMenu.Dock = DockStyle.None;
            _gridMenu.Columns.Add("MenuItemId", "ID");
            _gridMenu.Columns.Add("Name", "Item Name");
            _gridMenu.Columns.Add("Category", "Category");
            _gridMenu.Columns.Add("Price", "Price");
            _gridMenu.Columns.Add("Badge", "Badge");
            _gridMenu.Columns.Add("DietaryTag", "Dietary Tag");
            _gridMenu.Columns.Add("Status", "Status");

            _gridMenu.Columns["MenuItemId"]!.FillWeight = 36;
            _gridMenu.Columns["Name"]!.FillWeight = 140;
            _gridMenu.Columns["Category"]!.FillWeight = 76;
            _gridMenu.Columns["Price"]!.FillWeight = 66;
            _gridMenu.Columns["Badge"]!.FillWeight = 86;
            _gridMenu.Columns["DietaryTag"]!.FillWeight = 88;
            _gridMenu.Columns["Status"]!.FillWeight = 66;

            _gridMenu.SelectionChanged += OnMenuSelectionChanged;

            _menuListCard.Controls.AddRange(new Control[]
            {
                _lblCatalogTitle, _cmbMenuCategoryFilter, _txtMenuSearch, _btnNewItem, _gridMenu
            });

            _menuEditorCard = new RoundedPanel
            {
                CornerRadius = 14,
                FillColor = Color.White,
                BorderColor = ThemePalette.BorderSubtle,
                BorderThickness = 1,
                Padding = new Padding(10)
            };

            _editorScrollPanel = new SmoothScrollPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };
            _editorScrollPanel.EnableVerticalAutoScroll();

            _editorContent = new BufferedPanel
            {
                Location = new Point(0, 0),
                Size = new Size(370, 516),
                BackColor = Color.White
            };

            _lblEditorMode = new Label
            {
                Text = "Add New Menu Item",
                Font = new Font("Georgia", 13.5f, FontStyle.Bold),
                ForeColor = ThemePalette.TextDark,
                Location = new Point(14, 12),
                Size = new Size(340, 26)
            };

            _lblEditorHint = new Label
            {
                Text = "Changes immediately update CafeBrewDB and the live Menu.",
                Font = new Font("Segoe UI", 8.2f, FontStyle.Italic),
                ForeColor = ThemePalette.TextMuted,
                Location = new Point(14, 38),
                Size = new Size(340, 18)
            };

            _editorDivider = new Panel
            {
                Location = new Point(14, 62),
                Size = new Size(340, 1),
                BackColor = ThemePalette.BorderSubtle
            };

            _lblNameCaption = MakeFieldLabel("Item Name:", 14, 72);
            _txtItemName = new TextBox
            {
                Location = new Point(14, 92),
                Size = new Size(340, 28),
                Font = new Font("Segoe UI", 9.8f),
                PlaceholderText = "e.g., Iced Spanish Latte"
            };

            _lblCatCaption = MakeFieldLabel("Category:", 14, 128);
            _cmbItemCategory = new ComboBox
            {
                Location = new Point(14, 148),
                Size = new Size(162, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.5f)
            };
            _cmbItemCategory.Items.AddRange(new object[] { "Coffee", "Beverages", "Food", "Desserts" });
            _cmbItemCategory.SelectedIndex = 0;

            _lblPriceCaption = MakeFieldLabel("Price (₱):", 190, 128);
            _numItemPrice = new NumericUpDown
            {
                Location = new Point(190, 148),
                Size = new Size(164, 28),
                Font = new Font("Segoe UI", 9.8f),
                DecimalPlaces = 2,
                Minimum = 0,
                Maximum = 100000,
                Increment = 5,
                Value = 185.00m
            };

            _lblBadgeCaption = MakeFieldLabel("Badge (Optional):", 14, 184);
            _cmbItemBadge = new ComboBox
            {
                Location = new Point(14, 204),
                Size = new Size(162, 28),
                DropDownStyle = ComboBoxStyle.DropDown,
                Font = new Font("Segoe UI", 9.2f)
            };
            _cmbItemBadge.Items.AddRange(new object[] { "(None)", "HOUSE FAVORITE", "POPULAR", "BESTSELLER", "NEW", "SEASONAL" });
            _cmbItemBadge.SelectedIndex = 0;

            _lblDietaryCaption = MakeFieldLabel("Dietary / Prep Tag:", 190, 184);
            _cmbItemDietary = new ComboBox
            {
                Location = new Point(190, 204),
                Size = new Size(164, 28),
                DropDownStyle = ComboBoxStyle.DropDown,
                Font = new Font("Segoe UI", 9.2f)
            };
            _cmbItemDietary.Items.AddRange(new object[] { "Made to order", "Plant-based", "Decaf available", "Freshly baked", "Gluten-free" });
            _cmbItemDietary.SelectedIndex = 0;

            _lblDescCaption = MakeFieldLabel("Description:", 14, 240);
            _txtItemDescription = new TextBox
            {
                Location = new Point(14, 260),
                Size = new Size(340, 74),
                Font = new Font("Segoe UI", 9.3f),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                PlaceholderText = "Describe tasting notes, preparation, or ingredients..."
            };

            _chkItemAvailable = new CheckBox
            {
                Text = "Available on Customer Menu",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                ForeColor = ThemePalette.TextDark,
                Location = new Point(14, 344),
                Size = new Size(260, 24),
                Checked = true
            };

            _lblMenuFeedback = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = ThemePalette.CaramelTitle,
                Location = new Point(14, 374),
                Size = new Size(340, 32)
            };

            _btnAddMenuItem = new RoundedButton
            {
                Text = "+ Add to Menu",
                Size = new Size(164, 38),
                CornerRadius = 19,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                NormalBackColor = ThemePalette.EspressoDark,
                HoverBackColor = ThemePalette.CaramelTitle,
                ForeColor = Color.White
            };
            _btnAddMenuItem.Click += OnAddMenuItemClicked;

            _btnUpdateMenuItem = new RoundedButton
            {
                Text = "Save Update",
                Size = new Size(164, 38),
                CornerRadius = 19,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                NormalBackColor = ThemePalette.CaramelTitle,
                HoverBackColor = ThemePalette.EspressoDark,
                ForeColor = Color.White,
                Enabled = false
            };
            _btnUpdateMenuItem.Click += OnUpdateMenuItemClicked;

            _btnDeleteMenuItem = new RoundedButton
            {
                Text = "Delete Item",
                Size = new Size(164, 38),
                CornerRadius = 19,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                NormalBackColor = Color.FromArgb(178, 48, 42),
                HoverBackColor = Color.FromArgb(145, 32, 28),
                ForeColor = Color.White,
                Enabled = false
            };
            _btnDeleteMenuItem.Click += OnDeleteMenuItemClicked;

            _btnClearForm = new RoundedButton
            {
                Text = "Clear Form",
                Size = new Size(164, 38),
                CornerRadius = 19,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                NormalBackColor = ThemePalette.PillCream,
                HoverBackColor = Color.FromArgb(224, 216, 204),
                BorderColor = ThemePalette.BorderSubtle,
                ForeColor = ThemePalette.TextDark
            };
            _btnClearForm.Click += (s, e) => ResetEditorForNewItem();

            _editorContent.Controls.AddRange(new Control[]
            {
                _lblEditorMode, _lblEditorHint, _editorDivider,
                _lblNameCaption, _txtItemName,
                _lblCatCaption, _cmbItemCategory,
                _lblPriceCaption, _numItemPrice,
                _lblBadgeCaption, _cmbItemBadge,
                _lblDietaryCaption, _cmbItemDietary,
                _lblDescCaption, _txtItemDescription,
                _chkItemAvailable, _lblMenuFeedback,
                _btnAddMenuItem, _btnUpdateMenuItem, _btnDeleteMenuItem, _btnClearForm
            });

            _editorScrollPanel.Controls.Add(_editorContent);
            _menuEditorCard.Controls.Add(_editorScrollPanel);
            _menuTabPanel.Controls.Add(_menuListCard);
            _menuTabPanel.Controls.Add(_menuEditorCard);
        }

        private static Label MakeFieldLabel(string text, int x, int y) => new()
        {
            Text = text,
            Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
            ForeColor = ThemePalette.TextDark,
            Location = new Point(x, y),
            Size = new Size(160, 18)
        };

        private static DataGridView CreateStyledGrid()
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                GridColor = ThemePalette.BorderSubtle,
                ReadOnly = true,
                MultiSelect = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                EnableHeadersVisualStyles = false,
                Font = new Font("Segoe UI", 9.2f),
                RowTemplate = { Height = 36 }
            };

            grid.ColumnHeadersHeight = 40;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = ThemePalette.EspressoDark,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                SelectionBackColor = ThemePalette.EspressoDark,
                SelectionForeColor = Color.White,
                Padding = new Padding(8, 0, 8, 0)
            };

            grid.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.White,
                ForeColor = ThemePalette.TextDark,
                SelectionBackColor = Color.FromArgb(242, 231, 216),
                SelectionForeColor = ThemePalette.EspressoDark,
                Padding = new Padding(8, 0, 8, 0)
            };

            grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = ThemePalette.WarmCanvas,
                ForeColor = ThemePalette.TextDark,
                SelectionBackColor = Color.FromArgb(242, 231, 216),
                SelectionForeColor = ThemePalette.EspressoDark,
                Padding = new Padding(8, 0, 8, 0)
            };

            return grid;
        }

        private void SwitchTab(string tab)
        {
            _activeTab = tab;
            bool isSales = tab == "SALES";

            using (RedrawHelper.SuspendRedraw(this))
            {
                _salesTabPanel.Visible = isSales;
                _menuTabPanel.Visible = !isSales;

                StyleTabButton(_btnTabSales, isSales);
                StyleTabButton(_btnTabMenu, !isSales);

                LayoutAdminView();
            }
        }

        private static void StyleTabButton(RoundedButton btn, bool active)
        {
            btn.NormalBackColor = active ? ThemePalette.PillCream : Color.FromArgb(58, 45, 37);
            btn.HoverBackColor = active ? Color.White : Color.FromArgb(84, 66, 54);
            btn.ForeColor = active ? ThemePalette.TextDark : Color.FromArgb(228, 220, 210);
            btn.Invalidate();
        }

        private void LayoutAdminView()
        {
            if (_headerBar == null || ClientSize.Width < 200 || ClientSize.Height < 200) return;

            int w = ClientSize.Width;

            int right = w - 36;
            _btnSwitchUser.Location = new Point(right - _btnSwitchUser.Width, 34);
            right -= _btnSwitchUser.Width + 10;

            _btnRefresh.Location = new Point(right - _btnRefresh.Width, 34);
            right -= _btnRefresh.Width + 10;

            _btnTabMenu.Location = new Point(right - _btnTabMenu.Width, 34);
            right -= _btnTabMenu.Width + 10;

            _btnTabSales.Location = new Point(right - _btnTabSales.Width, 34);

            int metaMaxW = Math.Max(220, _btnTabSales.Left - 52);
            _lblHeaderMeta.Width = metaMaxW;

            LayoutSalesTab();
            LayoutMenuTab();
        }

        private void LayoutSalesTab()
        {
            int bw = _bodyHost.ClientSize.Width;
            int bh = _bodyHost.ClientSize.Height;
            if (bw < 200 || bh < 200) return;

            int marginX = 36;
            int usableW = bw - marginX * 2;
            int gap = 16;
            int cardW = (usableW - gap * 3) / 4;

            for (int i = 0; i < _kpiCards.Count; i++)
            {
                int cx = marginX + i * (cardW + gap);
                int w = i == 3 ? usableW - (cardW + gap) * 3 : cardW;
                _kpiCards[i].SetBounds(cx, 20, w, 108);
                int innerW = Math.Max(100, w - 36);
                _kpiTitles[i].Width = innerW;
                _kpiValues[i].Width = innerW;
                _kpiSubs[i].Width = innerW;
            }

            _orderActionBar.SetBounds(marginX, 144, usableW, 66);

            int barRight = usableW - 18;
            _btnUpdateOrder.Location = new Point(barRight - _btnUpdateOrder.Width, 16);
            barRight -= _btnUpdateOrder.Width + 10;

            _cmbEditPaymentStatus.Location = new Point(barRight - _cmbEditPaymentStatus.Width, 19);
            barRight -= _cmbEditPaymentStatus.Width + 10;

            _cmbEditOrderStatus.Location = new Point(barRight - _cmbEditOrderStatus.Width, 19);
            barRight -= _cmbEditOrderStatus.Width + 12;

            int selLeft = _cmbOrderFilter.Right + 16;
            int selW = Math.Max(100, barRight - selLeft);
            _lblSelectedOrder.SetBounds(selLeft, 20, selW, 26);

            int gridTop = 224;
            int gridH = Math.Max(180, bh - gridTop - 22);
            _salesGridCard.SetBounds(marginX, gridTop, usableW, gridH);
        }

        private void LayoutMenuTab()
        {
            int bw = _bodyHost.ClientSize.Width;
            int bh = _bodyHost.ClientSize.Height;
            if (bw < 200 || bh < 200) return;

            int marginX = 36;
            int marginY = 20;
            int usableW = bw - marginX * 2;
            int usableH = Math.Max(300, bh - marginY * 2);
            int gap = 20;

            int editorW = Math.Clamp((int)(usableW * 0.37), 380, 460);
            int listW = Math.Max(360, usableW - editorW - gap);

            _menuListCard.SetBounds(marginX, marginY, listW, usableH);
            _menuEditorCard.SetBounds(marginX + listW + gap, marginY, editorW, usableH);

            _btnNewItem.Location = new Point(listW - _btnNewItem.Width - 18, 17);
            int searchLeft = _cmbMenuCategoryFilter.Right + 10;
            int searchW = Math.Max(110, _btnNewItem.Left - searchLeft - 10);
            _txtMenuSearch.SetBounds(searchLeft, 19, searchW, 28);
            _gridMenu.SetBounds(16, 64, listW - 32, Math.Max(160, usableH - 80));

            const int editorContentH = 516;
            bool editorNeedsVScroll = editorContentH > _editorScrollPanel.ClientSize.Height;
            int canvasW = _editorScrollPanel.VerticalScroll.Visible
                ? _editorScrollPanel.ClientSize.Width
                : Math.Max(280, _editorScrollPanel.ClientSize.Width - (editorNeedsVScroll ? SystemInformation.VerticalScrollBarWidth : 0));
            int maxEditorScrollY = Math.Max(0, editorContentH - _editorScrollPanel.ClientSize.Height);
            int editorScrollY = Math.Clamp(-_editorScrollPanel.AutoScrollPosition.Y, 0, maxEditorScrollY);

            _editorContent.SetBounds(0, -editorScrollY, canvasW, editorContentH);
            _editorScrollPanel.AutoScrollMinSize = new Size(0, editorContentH);

            int innerW = Math.Max(250, canvasW - 28);
            int halfW = (innerW - 12) / 2;
            int rightX = 14 + halfW + 12;

            _lblEditorMode.Width = innerW;
            _lblEditorHint.Width = innerW;
            _editorDivider.Width = innerW;
            _txtItemName.Width = innerW;

            _lblCatCaption.Width = halfW;
            _cmbItemCategory.SetBounds(14, 148, halfW, 28);

            _lblPriceCaption.SetBounds(rightX, 128, halfW, 18);
            _numItemPrice.SetBounds(rightX, 148, halfW, 28);

            _lblBadgeCaption.Width = halfW;
            _cmbItemBadge.SetBounds(14, 204, halfW, 28);

            _lblDietaryCaption.SetBounds(rightX, 184, halfW, 18);
            _cmbItemDietary.SetBounds(rightX, 204, halfW, 28);

            _txtItemDescription.Width = innerW;
            _chkItemAvailable.Width = innerW;
            _lblMenuFeedback.Width = innerW;

            _btnAddMenuItem.SetBounds(14, 412, halfW, 38);
            _btnUpdateMenuItem.SetBounds(rightX, 412, halfW, 38);
            _btnDeleteMenuItem.SetBounds(14, 460, halfW, 38);
            _btnClearForm.SetBounds(rightX, 460, halfW, 38);
        }

        private void RefreshAllData()
        {
            UpdateHeaderMeta();
            RefreshSalesData();
            RefreshMenuData();
        }

        private void RefreshSalesData()
        {
            var summary = _repository.GetSalesSummary();
            _kpiValues[0].Text = $"₱{summary.TotalRevenue:N2}";
            _kpiSubs[0].Text = $"Today: ₱{summary.TodayRevenue:N2}  •  Avg: ₱{summary.AverageOrderValue:N2}";

            _kpiValues[1].Text = summary.TotalOrders.ToString();
            _kpiSubs[1].Text = $"Today: {summary.TodayOrders}  •  Cancelled: {summary.CancelledOrders}";

            _kpiValues[2].Text = $"{summary.PreparingOrders} Active  /  {summary.CompletedOrders} Done";
            _kpiSubs[2].Text = $"Cashless: ₱{summary.OnlineRevenue:N0}  •  Cash/F2F: ₱{summary.F2FRevenue:N0}";

            _kpiValues[3].Text = summary.TopSellingItem;
            _kpiSubs[3].Text = $"{summary.ActiveMenuItemsCount} of {summary.TotalMenuItemsCount} menu items active";

            _allOrders = _repository.GetAllOrders();
            SyncOrderFilterOptions();
            BindSalesGrid();
        }

        private void SyncOrderFilterOptions()
        {
            string previousSelection = _cmbOrderFilter.SelectedItem?.ToString() ?? "All Orders";
            var statuses = new List<string>
            {
                "All Orders", "Pending", "Preparing", "Ready for Pickup", "Out for Delivery", "On Hold", "Completed", "Cancelled"
            };

            foreach (var customStatus in _allOrders
                .Select(o => o.OrderStatus?.Trim())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!statuses.Any(existing => existing.Equals(customStatus, StringComparison.OrdinalIgnoreCase)))
                {
                    statuses.Add(customStatus!);
                }
            }

            _suppressSelectionEvents = true;
            try
            {
                _cmbOrderFilter.Items.Clear();
                _cmbOrderFilter.Items.AddRange(statuses.Cast<object>().ToArray());

                int matchIndex = statuses.FindIndex(s => s.Equals(previousSelection, StringComparison.OrdinalIgnoreCase));
                _cmbOrderFilter.SelectedIndex = matchIndex >= 0 ? matchIndex : 0;
            }
            finally
            {
                _suppressSelectionEvents = false;
            }
        }

        private void BindSalesGrid()
        {
            _suppressSelectionEvents = true;
            try
            {
                string filter = _cmbOrderFilter.SelectedItem?.ToString() ?? "All Orders";
                var filtered = filter == "All Orders"
                    ? _allOrders
                    : _allOrders.Where(o => o.OrderStatus.Equals(filter, StringComparison.OrdinalIgnoreCase)).ToList();

                _gridSales.Rows.Clear();
                foreach (var o in filtered)
                {
                    string items = string.IsNullOrWhiteSpace(o.ItemsSummary) ? "—" : o.ItemsSummary;
                    if (!o.IsAtStoreOrder && !string.IsNullOrWhiteSpace(o.DeliveryAddress))
                        items += $"  [Deliver: {o.DeliveryAddress} via {o.DeliveryBranch}]";
                    _gridSales.Rows.Add(
                        o.OrderId,
                        o.OrderNumber,
                        o.CustomerName,
                        items,
                        o.OrderType,
                        $"{o.PaymentCategory} ({o.PaymentMethod})",
                        o.PaymentStatus,
                        o.OrderStatus,
                        $"₱{o.TotalAmount:N2}",
                        o.CreatedAt.ToString("MMM dd, yyyy hh:mm tt"));
                }

                _gridSales.ClearSelection();
                _selectedOrderId = null;
                _lblSelectedOrder.Text = filtered.Count == 0
                    ? "No orders match this filter."
                    : "Select an order row below to update its status.";
                _cmbEditOrderStatus.Enabled = false;
                _cmbEditPaymentStatus.Enabled = false;
                _btnUpdateOrder.Enabled = false;
            }
            finally
            {
                _suppressSelectionEvents = false;
            }
        }

        private void OnSalesSelectionChanged(object? sender, EventArgs e)
        {
            if (_suppressSelectionEvents || _gridSales.SelectedRows.Count == 0) return;

            var row = _gridSales.SelectedRows[0];
            if (row.Cells["OrderId"].Value is not int orderId) return;

            var order = _allOrders.FirstOrDefault(o => o.OrderId == orderId);
            if (order == null) return;

            _selectedOrderId = order.OrderId;
            _lblSelectedOrder.Text = $"Selected: {order.OrderNumber} ({order.CustomerName})";

            SelectOrAddComboValue(_cmbEditOrderStatus, order.OrderStatus);
            SelectOrAddComboValue(_cmbEditPaymentStatus, order.PaymentStatus);

            _cmbEditOrderStatus.Enabled = true;
            _cmbEditPaymentStatus.Enabled = true;
            _btnUpdateOrder.Enabled = true;
        }

        private void OnUpdateOrderStatusClicked(object? sender, EventArgs e)
        {
            if (!_selectedOrderId.HasValue) return;

            int targetOrderId = _selectedOrderId.Value;
            string newOrderStatus = _cmbEditOrderStatus.Text.Trim();
            string newPaymentStatus = _cmbEditPaymentStatus.Text.Trim();

            if (string.IsNullOrWhiteSpace(newOrderStatus))
            {
                _lblSalesFeedback.ForeColor = Color.Firebrick;
                _lblSalesFeedback.Text = "Please select or enter an order status.";
                _cmbEditOrderStatus.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(newPaymentStatus))
            {
                _lblSalesFeedback.ForeColor = Color.Firebrick;
                _lblSalesFeedback.Text = "Please select or enter a payment status.";
                _cmbEditPaymentStatus.Focus();
                return;
            }

            var (success, message) = _repository.UpdateOrderStatus(targetOrderId, newOrderStatus, newPaymentStatus);
            _lblSalesFeedback.ForeColor = success ? Color.FromArgb(38, 118, 62) : Color.Firebrick;
            _lblSalesFeedback.Text = message;

            if (success)
            {
                SelectOrAddComboValue(_cmbEditOrderStatus, newOrderStatus);
                SelectOrAddComboValue(_cmbEditPaymentStatus, newPaymentStatus);
                RefreshSalesData();
                ReselectOrderRow(targetOrderId);
            }
        }

        private void ReselectOrderRow(int orderId)
        {
            foreach (DataGridViewRow row in _gridSales.Rows)
            {
                if (row.Cells["OrderId"].Value is int id && id == orderId)
                {
                    row.Selected = true;
                    _gridSales.CurrentCell = row.Cells["OrderNumber"];
                    break;
                }
            }
        }

        private void RefreshMenuData()
        {
            _allMenuItems = _repository.GetMenuItems(includeUnavailable: true);
            BindMenuGrid();
        }

        private void BindMenuGrid()
        {
            _suppressSelectionEvents = true;
            try
            {
                string catFilter = _cmbMenuCategoryFilter.SelectedItem?.ToString() ?? "All Categories";
                string query = _txtMenuSearch.Text.Trim();

                var filtered = _allMenuItems.Where(item =>
                {
                    bool catMatch = catFilter == "All Categories" ||
                        item.Category.Equals(catFilter, StringComparison.OrdinalIgnoreCase);
                    bool textMatch = string.IsNullOrEmpty(query) ||
                        item.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                        item.Description.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                        item.DietaryTag.Contains(query, StringComparison.OrdinalIgnoreCase);
                    return catMatch && textMatch;
                }).ToList();

                _gridMenu.Rows.Clear();
                foreach (var item in filtered)
                {
                    _gridMenu.Rows.Add(
                        item.MenuItemId,
                        item.Name,
                        item.Category,
                        $"₱{item.Price:N2}",
                        string.IsNullOrWhiteSpace(item.Badge) ? "—" : item.Badge,
                        item.DietaryTag,
                        item.IsAvailable ? "Available" : "Hidden");
                }

                _gridMenu.ClearSelection();
                if (_selectedMenuItemId.HasValue)
                {
                    foreach (DataGridViewRow r in _gridMenu.Rows)
                    {
                        if (r.Cells["MenuItemId"].Value is int id && id == _selectedMenuItemId.Value)
                        {
                            r.Selected = true;
                            break;
                        }
                    }
                }
            }
            finally
            {
                _suppressSelectionEvents = false;
            }
        }

        private void OnMenuSelectionChanged(object? sender, EventArgs e)
        {
            if (_suppressSelectionEvents || _gridMenu.SelectedRows.Count == 0) return;

            var row = _gridMenu.SelectedRows[0];
            if (row.Cells["MenuItemId"].Value is not int itemId) return;

            var item = _allMenuItems.FirstOrDefault(m => m.MenuItemId == itemId);
            if (item == null) return;

            _selectedMenuItemId = item.MenuItemId;
            _lblEditorMode.Text = $"Editing Item #{item.MenuItemId}";
            _txtItemName.Text = item.Name;
            SelectOrAddComboValue(_cmbItemCategory, item.Category);
            _numItemPrice.Value = Math.Clamp(item.Price, _numItemPrice.Minimum, _numItemPrice.Maximum);
            _cmbItemBadge.Text = string.IsNullOrWhiteSpace(item.Badge) ? "(None)" : item.Badge;
            _cmbItemDietary.Text = item.DietaryTag;
            _txtItemDescription.Text = item.Description;
            _chkItemAvailable.Checked = item.IsAvailable;

            _btnUpdateMenuItem.Enabled = true;
            _btnDeleteMenuItem.Enabled = true;
            _lblMenuFeedback.Text = "";
        }

        private void ResetEditorForNewItem()
        {
            _suppressSelectionEvents = true;
            _gridMenu.ClearSelection();
            _suppressSelectionEvents = false;

            _selectedMenuItemId = null;
            _lblEditorMode.Text = "Add New Menu Item";
            _txtItemName.Text = "";
            _cmbItemCategory.SelectedIndex = 0;
            _numItemPrice.Value = 185.00m;
            _cmbItemBadge.SelectedIndex = 0;
            _cmbItemDietary.SelectedIndex = 0;
            _txtItemDescription.Text = "";
            _chkItemAvailable.Checked = true;
            _btnUpdateMenuItem.Enabled = false;
            _btnDeleteMenuItem.Enabled = false;
            _lblMenuFeedback.Text = "";
            _txtItemName.Focus();
        }

        private void OnAddMenuItemClicked(object? sender, EventArgs e)
        {
            if (!ValidateEditorInputs()) return;

            var (success, message, created) = _repository.AddMenuItem(
                name: _txtItemName.Text,
                category: _cmbItemCategory.SelectedItem?.ToString() ?? "Coffee",
                badge: _cmbItemBadge.Text,
                dietaryTag: _cmbItemDietary.Text,
                description: _txtItemDescription.Text,
                price: _numItemPrice.Value,
                isAvailable: _chkItemAvailable.Checked);

            ShowMenuFeedback(success, message);
            if (success)
            {
                _selectedMenuItemId = created?.MenuItemId;
                RefreshMenuData();
                RefreshSalesData();
                MenuDataChanged?.Invoke();
                ResetEditorForNewItem();
                ShowMenuFeedback(true, message);
            }
        }

        private void OnUpdateMenuItemClicked(object? sender, EventArgs e)
        {
            if (!_selectedMenuItemId.HasValue)
            {
                ShowMenuFeedback(false, "Select a menu item from the table first.");
                return;
            }
            if (!ValidateEditorInputs()) return;

            var (success, message) = _repository.UpdateMenuItem(
                menuItemId: _selectedMenuItemId.Value,
                name: _txtItemName.Text,
                category: _cmbItemCategory.SelectedItem?.ToString() ?? "Coffee",
                badge: _cmbItemBadge.Text,
                dietaryTag: _cmbItemDietary.Text,
                description: _txtItemDescription.Text,
                price: _numItemPrice.Value,
                isAvailable: _chkItemAvailable.Checked);

            ShowMenuFeedback(success, message);
            if (success)
            {
                RefreshMenuData();
                RefreshSalesData();
                MenuDataChanged?.Invoke();
            }
        }

        private void OnDeleteMenuItemClicked(object? sender, EventArgs e)
        {
            if (!_selectedMenuItemId.HasValue)
            {
                ShowMenuFeedback(false, "Select a menu item to delete.");
                return;
            }

            string itemName = _txtItemName.Text.Trim();
            var confirm = MessageBox.Show(
                $"Delete '{itemName}' from the menu and database?\n\nPast order receipts will remain preserved.",
                "Confirm Delete Menu Item",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes) return;

            var (success, message) = _repository.DeleteMenuItem(_selectedMenuItemId.Value);
            if (success)
            {
                ResetEditorForNewItem();
                RefreshMenuData();
                RefreshSalesData();
                MenuDataChanged?.Invoke();
            }
            ShowMenuFeedback(success, message);
        }

        private bool ValidateEditorInputs()
        {
            if (string.IsNullOrWhiteSpace(_txtItemName.Text))
            {
                ShowMenuFeedback(false, "Please enter a menu item name.");
                return false;
            }
            if (_numItemPrice.Value <= 0)
            {
                ShowMenuFeedback(false, "Price must be greater than ₱0.00.");
                return false;
            }
            if (string.IsNullOrWhiteSpace(_txtItemDescription.Text))
            {
                ShowMenuFeedback(false, "Please enter a short item description.");
                return false;
            }
            return true;
        }

        private void ShowMenuFeedback(bool success, string message)
        {
            _lblMenuFeedback.ForeColor = success ? Color.FromArgb(38, 118, 62) : Color.Firebrick;
            _lblMenuFeedback.Text = message;
        }

        private static void SelectOrAddComboValue(ComboBox combo, string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            string clean = value.Trim();
            for (int i = 0; i < combo.Items.Count; i++)
            {
                if (combo.Items[i]?.ToString()?.Equals(clean, StringComparison.OrdinalIgnoreCase) == true)
                {
                    combo.SelectedIndex = i;
                    combo.Text = clean;
                    return;
                }
            }
            combo.Items.Add(clean);
            combo.SelectedIndex = combo.Items.Count - 1;
            combo.Text = clean;
        }
    }
}
