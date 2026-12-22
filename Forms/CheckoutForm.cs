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
        private readonly CashCounterPaymentProcessor _cashProcessor = new();
        private readonly CashlessPaymentProcessor _cashlessProcessor = new();

        private Label _lblHeader = null!;
        private ComboBox _cmbOrderType = null!;
        private Label _lblPaymentModeHeader = null!;
        private RadioButton _rbOption1 = null!;
        private RadioButton _rbOption2 = null!;
        private Label _lblPaymentRuleHint = null!;
        private ComboBox _cmbChannel = null!;
        private TextBox _txtCustomerName = null!;
        private TextBox _txtReference = null!;
        private TextBox _txtDeliveryAddress = null!;
        private Label _lblDeliveryAddress = null!;
        private CheckBox _chkRedeemReward = null!;
        private Label _lblReward = null!;
        private TextBox _txtNotes = null!;
        private Label _lblRefCaption = null!;
        private RoundedButton _btnPlace = null!;

        public CheckoutForm(ShoppingCart cart, CafeUserBase user, ICafeRepository repository)
        {
            _cart = cart;
            _user = user;
            _repository = repository;
            _activeProcessor = _cashlessProcessor;

            Text = "CafeBrew Checkout & Payment";
            ClientSize = new Size(495, 710);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = ThemePalette.CreamBg;

            InitializeComponent();
        }

        private void InitializeComponent()
        {
            var header = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = ThemePalette.EspressoDark };
            _lblHeader = new Label
            {
                Font = new Font("Georgia", 12f, FontStyle.Bold),
                ForeColor = Color.White,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };
            header.Controls.Add(_lblHeader);
            Controls.Add(header);

            int y = 74;
            Controls.Add(MakeLabel("Customer Name:", 32, y));
            _txtCustomerName = new TextBox
            {
                Location = new Point(32, y + 22),
                Size = new Size(430, 28),
                Font = new Font("Segoe UI", 10f),
                Text = _user.GetCheckoutDefaultName()
            };
            Controls.Add(_txtCustomerName);

            y += 60;
            Controls.Add(MakeLabel("Order Type:", 32, y));
            _cmbOrderType = new ComboBox
            {
                Location = new Point(32, y + 22),
                Size = new Size(430, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10f)
            };
            _cmbOrderType.Items.AddRange([ "Store Pickup", "Dine-In", "Local Delivery" ]);
            _cmbOrderType.SelectedIndex = 0;
            _cmbOrderType.SelectedIndexChanged += (s, e) => OnOrderTypeChanged();
            Controls.Add(_cmbOrderType);

            y += 60;
            _lblPaymentModeHeader = MakeLabel("Payment Mode:", 32, y);
            Controls.Add(_lblPaymentModeHeader);

            _rbOption1 = new RadioButton
            {
                Font = new Font("Segoe UI", 9.3f, FontStyle.Bold),
                Location = new Point(32, y + 23),
                Size = new Size(218, 24),
                Checked = true
            };
            _rbOption2 = new RadioButton
            {
                Font = new Font("Segoe UI", 9.3f, FontStyle.Bold),
                Location = new Point(256, y + 23),
                Size = new Size(210, 24)
            };
            _rbOption1.CheckedChanged += (s, e) => SwitchPaymentStrategy();
            _rbOption2.CheckedChanged += (s, e) => SwitchPaymentStrategy();
            Controls.Add(_rbOption1);
            Controls.Add(_rbOption2);

            _lblPaymentRuleHint = new Label
            {
                Font = new Font("Segoe UI", 8f, FontStyle.Italic),
                ForeColor = ThemePalette.CaramelTitle,
                Location = new Point(32, y + 48),
                Size = new Size(430, 18)
            };
            Controls.Add(_lblPaymentRuleHint);

            y += 74;
            Controls.Add(MakeLabel("Payment Method:", 32, y));
            _cmbChannel = new ComboBox
            {
                Location = new Point(32, y + 22),
                Size = new Size(430, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10f)
            };
            Controls.Add(_cmbChannel);

            y += 60;
            _lblRefCaption = MakeLabel("", 32, y);
            Controls.Add(_lblRefCaption);
            _txtReference = new TextBox
            {
                Location = new Point(32, y + 22),
                Size = new Size(430, 28),
                Font = new Font("Segoe UI", 10f)
            };
            Controls.Add(_txtReference);

            y += 60;
            _lblDeliveryAddress = MakeLabel("Delivery Address:", 32, y);
            Controls.Add(_lblDeliveryAddress);
            _txtDeliveryAddress = new TextBox
            {
                Location = new Point(32, y + 22),
                Size = new Size(430, 28),
                Font = new Font("Segoe UI", 10f),
                PlaceholderText = "House / unit, street, barangay, city...",
                Visible = false
            };
            Controls.Add(_txtDeliveryAddress);

            y += 60;
            _lblReward = new Label
            {
                Location = new Point(32, y),
                Size = new Size(430, 20),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = ThemePalette.TextDark
            };
            Controls.Add(_lblReward);
            _chkRedeemReward = new CheckBox
            {
                Location = new Point(32, y + 22),
                Size = new Size(430, 24),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = ThemePalette.CaramelTitle,
                Visible = _user is CustomerAccount
            };
            _chkRedeemReward.CheckedChanged += (s, e) => UpdateTotalsUi();
            Controls.Add(_chkRedeemReward);

            y += 60;
            Controls.Add(MakeLabel("Order Notes (Table #, Pickup Time, or Instructions):", 32, y));
            _txtNotes = new TextBox
            {
                Location = new Point(32, y + 22),
                Size = new Size(430, 28),
                Font = new Font("Segoe UI", 10f),
                PlaceholderText = "e.g., Table 4, Extra hot, or Gate bell instructions..."
            };
            Controls.Add(_txtNotes);

            _btnPlace = new RoundedButton
            {
                Location = new Point(32, 640),
                Size = new Size(430, 44),
                CornerRadius = 22,
                NormalBackColor = ThemePalette.EspressoDark,
                HoverBackColor = ThemePalette.CaramelTitle,
                ForeColor = Color.White
            };
            _btnPlace.Click += OnPlaceOrder;
            Controls.Add(_btnPlace);

            OnOrderTypeChanged();
        }

        private void OnOrderTypeChanged()
        {
            bool isDelivery = _cmbOrderType.SelectedItem?.ToString() == "Local Delivery";
            _lblDeliveryAddress.Visible = isDelivery;
            _txtDeliveryAddress.Visible = isDelivery;

            if (isDelivery)
            {
                _lblPaymentModeHeader.Text = "Delivery Payment (Cashless or COD):";
                _rbOption1.Text = "Pay Now (GCash / Maya / Card)";
                _rbOption2.Text = "Cash on Delivery";
                _lblPaymentRuleHint.Text = "Cash on Delivery is paid to the rider upon arrival.";
            }
            else
            {
                _lblPaymentModeHeader.Text = "At-Store Payment Mode (Cashless or Cash):";
                _rbOption1.Text = "Cashless (GCash / Maya / Card)";
                _rbOption2.Text = "Cash (Pay at Store Counter)";
                _lblPaymentRuleHint.Text = "You can switch between Cashless and Cash on the receipt.";
            }

            _rbOption1.Checked = true;
            SwitchPaymentStrategy();
            UpdateTotalsUi();
        }

        private void SwitchPaymentStrategy()
        {
            _activeProcessor = _rbOption1.Checked ? _cashlessProcessor : _cashProcessor;

            _cmbChannel.Items.Clear();
            bool isDelivery = _cmbOrderType.SelectedItem?.ToString() == "Local Delivery";
            if (!isDelivery || _rbOption1.Checked)
            {
                foreach (var channel in _activeProcessor.SupportedChannels)
                    _cmbChannel.Items.Add(channel);
            }
            else
            {
                _cmbChannel.Items.Add("Cash on Delivery");
            }

            if (_cmbChannel.Items.Count > 0)
                _cmbChannel.SelectedIndex = 0;

            _lblRefCaption.Text = _activeProcessor.ReferenceLabel;
            _txtReference.PlaceholderText = _activeProcessor.ReferencePlaceholder;
            _txtReference.Text = string.Empty;
        }

        private decimal GetDeliveryFee() =>
            _cmbOrderType.SelectedItem?.ToString() == "Local Delivery" ? 50m : 0m;

        private decimal GetRewardDiscount()
        {
            if (_chkRedeemReward.Checked && _user is CustomerAccount member && member.LoyaltyPoints >= 100)
                return 50m;
            return 0m;
        }

        private decimal GetCurrentFinalTotal()
        {
            decimal memberAndCartTotal = _cart.CalculateFinalTotal(_user) - GetRewardDiscount();
            return Math.Max(0m, memberAndCartTotal) + GetDeliveryFee();
        }

        private void UpdateTotalsUi()
        {
            decimal memberDiscount = _cart.CalculateDiscount(_user);
            decimal rewardDiscount = GetRewardDiscount();
            decimal deliveryFee = GetDeliveryFee();
            decimal finalTotal = GetCurrentFinalTotal();

            if (_user is CustomerAccount member)
            {
                _lblReward.Text = $"Reward balance: {member.LoyaltyPoints} points  •  100 points = ₱50 off";
                _chkRedeemReward.Text = member.LoyaltyPoints >= 100
                    ? "Redeem 100 points for ₱50 discount"
                    : "You need at least 100 points to redeem";
                _chkRedeemReward.Enabled = member.LoyaltyPoints >= 100;
                if (member.LoyaltyPoints < 100)
                    _chkRedeemReward.Checked = false;
            }

            string extra = memberDiscount > 0 ? " + 5% Member Perk" : "";
            if (rewardDiscount > 0) extra += " + ₱50 Reward";
            if (deliveryFee > 0) extra += " + ₱50 Delivery";

            _lblHeader.Text = $"Complete Order  •  Total: ₱{finalTotal:N2}{extra}";
            _btnPlace.Text = $"CONFIRM & PLACE ORDER (₱{finalTotal:N2})";
        }

        private static Label MakeLabel(string text, int x, int y) => new()
        {
            Text = text,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            ForeColor = ThemePalette.TextDark,
            Location = new Point(x, y),
            Size = new Size(430, 20)
        };

        private void OnPlaceOrder(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_txtCustomerName.Text))
            {
                MessageBox.Show("Please enter a customer name.", "Checkout");
                return;
            }

            bool isDelivery = _cmbOrderType.SelectedItem?.ToString() == "Local Delivery";
            if (isDelivery && string.IsNullOrWhiteSpace(_txtDeliveryAddress.Text))
            {
                MessageBox.Show("Please enter a delivery address.", "Checkout");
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
                TotalAmount = GetCurrentFinalTotal(),
                OrderType = _cmbOrderType.SelectedItem?.ToString() ?? "Store Pickup",
                DeliveryAddress = isDelivery ? _txtDeliveryAddress.Text.Trim() : null,
                DeliveryFee = GetDeliveryFee(),
                RewardPointsRedeemed = GetRewardDiscount() > 0 ? 100 : 0,
                RewardDiscount = GetRewardDiscount(),
                CustomerNotes = _txtNotes.Text.Trim(),
                OrderStatus = "Preparing",
                Items =
                [
                    .. _cart.Items.Select(c => new OrderItemRecord
                    {
                        MenuItemId = c.Item.MenuItemId,
                        ItemName = c.Item.Name,
                        UnitPrice = c.Item.Price,
                        Quantity = c.Quantity
                    })
                ]
            };

            _activeProcessor.ApplyPaymentDetails(order, selectedChannel, _txtReference.Text);
            if (isDelivery && _rbOption2.Checked)
            {
                order.PaymentStatus = "Pending (Cash on Delivery)";
                order.PaymentReference = "Pay Cash on Delivery";
            }

            var (ok, msg) = _repository.SaveOrder(order);

            if (_user is CustomerAccount member)
            {
                decimal earnableSubtotal = Math.Max(0m,
                    _cart.CalculateFinalTotal(_user) - order.RewardDiscount);
                int earnedPoints = CustomerAccount.CalculateEarnedLoyaltyPoints(earnableSubtotal);
                int redeemedPoints = order.RewardPointsRedeemed;

                if (redeemedPoints > 0)
                    member.TryRedeemLoyaltyPoints(redeemedPoints);
                if (earnedPoints > 0)
                    member.AddLoyaltyPoints(earnableSubtotal);

                _repository.AdjustLoyaltyPoints(member.UserId ?? 0, earnedPoints - redeemedPoints);
            }

            using var receiptForm = new OrderReceiptForm(
                order,
                _repository,
                ok ? "Saved to SQLite (CafeBrew.db)." : msg);
            receiptForm.ShowDialog(this);

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
