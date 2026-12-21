using CafeApplication.Models;
using CafeApplication.UI;

namespace CafeApplication.Views
{
    public class CartPanel : BufferedPanel
    {
        public event Action? CheckoutRequested;
        public event Action? CloseRequested;

        private readonly ShoppingCart _cart;
        private BufferedFlowLayoutPanel _itemsList = null!;
        private Label _lblTotal = null!;

        public CartPanel(ShoppingCart sharedCart)
        {
            _cart = sharedCart;
            _cart.CartChanged += RefreshCart;

            Width = 370;
            Dock = DockStyle.Right;
            BackColor = Color.White;
            Visible = false;
            Padding = new Padding(18);

            InitializeLayout();
        }

        private void InitializeLayout()
        {
            var header = new BufferedPanel { Dock = DockStyle.Top, Height = 48, BackColor = Color.White };
            var lblTitle = new Label
            {
                Text = "Your Bag",
                Font = new Font("Georgia", 15f, FontStyle.Bold),
                ForeColor = ThemePalette.TextDark,
                Location = new Point(0, 6),
                Size = new Size(220, 32)
            };
            var btnClose = new RoundedButton
            {
                Text = "✕",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = ThemePalette.TextMuted,
                NormalBackColor = ThemePalette.WarmCanvas,
                HoverBackColor = ThemePalette.CreamBg,
                Location = new Point(300, 6),
                Size = new Size(32, 32),
                CornerRadius = 16
            };
            btnClose.Click += (s, e) => { Visible = false; CloseRequested?.Invoke(); };
            header.Controls.AddRange(new Control[] { lblTitle, btnClose });

            var footer = new BufferedPanel { Dock = DockStyle.Bottom, Height = 115, BackColor = Color.White };
            _lblTotal = new Label
            {
                Text = "Total: ₱0.00",
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                ForeColor = ThemePalette.TextDark,
                Location = new Point(0, 12),
                Size = new Size(330, 28)
            };

            var btnCheckout = new RoundedButton
            {
                Text = "PROCEED TO CHECKOUT",
                Location = new Point(0, 50),
                Size = new Size(332, 44),
                CornerRadius = 22,
                NormalBackColor = ThemePalette.EspressoDark,
                HoverBackColor = ThemePalette.CaramelTitle,
                ForeColor = Color.White
            };
            btnCheckout.Click += (s, e) => CheckoutRequested?.Invoke();
            footer.Controls.AddRange(new Control[] { _lblTotal, btnCheckout });

            _itemsList = new BufferedFlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.White,
                VerticalOnlyScroll = true
            };
            _itemsList.SizeChanged += (s, e) => ResizeCartRows();

            Controls.Add(_itemsList);
            Controls.Add(footer);
            Controls.Add(header);
        }

        private int ComputeRowWidth()
        {
            int available = _itemsList.ClientSize.Width > 0 ? _itemsList.ClientSize.Width : 334;
            int reserve = _itemsList.VerticalScroll.Visible ? 6 : SystemInformation.VerticalScrollBarWidth + 6;
            return Math.Max(260, available - reserve);
        }

        private void ResizeCartRows()
        {
            if (_itemsList == null || _itemsList.Controls.Count == 0) return;
            int rowW = ComputeRowWidth();
            foreach (Control ctrl in _itemsList.Controls)
            {
                if (ctrl is RoundedPanel row && row.Tag is (Label lblName, Label lblPrice, RoundedButton btnMinus, Label lblQty, RoundedButton btnPlus))
                {
                    if (row.Width == rowW) continue;
                    row.Width = rowW;
                    btnPlus.Location = new Point(rowW - 38, 19);
                    lblQty.Location = new Point(btnPlus.Left - 28, 19);
                    btnMinus.Location = new Point(lblQty.Left - 30, 19);
                    int textW = Math.Max(120, btnMinus.Left - 18);
                    lblName.Width = textW;
                    lblPrice.Width = textW;
                }
            }
        }

        public void RefreshCart()
        {
            using (RedrawHelper.SuspendRedraw(this))
            {
                int savedScrollY = -_itemsList.AutoScrollPosition.Y;
                _itemsList.SuspendLayout();

                while (_itemsList.Controls.Count > 0)
                {
                    var old = _itemsList.Controls[0];
                    _itemsList.Controls.RemoveAt(0);
                    old.Dispose();
                }

                if (_cart.IsEmpty)
                {
                    _itemsList.Controls.Add(new Label
                    {
                        Text = "Your CafeBrew bag is currently empty.\nSelect items from the menu to start an order.",
                        Font = new Font("Segoe UI", 9.5f),
                        ForeColor = ThemePalette.TextMuted,
                        Size = new Size(310, 70),
                        Padding = new Padding(0, 20, 0, 0)
                    });
                    _lblTotal.Text = "Total: ₱0.00";
                    _itemsList.ResumeLayout(true);
                    _itemsList.AutoScrollPosition = Point.Empty;
                    return;
                }

                int rowW = ComputeRowWidth();

                foreach (var ci in _cart.Items)
                {
                    int itemId = ci.Item.MenuItemId;
                    var row = new RoundedPanel
                    {
                        Size = new Size(rowW, 68),
                        CornerRadius = 12,
                        FillColor = ThemePalette.WarmCanvas,
                        BorderColor = ThemePalette.BorderSubtle,
                        Margin = new Padding(0, 4, 0, 6)
                    };

                    var btnPlus = new RoundedButton
                    {
                        Text = "+",
                        Location = new Point(rowW - 38, 19),
                        Size = new Size(28, 28),
                        CornerRadius = 14,
                        NormalBackColor = Color.White,
                        HoverBackColor = ThemePalette.CreamBg,
                        BorderColor = ThemePalette.BorderSubtle,
                        ForeColor = ThemePalette.TextDark
                    };
                    btnPlus.Click += (s, e) => _cart.IncrementItem(itemId);

                    var lblQty = new Label
                    {
                        Text = ci.Quantity.ToString(),
                        Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                        Location = new Point(btnPlus.Left - 28, 19),
                        Size = new Size(26, 28),
                        TextAlign = ContentAlignment.MiddleCenter
                    };

                    var btnMinus = new RoundedButton
                    {
                        Text = "-",
                        Location = new Point(lblQty.Left - 30, 19),
                        Size = new Size(28, 28),
                        CornerRadius = 14,
                        NormalBackColor = Color.White,
                        HoverBackColor = ThemePalette.CreamBg,
                        BorderColor = ThemePalette.BorderSubtle,
                        ForeColor = ThemePalette.TextDark
                    };
                    btnMinus.Click += (s, e) => _cart.DecrementItem(itemId);

                    int textW = Math.Max(120, btnMinus.Left - 18);

                    var lblName = new Label
                    {
                        Text = ci.Item.Name,
                        Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                        ForeColor = ThemePalette.TextDark,
                        Location = new Point(10, 10),
                        Size = new Size(textW, 22),
                        AutoEllipsis = true
                    };

                    var lblPrice = new Label
                    {
                        Text = $"₱{ci.Item.Price:N2} × {ci.Quantity} = ₱{ci.Subtotal:N2}",
                        Font = new Font("Segoe UI", 8.5f),
                        ForeColor = ThemePalette.TextMuted,
                        Location = new Point(10, 34),
                        Size = new Size(textW, 20),
                        AutoEllipsis = true
                    };

                    row.Tag = (lblName, lblPrice, btnMinus, lblQty, btnPlus);
                    row.Controls.AddRange(new Control[] { lblName, lblPrice, btnMinus, lblQty, btnPlus });
                    _itemsList.Controls.Add(row);
                }

                _lblTotal.Text = $"Total: ₱{_cart.Subtotal:N2}";
                _itemsList.ResumeLayout(true);

                int maxY = Math.Max(0, _itemsList.DisplayRectangle.Height - _itemsList.ClientSize.Height);
                int clampedY = Math.Clamp(savedScrollY, 0, maxY);
                if (clampedY > 0)
                {
                    _itemsList.AutoScrollPosition = new Point(0, clampedY);
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var pen = new Pen(ThemePalette.BorderSubtle, 1);
            e.Graphics.DrawLine(pen, 0, 0, 0, Height);
        }
    }
}
