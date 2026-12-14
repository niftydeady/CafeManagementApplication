using CafeApplication.UI;

namespace CafeApplication.Views
{
    public abstract class BasePageView : UserControl
    {
        protected BasePageView(Color backgroundColor)
        {
            Dock = DockStyle.Fill;
            BackColor = backgroundColor;
            DoubleBuffered = true;
            SetStyle(
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.ResizeRedraw,
                true);
            UpdateStyles();
        }

        protected void EnableVerticalAutoScroll()
        {
            AutoScroll = true;
            HorizontalScroll.Maximum = 0;
            HorizontalScroll.Enabled = false;
            HorizontalScroll.Visible = false;
            VerticalScroll.SmallChange = 40;
            VerticalScroll.LargeChange = 160;
        }

        protected override Point ScrollToControl(Control activeControl)
        {
            return DisplayRectangle.Location;
        }

        public virtual void ResetScroll()
        {
            if (AutoScroll)
            {
                AutoScrollPosition = new Point(0, 0);
            }
        }

        public void ScrollToY(int y)
        {
            if (!AutoScroll) return;
            int maxY = Math.Max(0, DisplayRectangle.Height - ClientSize.Height);
            int targetY = Math.Clamp(y, 0, maxY);
            AutoScrollPosition = new Point(0, targetY);
        }

        public virtual void OnViewActivated() { }
    }
}
