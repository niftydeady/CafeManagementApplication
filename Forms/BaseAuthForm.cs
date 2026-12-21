using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using CafeApplication.Data;
using CafeApplication.UI;

namespace CafeApplication.Forms
{
    public abstract class BaseAuthForm : Form, IBackdropProvider
    {
        protected readonly ICafeRepository Repository;
        protected readonly RoundedPanel CardPanel;
        private Point _dragStart;
        private Bitmap? _backdropCache;
        private Size _backdropSize = Size.Empty;

        protected BaseAuthForm(ICafeRepository repository, string windowTitle, int width, int height, int cardHeight)
        {
            Repository = repository;
            Text = windowTitle;
            Size = new Size(width, height);
            FormBorderStyle = FormBorderStyle.None;
            BackColor = ThemePalette.CreamBg;
            DoubleBuffered = true;

            var titleBar = new BufferedPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                BackColor = ThemePalette.EspressoHeader
            };
            titleBar.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) _dragStart = e.Location; };
            titleBar.MouseMove += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                    Location = new Point(Left + e.X - _dragStart.X, Top + e.Y - _dragStart.Y);
            };

            var picCupTop = new BufferedPictureBox
            {
                Size = new Size(34, 34),
                Location = new Point(12, 5),
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = AssetLoader.Load("cup_logo.png"),
                BackColor = ThemePalette.EspressoHeader
            };

            var btnClose = new RoundedButton
            {
                Text = "✕",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Size = new Size(30, 30),
                Location = new Point(Width - 38, 7),
                CornerRadius = 15,
                NormalBackColor = Color.FromArgb(62, 49, 41),
                HoverBackColor = Color.FromArgb(148, 63, 16)
            };
            btnClose.Click += (s, e) => OnCloseButtonClicked();

            titleBar.Controls.Add(picCupTop);
            titleBar.Controls.Add(btnClose);
            Controls.Add(titleBar);

            CardPanel = new RoundedPanel
            {
                Size = new Size(width - 80, cardHeight),
                Location = new Point(40, 62),
                CornerRadius = 18,
                FillColor = Color.White,
                BorderColor = Color.FromArgb(230, 222, 212),
                BorderThickness = 1
            };
            Controls.Add(CardPanel);

            BuildCardContent(CardPanel);
        }

        protected abstract void BuildCardContent(RoundedPanel card);

        protected virtual void OnCloseButtonClicked()
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void EnsureBackdrop()
        {
            if (ClientSize.Width <= 0 || ClientSize.Height <= 0) return;
            if (_backdropCache != null && _backdropSize == ClientSize) return;

            _backdropCache?.Dispose();
            _backdropCache = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb);
            _backdropSize = ClientSize;

            using var g = Graphics.FromImage(_backdropCache);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(ThemePalette.CreamBg);

            var bodyRect = new Rectangle(0, 44, ClientSize.Width, Math.Max(0, ClientSize.Height - 44));
            using var stripePen = new Pen(ThemePalette.StripeTan, 12f);
            using var bgBrush = new SolidBrush(ThemePalette.CreamBg);

            g.FillRectangle(bgBrush, bodyRect);
            g.SetClip(bodyRect);
            for (int x = -ClientSize.Height; x < ClientSize.Width + ClientSize.Height; x += 28)
            {
                g.DrawLine(stripePen, x, ClientSize.Height, x + ClientSize.Height, 0);
            }
            g.ResetClip();
        }

        public void PaintBackdropRegion(Graphics g, Rectangle regionInProvider)
        {
            EnsureBackdrop();
            if (_backdropCache == null || regionInProvider.Width <= 0 || regionInProvider.Height <= 0)
                return;

            Rectangle src = Rectangle.Intersect(
                regionInProvider,
                new Rectangle(0, 0, _backdropCache.Width, _backdropCache.Height));
            if (src.Width <= 0 || src.Height <= 0)
                return;

            var dest = new Rectangle(
                src.X - regionInProvider.X,
                src.Y - regionInProvider.Y,
                src.Width,
                src.Height);
            g.DrawImage(_backdropCache, dest, src, GraphicsUnit.Pixel);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            EnsureBackdrop();
            if (_backdropCache != null)
            {
                e.Graphics.DrawImageUnscaled(_backdropCache, 0, 0);
            }
            base.OnPaint(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _backdropCache?.Dispose();
                _backdropCache = null;
            }
            base.Dispose(disposing);
        }
    }
}
