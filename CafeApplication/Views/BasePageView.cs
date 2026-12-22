using CafeApplication.UI;

namespace CafeApplication.Views
{
    public abstract class BasePageView : UserControl
    {
        private bool _verticalOnly;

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
            _verticalOnly = true;
            AutoScroll = true;
            HorizontalScroll.Maximum = 0;
            HorizontalScroll.Enabled = false;
            HorizontalScroll.Visible = false;
            VerticalScroll.SmallChange = 40;
            VerticalScroll.LargeChange = 160;
            NativeScrollHelper.HideHorizontalScrollBar(this);
        }

        protected override Point ScrollToControl(Control activeControl)
        {
            return DisplayRectangle.Location;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_verticalOnly)
                NativeScrollHelper.HideHorizontalScrollBar(this);
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (_verticalOnly)
            {
                HorizontalScroll.Visible = false;
                NativeScrollHelper.HideHorizontalScrollBar(this);
            }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (_verticalOnly)
                NativeScrollHelper.HideHorizontalScrollBar(this);
        }

        protected override void OnScroll(ScrollEventArgs se)
        {
            base.OnScroll(se);
            Invalidate(false);
            Update();
        }

        public virtual void ResetScroll()
        {
            if (AutoScroll && AutoScrollPosition != Point.Empty)
            {
                AutoScrollPosition = new Point(0, 0);
                Invalidate(false);
                Update();
            }
        }

        public void ScrollToY(int y)
        {
            if (!AutoScroll) return;
            int contentH = Math.Max(DisplayRectangle.Height, AutoScrollMinSize.Height);
            int maxY = Math.Max(0, contentH - ClientSize.Height);
            int targetY = Math.Clamp(y, 0, maxY);
            AutoScrollPosition = new Point(0, targetY);
            Invalidate(false);
            Update();
        }

        public virtual void OnViewActivated() { }
    }
}
