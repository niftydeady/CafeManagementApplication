using System.ComponentModel;
using CafeApplication.Data;
using CafeApplication.Models;
using CafeApplication.Payments;
using CafeApplication.UI;

namespace CafeApplication.Forms
{
    public class OrderReceiptForm : Form
    {
        private readonly OrderRecord _order;
        private readonly ICafeRepository _repository;
        private readonly string _footerStatusText;

        private readonly CashlessPaymentProcessor _cashlessProcessor = new();
        private readonly CashCounterPaymentProcessor _cashProcessor = new();

        private Label _lblPaymentSummary = null!;
        private Label _lblPaymentStatus = null!;
        private RadioButton? _rbSwitchCashless;
        private RadioButton? _rbSwitchCash;
        private ComboBox? _cmbCashlessChannel;
        private TextBox? _txtCashlessRef;
        private Label? _lblSwitchFeedback;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool PaymentWasUpdated { get; private set; }

        public OrderReceiptForm(OrderRecord order, ICafeRepository repository, string? footerStatusText = null)
        {
            _order = order;
            _repository = repository;
            _footerStatusText = footerStatusText ?? (repository.IsConnected
                ? "Synced with MySQL (CafeBrewDB)."
                : "Local Session Mode.");

            Text = $"CafeBrew Receipt — {order.OrderNumber}";
            ClientSize = new Size(540, order.IsAtStoreOrder ? 680 : 610);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = ThemePalette.CreamBg;
            DoubleBuffered = true;

            BuildUi();
        }

        private void BuildUi()
        {
            var header = new BufferedPanel { Dock = DockStyle.Top, Height = 64, BackColor = ThemePalette.EspressoDark };
            var lblTitle = new Label
            {
                Text = $"CAFEBREW RECEIPT  •  {_order.OrderNumber}",
                Font = new Font("Georgia", 12.5f, FontStyle.Bold),
                ForeColor = Color.White,
                Dock = DockStyle.Top,
                Height = 36,
                TextAlign = ContentAlignment.BottomCenter
            };
            var lblSub = new Label
            {
                Text = $"{_order.OrderType}  •  {_order.CreatedAt:MMM dd, yyyy hh:mm tt}  •  Status: {_order.OrderStatus}",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(220, 206, 188),
                Dock = DockStyle.Bottom,
                Height = 24,
                TextAlign = ContentAlignment.TopCenter
            };
            header.Controls.Add(lblTitle);
            header.Controls.Add(lblSub);

            var scroll = new SmoothScrollPanel
            {
                Dock = DockStyle.Fill,
                BackColor = ThemePalette.CreamBg
            };
            scroll.EnableVerticalAutoScroll();

            int y = 16;
            int cardX = 20;
            int cardW = 480;

            var summaryCard = new RoundedPanel
            {
                Location = new Point(cardX, y),
                Size = new Size(cardW, 118),
                CornerRadius = 12,
                FillColor = Color.White,
                BorderColor = ThemePalette.BorderSubtle
            };
            summaryCard.Controls.Add(MakeInfoLabel($"Customer: {_order.CustomerName}", 14, 12, true));
            _lblPaymentSummary = MakeInfoLabel(FormatPaymentSummary(), 14, 38, false);
            _lblPaymentStatus = MakeInfoLabel($"Payment Status: {_order.PaymentStatus}", 14, 62, true, ThemePalette.CaramelTitle);
            summaryCard.Controls.Add(_lblPaymentSummary);
            summaryCard.Controls.Add(_lblPaymentStatus);

            if (!string.IsNullOrWhiteSpace(_order.CustomerNotes))
            {
                summaryCard.Controls.Add(MakeInfoLabel($"Notes: {_order.CustomerNotes}", 14, 88, false, ThemePalette.TextMuted));
            }
            scroll.Controls.Add(summaryCard);
            y += summaryCard.Height + 12;

            if (!_order.IsAtStoreOrder && !string.IsNullOrWhiteSpace(_order.DeliveryAddress))
            {
                var delCard = new RoundedPanel
                {
                    Location = new Point(cardX, y),
                    Size = new Size(cardW, 108),
                    CornerRadius = 12,
                    FillColor = Color.FromArgb(255, 250, 242),
                    BorderColor = ThemePalette.CaramelTitle
                };
                delCard.Controls.Add(MakeInfoLabel("DELIVERY LOCATION DETAILS", 14, 10, true, ThemePalette.CaramelTitle));
                delCard.Controls.Add(MakeInfoLabel($"Address: {_order.DeliveryAddress}", 14, 34, false));
                string branchLine = string.IsNullOrWhiteSpace(_order.DeliveryBranch)
                    ? "Assigned Branch: Nearest CafeBrew Branch"
                    : $"Branch: {_order.DeliveryBranch}  •  {_order.DeliveryDistanceKm:0.0} km (~{_order.EstimatedDeliveryMinutes} mins)";
                delCard.Controls.Add(MakeInfoLabel(branchLine, 14, 58, false, ThemePalette.TextMuted));
                if (_order.DeliveryLatitude.HasValue && _order.DeliveryLongitude.HasValue)
                {
                    delCard.Controls.Add(MakeInfoLabel(
                        $"Pinned GPS: {_order.DeliveryLatitude:0.00000}, {_order.DeliveryLongitude:0.00000}  •  Delivery Payment: F2F / Cashless Only",
                        14, 80, false, ThemePalette.TextMuted));
                }
                scroll.Controls.Add(delCard);
                y += delCard.Height + 12;
            }

            int itemRows = Math.Max(1, _order.Items.Count);
            int itemsCardH = 42 + itemRows * 24 + 82;
            var itemsCard = new RoundedPanel
            {
                Location = new Point(cardX, y),
                Size = new Size(cardW, itemsCardH),
                CornerRadius = 12,
                FillColor = Color.White,
                BorderColor = ThemePalette.BorderSubtle
            };
            itemsCard.Controls.Add(MakeInfoLabel("ITEMS ORDERED", 14, 12, true, ThemePalette.TextMuted));

            int iy = 38;
            if (_order.Items.Count == 0)
            {
                itemsCard.Controls.Add(MakeInfoLabel(_order.ItemsSummary, 14, iy, false));
                iy += 24;
            }
            else
            {
                foreach (var item in _order.Items)
                {
                    var lblLeft = new Label
                    {
                        Text = $"{item.Quantity}×  {item.ItemName}",
                        Font = new Font("Segoe UI", 9.2f),
                        ForeColor = ThemePalette.TextDark,
                        Location = new Point(14, iy),
                        Size = new Size(320, 22),
                        AutoEllipsis = true
                    };
                    var lblRight = new Label
                    {
                        Text = $"₱{(item.UnitPrice * item.Quantity):N2}",
                        Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                        ForeColor = ThemePalette.TextDark,
                        Location = new Point(340, iy),
                        Size = new Size(124, 22),
                        TextAlign = ContentAlignment.MiddleRight
                    };
                    itemsCard.Controls.Add(lblLeft);
                    itemsCard.Controls.Add(lblRight);
                    iy += 24;
                }
            }

            itemsCard.Controls.Add(new Panel { Location = new Point(14, iy + 4), Size = new Size(cardW - 28, 1), BackColor = ThemePalette.BorderSubtle });
            iy += 12;

            string subLine = $"Subtotal: ₱{_order.ItemsSubtotal:N2}";
            if (_order.DiscountAmount > 0) subLine += $"   •   Member Perk: -₱{_order.DiscountAmount:N2}";
            if (!_order.IsAtStoreOrder) subLine += $"   •   Delivery: {(_order.DeliveryFee == 0 ? "FREE" : $"₱{_order.DeliveryFee:N2}")}";
            itemsCard.Controls.Add(MakeInfoLabel(subLine, 14, iy, false, ThemePalette.TextMuted));
            iy += 24;

            itemsCard.Controls.Add(new Label
            {
                Text = $"TOTAL AMOUNT:  ₱{_order.TotalAmount:N2}",
                Font = new Font("Georgia", 12.5f, FontStyle.Bold),
                ForeColor = ThemePalette.EspressoDark,
                Location = new Point(14, iy),
                Size = new Size(cardW - 28, 28)
            });

            scroll.Controls.Add(itemsCard);
            y += itemsCard.Height + 12;

            if (_order.IsAtStoreOrder)
            {
                bool canSwitch = !_order.OrderStatus.Equals("Completed", StringComparison.OrdinalIgnoreCase)
                              && !_order.OrderStatus.Equals("Cancelled", StringComparison.OrdinalIgnoreCase);

                var switchCard = new RoundedPanel
                {
                    Location = new Point(cardX, y),
                    Size = new Size(cardW, canSwitch ? 196 : 68),
                    CornerRadius = 12,
                    FillColor = Color.FromArgb(255, 250, 242),
                    BorderColor = ThemePalette.CaramelTitle
                };

                switchCard.Controls.Add(MakeInfoLabel(
                    "AT-STORE PAYMENT OPTION  •  SWITCH CASHLESS ↔ CASH",
                    14, 12, true, ThemePalette.CaramelTitle));

                if (!canSwitch)
                {
                    switchCard.Controls.Add(MakeInfoLabel(
                        $"This order is {_order.OrderStatus}; payment mode is finalized.",
                        14, 36, false, ThemePalette.TextMuted));
                }
                else
                {
                    bool currentlyCashless = _order.PaymentCategory.Equals("Cashless", StringComparison.OrdinalIgnoreCase)
                                          || _order.PaymentCategory.Equals("Online", StringComparison.OrdinalIgnoreCase);

                    _rbSwitchCashless = new RadioButton
                    {
                        Text = "Cashless (GCash / Maya / Card)",
                        Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                        Location = new Point(16, 38),
                        Size = new Size(240, 24),
                        Checked = currentlyCashless
                    };
                    _rbSwitchCash = new RadioButton
                    {
                        Text = "Cash (Pay at Counter)",
                        Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                        Location = new Point(268, 38),
                        Size = new Size(192, 24),
                        Checked = !currentlyCashless
                    };

                    _cmbCashlessChannel = new ComboBox
                    {
                        Location = new Point(16, 70),
                        Size = new Size(205, 28),
                        DropDownStyle = ComboBoxStyle.DropDownList,
                        Font = new Font("Segoe UI", 9.2f)
                    };
                    foreach (var ch in _cashlessProcessor.SupportedChannels)
                        _cmbCashlessChannel.Items.Add(ch);
                    int idx = _cmbCashlessChannel.Items.IndexOf(_order.PaymentMethod);
                    _cmbCashlessChannel.SelectedIndex = idx >= 0 ? idx : 0;

                    _txtCashlessRef = new TextBox
                    {
                        Location = new Point(232, 70),
                        Size = new Size(232, 28),
                        Font = new Font("Segoe UI", 9.2f),
                        PlaceholderText = "Cashless Ref # / Card Last 4",
                        Text = currentlyCashless ? (_order.PaymentReference ?? "") : ""
                    };

                    void SyncSwitchInputs()
                    {
                        bool cashless = _rbSwitchCashless.Checked;
                        _cmbCashlessChannel.Enabled = cashless;
                        _txtCashlessRef.Enabled = cashless;
                        _txtCashlessRef.PlaceholderText = cashless
                            ? "Cashless Ref # / Card Last 4 (Required)"
                            : "Cash will be collected at the counter";
                    }

                    _rbSwitchCashless.CheckedChanged += (s, e) => SyncSwitchInputs();
                    _rbSwitchCash.CheckedChanged += (s, e) => SyncSwitchInputs();
                    SyncSwitchInputs();

                    var btnApplyPayment = new RoundedButton
                    {
                        Text = "APPLY PAYMENT CHOICE",
                        Location = new Point(16, 110),
                        Size = new Size(448, 36),
                        CornerRadius = 18,
                        Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                        NormalBackColor = ThemePalette.EspressoDark,
                        HoverBackColor = ThemePalette.CaramelTitle,
                        ForeColor = Color.White
                    };
                    btnApplyPayment.Click += OnApplyAtStorePaymentSwitch;

                    _lblSwitchFeedback = new Label
                    {
                        Text = "Switch anytime before pickup/completion — syncs live with CafeBrewDB.",
                        Font = new Font("Segoe UI", 8.2f, FontStyle.Italic),
                        ForeColor = ThemePalette.TextMuted,
                        Location = new Point(16, 154),
                        Size = new Size(448, 28)
                    };

                    switchCard.Controls.AddRange(new Control[]
                    {
                        _rbSwitchCashless, _rbSwitchCash, _cmbCashlessChannel, _txtCashlessRef,
                        btnApplyPayment, _lblSwitchFeedback
                    });
                }

                scroll.Controls.Add(switchCard);
                y += switchCard.Height + 12;
            }

            var lblDbNote = new Label
            {
                Text = _footerStatusText,
                Font = new Font("Segoe UI", 8.2f),
                ForeColor = ThemePalette.TextMuted,
                Location = new Point(cardX, y),
                Size = new Size(cardW, 20),
                TextAlign = ContentAlignment.MiddleCenter
            };
            scroll.Controls.Add(lblDbNote);
            scroll.AutoScrollMinSize = new Size(0, y + 36);

            var footer = new BufferedPanel { Dock = DockStyle.Bottom, Height = 58, BackColor = ThemePalette.CreamBg };
            var btnDone = new RoundedButton
            {
                Text = "DONE",
                Size = new Size(180, 38),
                Location = new Point((ClientSize.Width - 180) / 2, 10),
                CornerRadius = 19,
                NormalBackColor = ThemePalette.EspressoDark,
                HoverBackColor = ThemePalette.CaramelTitle,
                ForeColor = Color.White
            };
            btnDone.Click += (s, e) =>
            {
                DialogResult = DialogResult.OK;
                Close();
            };
            footer.Controls.Add(btnDone);
            footer.Resize += (s, e) => btnDone.Location = new Point((footer.ClientSize.Width - btnDone.Width) / 2, 10);

            Controls.Add(scroll);
            Controls.Add(footer);
            Controls.Add(header);
        }

        private void OnApplyAtStorePaymentSwitch(object? sender, EventArgs e)
        {
            if (_rbSwitchCashless == null || _cmbCashlessChannel == null || _txtCashlessRef == null || _lblSwitchFeedback == null)
                return;

            bool useCashless = _rbSwitchCashless.Checked;
            IPaymentProcessor processor = useCashless ? _cashlessProcessor : _cashProcessor;
            string channel = useCashless
                ? (_cmbCashlessChannel.SelectedItem?.ToString() ?? "GCash")
                : _cashProcessor.SupportedChannels[0];
            string? reference = useCashless ? _txtCashlessRef.Text : "Pay Cash at Counter";

            var (isValid, errorMsg) = processor.Validate(channel, reference);
            if (!isValid)
            {
                _lblSwitchFeedback.ForeColor = Color.Firebrick;
                _lblSwitchFeedback.Text = errorMsg;
                return;
            }

            processor.ApplyPaymentDetails(_order, channel, reference);
            var (ok, message) = _repository.UpdateOrderPaymentDetails(
                _order.OrderId,
                _order.PaymentCategory,
                _order.PaymentMethod,
                _order.PaymentReference,
                _order.PaymentStatus);

            PaymentWasUpdated = true;
            _lblPaymentSummary.Text = FormatPaymentSummary();
            _lblPaymentStatus.Text = $"Payment Status: {_order.PaymentStatus}";
            _lblSwitchFeedback.ForeColor = ok ? Color.FromArgb(34, 118, 58) : Color.Firebrick;
            _lblSwitchFeedback.Text = message;
        }

        private string FormatPaymentSummary()
        {
            string refPart = string.IsNullOrWhiteSpace(_order.PaymentReference) ? "" : $"  •  Ref: {_order.PaymentReference}";
            return $"Payment: {_order.PaymentCategory} ({_order.PaymentMethod}){refPart}";
        }

        private static Label MakeInfoLabel(string text, int x, int y, bool bold, Color? color = null) => new()
        {
            Text = text,
            Font = new Font("Segoe UI", 9f, bold ? FontStyle.Bold : FontStyle.Regular),
            ForeColor = color ?? ThemePalette.TextDark,
            Location = new Point(x, y),
            Size = new Size(452, 22),
            AutoEllipsis = true
        };
    }
}
