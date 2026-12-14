using CafeApplication.Data;
using CafeApplication.Models;
using CafeApplication.Payments;
using CafeApplication.UI;

namespace CafeApplication.Forms
{
    public class CheckoutForm : Form
    {
        private readonly ShoppingCart _cart;
        private readonly CafeUserBase _user;
        private readonly ICafeRepository _repository;

        private IPaymentProcessor _activeProcessor;
        private readonly IPaymentProcessor _f2fProcessor = new F2FCounterPaymentProcessor();
        private readonly IPaymentProcessor _onlineProcessor = new OnlinePaymentProcessor();

        private ComboBox _cmbOrderType = null!;
        private RadioButton _rbF2F = null!;
        private RadioButton _rbOnline = null!;
        private ComboBox _cmbChannel = null!;
        private TextBox _txtCustomerName = null!;
        private TextBox _txtReference = null!;
        private TextBox _txtNotes = null!;
        private Label _lblRefCaption = null!;

        public CheckoutForm(ShoppingCart cart, CafeUserBase user, ICafeRepository repository)
        {
            _cart = cart;
            _user = user;
            _repository = repository;
            _activeProcessor = _f2fProcessor;

            Text = "CafeBrew Checkout & Payment";
            Size = new Size(500, 575);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = ThemePalette.CreamBg;

            InitializeComponent();
        }

        private void InitializeComponent()
        {
            decimal discount = _cart.CalculateDiscount(_user);
            decimal finalTotal = _cart.CalculateFinalTotal(_user);

            var header = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = ThemePalette.EspressoDark };
            var lblHeader = new Label
            {
                Text = discount > 0
                    ? $"Complete Order  •  Total: ₱{finalTotal:N2} (5% Member Perk)"
                    : $"Complete Your Order  •  Total: ₱{finalTotal:N2}",
                Font = new Font("Georgia", 12f, FontStyle.Bold),
                ForeColor = Color.White,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };
            header.Controls.Add(lblHeader);
            Controls.Add(header);

            int y = 74;
            Controls.Add(MakeLabel("Customer Name:", 32, y));
            _txtCustomerName = new TextBox
            {
                Location = new Point(32, y + 22),
                Size = new Size(420, 28),
                Font = new Font("Segoe UI", 10f),
                Text = _user.GetCheckoutDefaultName()
            };
            Controls.Add(_txtCustomerName);

            y += 62;
            Controls.Add(MakeLabel("Order Type:", 32, y));
            _cmbOrderType = new ComboBox
            {
                Location = new Point(32, y + 22),
                Size = new Size(420, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10f)
            };
            _cmbOrderType.Items.AddRange(new object[] { "Store Pickup", "Dine-In", "Local Delivery" });
            _cmbOrderType.SelectedIndex = 0;
            Controls.Add(_cmbOrderType);

            y += 62;
            Controls.Add(MakeLabel("Payment Mode (Face-to-Face or Online):", 32, y));
            _rbF2F = new RadioButton
            {
                Text = "Face-to-Face (F2F / Pay at Counter)",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Location = new Point(32, y + 24),
                Size = new Size(245, 24),
                Checked = true
            };
            _rbOnline = new RadioButton
            {
                Text = "Online Payment",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Location = new Point(285, y + 24),
                Size = new Size(165, 24)
            };
            _rbF2F.CheckedChanged += (s, e) => SwitchPaymentStrategy();
            _rbOnline.CheckedChanged += (s, e) => SwitchPaymentStrategy();
            Controls.Add(_rbF2F);
            Controls.Add(_rbOnline);

            y += 60;
            Controls.Add(MakeLabel("Payment Method:", 32, y));
            _cmbChannel = new ComboBox
            {
                Location = new Point(32, y + 22),
                Size = new Size(420, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10f)
            };
            Controls.Add(_cmbChannel);

            y += 62;
            _lblRefCaption = MakeLabel("", 32, y);
            Controls.Add(_lblRefCaption);
            _txtReference = new TextBox
            {
                Location = new Point(32, y + 22),
                Size = new Size(420, 28),
                Font = new Font("Segoe UI", 10f)
            };
            Controls.Add(_txtReference);

            y += 62;
            Controls.Add(MakeLabel("Order Notes (Table #, Pickup Time, or Address):", 32, y));
            _txtNotes = new TextBox
            {
                Location = new Point(32, y + 22),
                Size = new Size(420, 28),
                Font = new Font("Segoe UI", 10f),
                PlaceholderText = "e.g., Table 4, Extra hot, or Delivery address..."
            };
            Controls.Add(_txtNotes);

            var btnPlace = new RoundedButton
            {
                Text = $"CONFIRM & PLACE ORDER (₱{finalTotal:N2})",
                Location = new Point(32, 464),
                Size = new Size(420, 44),
                CornerRadius = 8,
                NormalBackColor = ThemePalette.EspressoDark,
                HoverBackColor = ThemePalette.CaramelTitle,
                ForeColor = Color.White
            };
            btnPlace.Click += OnPlaceOrder;
            Controls.Add(btnPlace);

            SwitchPaymentStrategy();
        }

        private static Label MakeLabel(string text, int x, int y) => new()
        {
            Text = text,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            ForeColor = ThemePalette.TextDark,
            Location = new Point(x, y),
            Size = new Size(420, 20)
        };

        private void SwitchPaymentStrategy()
        {
            _activeProcessor = _rbOnline.Checked ? _onlineProcessor : _f2fProcessor;

            _cmbChannel.Items.Clear();
            foreach (var channel in _activeProcessor.SupportedChannels)
                _cmbChannel.Items.Add(channel);

            _cmbChannel.SelectedIndex = 0;
            _lblRefCaption.Text = _activeProcessor.ReferenceLabel;
            _txtReference.PlaceholderText = _activeProcessor.ReferencePlaceholder;
        }

        private void OnPlaceOrder(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_txtCustomerName.Text))
            {
                MessageBox.Show("Please enter a customer name.", "Checkout");
                return;
            }

            string selectedChannel = _cmbChannel.SelectedItem?.ToString() ?? string.Empty;

            var (isValid, errorMessage) = _activeProcessor.Validate(selectedChannel, _txtReference.Text);
            if (!isValid)
            {
                MessageBox.Show(errorMessage, "Payment Validation");
                return;
            }

            var order = new OrderRecord
            {
                OrderNumber = PaymentProcessorBase.GenerateOrderNumber(),
                UserId = _user.UserId,
                CustomerName = _txtCustomerName.Text.Trim(),
                TotalAmount = _cart.CalculateFinalTotal(_user),
                OrderType = _cmbOrderType.SelectedItem?.ToString() ?? "Store Pickup",
                CustomerNotes = _txtNotes.Text.Trim(),
                OrderStatus = "Preparing",
                Items = _cart.Items.Select(c => new OrderItemRecord
                {
                    MenuItemId = c.Item.MenuItemId,
                    ItemName = c.Item.Name,
                    UnitPrice = c.Item.Price,
                    Quantity = c.Quantity
                }).ToList()
            };

            _activeProcessor.ApplyPaymentDetails(order, selectedChannel, _txtReference.Text);

            var (ok, msg) = _repository.SaveOrder(order);

            if (_user is CustomerAccount member)
            {
                member.AddLoyaltyPoints(order.TotalAmount);
            }

            string receipt =
                $"CAFEBREW ORDER RECEIPT\n" +
                $"----------------------------------------\n" +
                $"Order Number:   {order.OrderNumber}\n" +
                $"Customer:       {order.CustomerName}\n" +
                $"Order Type:     {order.OrderType}\n" +
                $"Payment Mode:   {order.PaymentCategory} ({order.PaymentMethod})\n" +
                $"Payment Status: {order.PaymentStatus}\n" +
                $"Total Amount:   ₱{order.TotalAmount:N2}\n" +
                $"----------------------------------------\n" +
                (ok ? "Saved to SQL Server (CafeBrewDB)." : $"Note: {msg}");

            MessageBox.Show(receipt, "Order Confirmed!", MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
