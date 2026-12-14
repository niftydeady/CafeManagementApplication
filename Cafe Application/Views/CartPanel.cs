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
            var btnClose = new Label
            {
                Text = "✕",
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = ThemePalette.TextMuted,
                Location = new Point(300, 6),
                Size = new Size(32, 32),
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand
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
                CornerRadius = 8,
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
                BackColor = Color.White
            };
            _itemsList.HorizontalScroll.Maximum = 0;
            _itemsList.HorizontalScroll.Enabled = false;
            _itemsList.HorizontalScroll.Visible = false;

            Controls.Add(_itemsList);
            Controls.Add(footer);
            Controls.Add(header);
        }

        public void RefreshCart()
        {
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
                    Size = new Size(315, 70),
                    Padding = new Padding(0, 20, 0, 0)
                });
                _lblTotal.Text = "Total: ₱0.00";
                _itemsList.ResumeLayout(true);
                return;
            }

            foreach (var ci in _cart.Items)
            {
                int itemId = ci.Item.MenuItemId;
                var row = new RoundedPanel
                {
                    Size = new Size(316, 68),
                    CornerRadius = 8,
                    FillColor = ThemePalette.WarmCanvas,
                    BorderColor = ThemePalette.BorderSubtle,
                    Margin = new Padding(0, 4, 0, 6)
                };

                var lblName = new Label
                {
                    Text = ci.Item.Name,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    ForeColor = ThemePalette.TextDark,
                    Location = new Point(10, 10),
                    Size = new Size(190, 22)
                };

                var lblPrice = new Label
                {
                    Text = $"₱{ci.Item.Price:N2} × {ci.Quantity} = ₱{ci.Subtotal:N2}",
                    Font = new Font("Segoe UI", 8.5f),
                    ForeColor = ThemePalette.TextMuted,
                    Location = new Point(10, 34),
                    Size = new Size(195, 20)
                };

                var btnMinus = new RoundedButton
                {
                    Text = "-",
                    Location = new Point(214, 19),
                    Size = new Size(28, 28),
                    CornerRadius = 6,
                    NormalBackColor = Color.White,
                    BorderColor = ThemePalette.BorderSubtle,
                    ForeColor = ThemePalette.TextDark
                };
                btnMinus.Click += (s, e) => _cart.DecrementItem(itemId);

                var lblQty = new Label
                {
                    Text = ci.Quantity.ToString(),
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    Location = new Point(244, 19),
                    Size = new Size(26, 28),
                    TextAlign = ContentAlignment.MiddleCenter
                };

                var btnPlus = new RoundedButton
                {
                    Text = "+",
                    Location = new Point(272, 19),
                    Size = new Size(28, 28),
                    CornerRadius = 6,
                    NormalBackColor = Color.White,
                    BorderColor = ThemePalette.BorderSubtle,
                    ForeColor = ThemePalette.TextDark
                };
                btnPlus.Click += (s, e) => _cart.IncrementItem(itemId);

                row.Controls.AddRange(new Control[] { lblName, lblPrice, btnMinus, lblQty, btnPlus });
                _itemsList.Controls.Add(row);
            }

            _lblTotal.Text = $"Total: ₱{_cart.Subtotal:N2}";
            _itemsList.ResumeLayout(true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var pen = new Pen(ThemePalette.BorderSubtle, 1);
            e.Graphics.DrawLine(pen, 0, 0, 0, Height);
        }
    }
}
