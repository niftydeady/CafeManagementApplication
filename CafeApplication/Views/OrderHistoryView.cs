using CafeApplication.Data;
using CafeApplication.Forms;
using CafeApplication.Models;
using CafeApplication.UI;

namespace CafeApplication.Views
{
    public class OrderHistoryView : BasePageView
    {
        public event Action? SwitchAccountRequested;

        private readonly ICafeRepository _repository;
        private CafeUserBase _currentUser;
        private List<OrderRecord> _loadedOrders = new();
        private readonly BufferedPanel _topBar;
        private readonly Label _lblTitle;
        private readonly RoundedButton _btnViewReceipt;
        private readonly RoundedButton _btnSwitchAccount;
        private readonly DataGridView _grid;

        public OrderHistoryView(CafeUserBase currentUser, ICafeRepository repository)
            : base(ThemePalette.WarmCanvas)
        {
            _currentUser = currentUser;
            _repository = repository;
            Padding = new Padding(70, 36, 70, 36);

            _topBar = new BufferedPanel
            {
                Dock = DockStyle.Top,
                Height = 52,
                BackColor = ThemePalette.WarmCanvas
            };

            _lblTitle = new Label
            {
                Font = new Font("Georgia", 19.5f, FontStyle.Bold),
                ForeColor = ThemePalette.TextDark,
                Location = new Point(0, 6),
                Size = new Size(500, 38)
            };

            _btnViewReceipt = new RoundedButton
            {
                Text = "View Receipt / Payment",
                Size = new Size(176, 34),
                CornerRadius = 17,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                NormalBackColor = ThemePalette.CaramelTitle,
                HoverBackColor = ThemePalette.EspressoDark,
                ForeColor = Color.White,
                Enabled = false
            };
            _btnViewReceipt.Click += (s, e) => OpenSelectedReceipt();

            _btnSwitchAccount = new RoundedButton
            {
                Text = "Change Account",
                Size = new Size(134, 34),
                CornerRadius = 17,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                NormalBackColor = ThemePalette.EspressoDark,
                HoverBackColor = ThemePalette.CaramelTitle,
                ForeColor = Color.White
            };
            _btnSwitchAccount.Click += (s, e) => SwitchAccountRequested?.Invoke();

            _topBar.Controls.Add(_lblTitle);
            _topBar.Controls.Add(_btnViewReceipt);
            _topBar.Controls.Add(_btnSwitchAccount);
            _topBar.Resize += (s, e) =>
            {
                _btnSwitchAccount.Location = new Point(Math.Max(0, _topBar.Width - _btnSwitchAccount.Width), 8);
                _btnViewReceipt.Location = new Point(Math.Max(0, _btnSwitchAccount.Left - _btnViewReceipt.Width - 10), 8);
                _lblTitle.Width = Math.Max(200, _btnViewReceipt.Left - 16);
            };

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                GridColor = ThemePalette.BorderSubtle,
                ReadOnly = true,
                MultiSelect = false,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                EnableHeadersVisualStyles = false,
                Font = new Font("Segoe UI", 9.3f),
                RowTemplate = { Height = 36 }
            };

            _grid.ColumnHeadersHeight = 40;
            _grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            _grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = ThemePalette.EspressoDark,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
            _grid.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.White,
                ForeColor = ThemePalette.TextDark,
                SelectionBackColor = Color.FromArgb(242, 231, 216),
                SelectionForeColor = ThemePalette.EspressoDark
            };

            _grid.Columns.Add("OrderId", "ID");
            _grid.Columns["OrderId"]!.Visible = false;
            _grid.Columns.Add("OrderNumber", "Order #");
            _grid.Columns.Add("OrderType", "Order Type");
            _grid.Columns.Add("DeliveryInfo", "Location / Store");
            _grid.Columns.Add("PaymentCategory", "Payment Mode");
            _grid.Columns.Add("PaymentMethod", "Method");
            _grid.Columns.Add("PaymentStatus", "Payment Status");
            _grid.Columns.Add("OrderStatus", "Order Status");
            _grid.Columns.Add("TotalAmount", "Total");
            _grid.Columns.Add("CreatedAt", "Date");

            _grid.SelectionChanged += (s, e) => _btnViewReceipt.Enabled = _grid.SelectedRows.Count > 0;
            _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) OpenSelectedReceipt(); };

            Controls.Add(_grid);
            Controls.Add(_topBar);

            UpdateTitle();
        }

        public void UpdateUser(CafeUserBase user)
        {
            _currentUser = user;
            UpdateTitle();
        }

        private void UpdateTitle()
        {
            _lblTitle.Text = _currentUser.IsRegisteredMember
                ? $"Order History — {_currentUser.FullName}"
                : "Recent CafeBrew Orders";
        }

        public override void OnViewActivated()
        {
            UpdateTitle();
            _grid.Rows.Clear();
            _loadedOrders = _repository.GetOrdersForUser(_currentUser.UserId);
            foreach (var o in _loadedOrders)
            {
                string loc = o.IsAtStoreOrder
                    ? "At-Store Counter"
                    : (string.IsNullOrWhiteSpace(o.DeliveryAddress) ? "Local Delivery" : o.DeliveryAddress);

                _grid.Rows.Add(
                    o.OrderId,
                    o.OrderNumber,
                    o.OrderType,
                    loc,
                    o.PaymentCategory,
                    o.PaymentMethod,
                    o.PaymentStatus,
                    o.OrderStatus,
                    $"₱{o.TotalAmount:N2}",
                    o.CreatedAt.ToString("MMM dd, yyyy hh:mm tt"));
            }
            _btnViewReceipt.Enabled = _grid.SelectedRows.Count > 0;
        }

        private void OpenSelectedReceipt()
        {
            if (_grid.SelectedRows.Count == 0) return;
            if (_grid.SelectedRows[0].Cells["OrderId"].Value is not int orderId) return;

            var order = _loadedOrders.FirstOrDefault(o => o.OrderId == orderId);
            if (order == null) return;

            using var receiptForm = new OrderReceiptForm(order, _repository);
            receiptForm.ShowDialog(FindForm());
            if (receiptForm.PaymentWasUpdated)
            {
                OnViewActivated();
            }
        }
    }
}
