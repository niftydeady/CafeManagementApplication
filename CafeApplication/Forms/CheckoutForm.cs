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
        private readonly F2FDeliveryPaymentProcessor _f2fDeliveryProcessor = new();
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
        private TextBox _txtNotes = null!;
        private Label _lblRefCaption = null!;
        private RoundedButton _btnPlace = null!;

        private RoundedPanel _deliveryPanel = null!;
        private ComboBox _cmbBarangayPreset = null!;
        private DeliveryMapControl _deliveryMap = null!;
        private TextBox _txtDeliveryAddress = null!;
        private Label _lblAssignedBranch = null!;
        private Label _lblDistanceEta = null!;
        private Label _lblCoords = null!;
        private Label _lblDeliveryFee = null!;
        private DeliveryQuote _currentQuote = null!;
        private bool _suppressPresetEvent;

        private bool IsLocalDelivery =>
            string.Equals(_cmbOrderType?.SelectedItem?.ToString(), "Local Delivery", StringComparison.OrdinalIgnoreCase);

        public CheckoutForm(ShoppingCart cart, CafeUserBase user, ICafeRepository repository)
        {
            _cart = cart;
            _user = user;
            _repository = repository;
            _activeProcessor = _cashlessProcessor;

            var defaultPreset = DeliveryLocationService.Presets[0];
            _currentQuote = DeliveryLocationService.CalculateQuote(defaultPreset.Latitude, defaultPreset.Longitude, _cart.Subtotal);

            Text = "CafeBrew Checkout & Payment";
            ClientSize = new Size(495, 585);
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
            _cmbOrderType.Items.AddRange(new object[] { "Store Pickup", "Dine-In", "Local Delivery" });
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
                Location = new Point(32, 515),
                Size = new Size(430, 44),
                CornerRadius = 22,
                NormalBackColor = ThemePalette.EspressoDark,
                HoverBackColor = ThemePalette.CaramelTitle,
                ForeColor = Color.White
            };
            _btnPlace.Click += OnPlaceOrder;
            Controls.Add(_btnPlace);

            BuildDeliveryLocationPanel();
            OnOrderTypeChanged();
        }

        private void BuildDeliveryLocationPanel()
        {
            _deliveryPanel = new RoundedPanel
            {
                Location = new Point(490, 74),
                Size = new Size(462, 488),
                CornerRadius = 14,
                FillColor = Color.White,
                BorderColor = ThemePalette.BorderSubtle,
                Visible = false
            };

            var lblLocTitle = new Label
            {
                Text = "Delivery Location System (General Santos City)",
                Font = new Font("Georgia", 11.5f, FontStyle.Bold),
                ForeColor = ThemePalette.TextDark,
                Location = new Point(16, 14),
                Size = new Size(430, 24)
            };

            var lblPreset = MakeLabel("Barangay / Area Preset:", 16, 44);
            lblPreset.Width = 220;

            _cmbBarangayPreset = new ComboBox
            {
                Location = new Point(16, 65),
                Size = new Size(292, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.2f)
            };
            foreach (var p in DeliveryLocationService.Presets)
                _cmbBarangayPreset.Items.Add(p.Name);
            _cmbBarangayPreset.SelectedIndex = 0;
            _cmbBarangayPreset.SelectedIndexChanged += OnBarangayPresetChanged;

            var btnLocateMe = new RoundedButton
            {
                Text = "Locate Me",
                Location = new Point(316, 63),
                Size = new Size(130, 30),
                CornerRadius = 15,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                NormalBackColor = ThemePalette.CaramelTitle,
                HoverBackColor = ThemePalette.EspressoDark,
                ForeColor = Color.White
            };
            btnLocateMe.Click += (s, e) =>
            {
                double lat = 6.1142 + (Random.Shared.NextDouble() - 0.5) * 0.004;
                double lng = 125.1725 + (Random.Shared.NextDouble() - 0.5) * 0.004;
                ApplyPinnedCoordinates(lat, lng, updateAddress: true);
            };

            _deliveryMap = new DeliveryMapControl
            {
                Location = new Point(16, 102),
                Size = new Size(430, 204)
            };
            _deliveryMap.LocationPinned += (lat, lng) => ApplyPinnedCoordinates(lat, lng, updateAddress: true);

            var lblAddr = MakeLabel("Street Address / House # / Landmark (Required):", 16, 314);
            lblAddr.Width = 430;

            _txtDeliveryAddress = new TextBox
            {
                Location = new Point(16, 335),
                Size = new Size(430, 28),
                Font = new Font("Segoe UI", 9.5f),
                Text = DeliveryLocationService.Presets[0].DefaultAddress,
                PlaceholderText = "Enter street, building, house #, and nearest landmark..."
            };

            var quoteCard = new RoundedPanel
            {
                Location = new Point(16, 372),
                Size = new Size(430, 100),
                CornerRadius = 10,
                FillColor = ThemePalette.WarmCanvas,
                BorderColor = ThemePalette.BorderSubtle
            };

            _lblAssignedBranch = new Label
            {
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = ThemePalette.TextDark,
                Location = new Point(12, 10),
                Size = new Size(406, 20),
                AutoEllipsis = true
            };
            _lblDistanceEta = new Label
            {
                Font = new Font("Segoe UI", 8.8f),
                ForeColor = ThemePalette.TextMuted,
                Location = new Point(12, 32),
                Size = new Size(406, 20)
            };
            _lblCoords = new Label
            {
                Font = new Font("Segoe UI", 8.2f),
                ForeColor = ThemePalette.TextMuted,
                Location = new Point(12, 52),
                Size = new Size(406, 18)
            };
            _lblDeliveryFee = new Label
            {
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                ForeColor = ThemePalette.CaramelTitle,
                Location = new Point(12, 72),
                Size = new Size(406, 20)
            };

            quoteCard.Controls.AddRange(new Control[] { _lblAssignedBranch, _lblDistanceEta, _lblCoords, _lblDeliveryFee });

            _deliveryPanel.Controls.AddRange(new Control[]
            {
                lblLocTitle, lblPreset, _cmbBarangayPreset, btnLocateMe,
                _deliveryMap, lblAddr, _txtDeliveryAddress, quoteCard
            });
            Controls.Add(_deliveryPanel);

            RefreshDeliveryQuoteDisplay();
        }

        private void OnBarangayPresetChanged(object? sender, EventArgs e)
        {
            if (_suppressPresetEvent || _cmbBarangayPreset.SelectedIndex < 0) return;
            var preset = DeliveryLocationService.Presets[_cmbBarangayPreset.SelectedIndex];
            _txtDeliveryAddress.Text = preset.DefaultAddress;
            ApplyPinnedCoordinates(preset.Latitude, preset.Longitude, updateAddress: false);
        }

        private void ApplyPinnedCoordinates(double lat, double lng, bool updateAddress)
        {
            _currentQuote = DeliveryLocationService.CalculateQuote(lat, lng, _cart.Subtotal);
            _deliveryMap.SetQuote(_currentQuote);

            var nearestPreset = DeliveryLocationService.FindNearestPreset(lat, lng);
            _suppressPresetEvent = true;
            try
            {
                int idx = _cmbBarangayPreset.Items.IndexOf(nearestPreset.Name);
                if (idx >= 0) _cmbBarangayPreset.SelectedIndex = idx;
                if (updateAddress)
                {
                    _txtDeliveryAddress.Text = nearestPreset.DefaultAddress;
                }
            }
            finally
            {
                _suppressPresetEvent = false;
            }

            RefreshDeliveryQuoteDisplay();
            UpdateTotalsUi();
        }

        private void RefreshDeliveryQuoteDisplay()
        {
            _deliveryMap.SetQuote(_currentQuote);
            _lblAssignedBranch.Text = $"Nearest Branch: {_currentQuote.AssignedBranchName}";
            _lblDistanceEta.Text = $"Distance: {_currentQuote.DistanceKm:0.0} km  •  Estimated Arrival: ~{_currentQuote.EstimatedMinutes} mins";
            _lblCoords.Text = $"Pinned GPS: {_currentQuote.CustomerLatitude:0.00000}, {_currentQuote.CustomerLongitude:0.00000}  ({_currentQuote.DetectedArea})";
            _lblDeliveryFee.Text = _currentQuote.IsFreeDelivery
                ? "Delivery Fee: FREE (Orders ₱800+ qualify for free delivery!)"
                : $"Delivery Fee: ₱{_currentQuote.DeliveryFee:N2}  (Free at ₱{DeliveryLocationService.FreeDeliveryThreshold:N0}+)";
        }

        private void OnOrderTypeChanged()
        {
            bool delivery = IsLocalDelivery;

            if (delivery)
            {
                _lblPaymentModeHeader.Text = "Delivery Payment Mode (F2F or Cashless Only):";
                _rbOption1.Text = "F2F (Face-to-Face on Delivery)";
                _rbOption2.Text = "Cashless (GCash / Maya / Card)";
                _lblPaymentRuleHint.Text = "Local Delivery accepts F2F (on delivery) and Cashless payments only.";
                _deliveryPanel.Visible = true;
                ClientSize = new Size(976, 585);
            }
            else
            {
                _lblPaymentModeHeader.Text = "At-Store Payment Mode (Cashless or Cash):";
                _rbOption1.Text = "Cashless (GCash / Maya / Card)";
                _rbOption2.Text = "Cash (Pay at Store Counter)";
                _lblPaymentRuleHint.Text = "You can also switch between Cashless & Cash right on your receipt.";
                _deliveryPanel.Visible = false;
                ClientSize = new Size(495, 585);
            }

            if (Owner != null)
            {
                var wa = Screen.FromControl(Owner).WorkingArea;
                int nx = Math.Clamp(Owner.Left + (Owner.Width - Width) / 2, wa.Left, Math.Max(wa.Left, wa.Right - Width));
                int ny = Math.Clamp(Owner.Top + (Owner.Height - Height) / 2, wa.Top, Math.Max(wa.Top, wa.Bottom - Height));
                Location = new Point(nx, ny);
            }

            _rbOption1.Checked = true;
            SwitchPaymentStrategy();
            UpdateTotalsUi();
        }

        private void SwitchPaymentStrategy()
        {
            if (IsLocalDelivery)
            {
                _activeProcessor = _rbOption1.Checked ? _f2fDeliveryProcessor : _cashlessProcessor;
            }
            else
            {
                _activeProcessor = _rbOption1.Checked ? _cashlessProcessor : _cashProcessor;
            }

            _cmbChannel.Items.Clear();
            foreach (var channel in _activeProcessor.SupportedChannels)
                _cmbChannel.Items.Add(channel);

            if (_cmbChannel.Items.Count > 0)
                _cmbChannel.SelectedIndex = 0;

            _lblRefCaption.Text = _activeProcessor.ReferenceLabel;
            _txtReference.PlaceholderText = _activeProcessor.ReferencePlaceholder;
            _txtReference.Text = string.Empty;
        }

        private decimal GetCurrentFinalTotal()
        {
            decimal baseTotal = _cart.CalculateFinalTotal(_user);
            decimal deliveryFee = IsLocalDelivery ? _currentQuote.DeliveryFee : 0m;
            return baseTotal + deliveryFee;
        }

        private void UpdateTotalsUi()
        {
            decimal discount = _cart.CalculateDiscount(_user);
            decimal finalTotal = GetCurrentFinalTotal();

            string extra = discount > 0 ? " (5% Member Perk)" : "";
            if (IsLocalDelivery)
                extra += _currentQuote.IsFreeDelivery ? " • Free Delivery" : $" • +₱{_currentQuote.DeliveryFee:N0} Delivery";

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

            if (IsLocalDelivery && string.IsNullOrWhiteSpace(_txtDeliveryAddress.Text))
            {
                MessageBox.Show("Please pin a location and enter your street address / landmark for Local Delivery.", "Delivery Location Required");
                _txtDeliveryAddress.Focus();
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

            if (IsLocalDelivery)
            {
                order.DeliveryAddress = _txtDeliveryAddress.Text.Trim();
                order.DeliveryBranch = _currentQuote.AssignedBranchName;
                order.DeliveryLatitude = _currentQuote.CustomerLatitude;
                order.DeliveryLongitude = _currentQuote.CustomerLongitude;
                order.DeliveryDistanceKm = _currentQuote.DistanceKm;
                order.DeliveryFee = _currentQuote.DeliveryFee;
                order.EstimatedDeliveryMinutes = _currentQuote.EstimatedMinutes;
            }

            _activeProcessor.ApplyPaymentDetails(order, selectedChannel, _txtReference.Text);

            var (ok, msg) = _repository.SaveOrder(order);

            if (_user is CustomerAccount member)
            {
                member.AddLoyaltyPoints(order.TotalAmount);
            }

            using var receiptForm = new OrderReceiptForm(
                order,
                _repository,
                ok ? "Saved to MySQL (CafeBrewDB)." : msg);
            receiptForm.ShowDialog(this);

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
