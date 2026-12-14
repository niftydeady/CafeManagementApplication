using CafeApplication.Data;
using CafeApplication.UI;

namespace CafeApplication.Forms
{
    public abstract class BaseAuthForm : Form
    {
        protected readonly ICafeRepository Repository;
        protected readonly RoundedPanel CardPanel;
        private Point _dragStart;

        protected BaseAuthForm(ICafeRepository repository, string windowTitle, int width, int height, int cardHeight)
        {
            Repository = repository;
            Text = windowTitle;
            Size = new Size(width, height);
            FormBorderStyle = FormBorderStyle.None;
            DoubleBuffered = true;

            var titleBar = new Panel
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

            var picCupTop = new PictureBox
            {
                Size = new Size(34, 34),
                Location = new Point(12, 5),
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = AssetLoader.Load("cup_logo.png"),
                BackColor = Color.Transparent
            };

            var btnClose = new Label
            {
                Text = "X",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                Size = new Size(40, 44),
                Location = new Point(Width - 44, 0),
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand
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

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var bodyRect = new Rectangle(0, 44, Width, Height - 44);
            using var stripePen = new Pen(ThemePalette.StripeTan, 12f);
            using var bgBrush = new SolidBrush(ThemePalette.CreamBg);

            e.Graphics.FillRectangle(bgBrush, bodyRect);
            e.Graphics.SetClip(bodyRect);
            for (int x = -Height; x < Width + Height; x += 28)
            {
                e.Graphics.DrawLine(stripePen, x, Height, x + Height, 0);
            }
            e.Graphics.ResetClip();
        }
    }
}
