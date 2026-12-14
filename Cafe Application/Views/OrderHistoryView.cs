using CafeApplication.Data;
using CafeApplication.Models;
using CafeApplication.UI;

namespace CafeApplication.Views
{
    public class OrderHistoryView : BasePageView
    {
        private readonly ICafeRepository _repository;
        private CafeUserBase _currentUser;
        private readonly Label _lblTitle;
        private readonly DataGridView _grid;

        public OrderHistoryView(CafeUserBase currentUser, ICafeRepository repository)
            : base(ThemePalette.WarmCanvas)
        {
            _currentUser = currentUser;
            _repository = repository;
            Padding = new Padding(90, 40, 90, 40);

            _lblTitle = new Label
            {
                Font = new Font("Georgia", 20f, FontStyle.Bold),
                ForeColor = ThemePalette.TextDark,
                Dock = DockStyle.Top,
                Height = 46
            };

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                Font = new Font("Segoe UI", 9.5f)
            };

            _grid.Columns.Add("OrderNumber", "Order #");
            _grid.Columns.Add("OrderType", "Order Type");
            _grid.Columns.Add("PaymentCategory", "Payment Mode");
            _grid.Columns.Add("PaymentMethod", "Method");
            _grid.Columns.Add("PaymentStatus", "Payment Status");
            _grid.Columns.Add("TotalAmount", "Total");
            _grid.Columns.Add("CreatedAt", "Date");

            Controls.Add(_grid);
            Controls.Add(_lblTitle);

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
            var orders = _repository.GetOrdersForUser(_currentUser.UserId);
            foreach (var o in orders)
            {
                _grid.Rows.Add(
                    o.OrderNumber,
                    o.OrderType,
                    o.PaymentCategory,
                    o.PaymentMethod,
                    o.PaymentStatus,
                    $"₱{o.TotalAmount:N2}",
                    o.CreatedAt.ToString("MMM dd, yyyy hh:mm tt"));
            }
        }
    }
}
