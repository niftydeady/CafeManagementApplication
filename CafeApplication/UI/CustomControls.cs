using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace CafeApplication.UI
{
    public interface IBackdropProvider
    {
        void PaintBackdropRegion(Graphics g, Rectangle regionInProvider);
    }

    internal static partial class NativeScrollHelper
    {
        private const int SB_HORZ = 0;

        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static partial bool ShowScrollBar(nint hWnd, int wBar, [MarshalAs(UnmanagedType.Bool)] bool bShow);

        public static void HideHorizontalScrollBar(Control control)
        {
            if (!control.IsDisposed && control.IsHandleCreated)
            {
                ShowScrollBar(control.Handle, SB_HORZ, false);
            }
        }
    }

    public sealed class AppMouseWheelFilter : IMessageFilter
    {
        private const int WM_MOUSEWHEEL = 0x020A;

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != WM_MOUSEWHEEL) return false;

            Form? activeForm = Form.ActiveForm;
            if (activeForm == null || activeForm.IsDisposed || !activeForm.Visible)
                return false;

            Point screenPos = Cursor.Position;
            if (!activeForm.Bounds.Contains(screenPos))
                return false;

            Control? hovered = FindDeepestChildAtScreenPoint(activeForm, screenPos);
            if (hovered == null)
                return false;

            if (ShouldLetControlHandleWheel(hovered))
                return false;

            ScrollableControl? scrollTarget = FindScrollableAncestorWithOverflow(hovered, out int maxY);
            if (scrollTarget == null || maxY <= 0)
                return false;

            int delta = (short)(((long)m.WParam >> 16) & 0xFFFF);
            if (delta == 0)
                return false;

            int scrollLines = SystemInformation.MouseWheelScrollLines > 0
                ? SystemInformation.MouseWheelScrollLines
                : 3;
            int step = (int)Math.Round((-delta / 120.0) * scrollLines * 22.0);
            if (step == 0)
                step = delta > 0 ? -1 : 1;

            int currentY = -scrollTarget.AutoScrollPosition.Y;
            int newY = Math.Clamp(currentY + step, 0, maxY);

            if (newY != currentY)
            {
                scrollTarget.AutoScrollPosition = new Point(0, newY);
                scrollTarget.Invalidate(false);
                scrollTarget.Update();
            }

            return true;
        }

        private static bool ShouldLetControlHandleWheel(Control hovered)
        {
            if (hovered is DataGridView or ListBox or NumericUpDown or DomainUpDown)
                return true;

            if (hovered.Parent is NumericUpDown or DomainUpDown)
                return true;

            if (hovered is ComboBox cb)
                return cb.DroppedDown || cb.Focused;

            if (hovered is TextBox tb && tb.Multiline && tb.ScrollBars != ScrollBars.None)
                return tb.Focused || tb.GetLineFromCharIndex(tb.TextLength) > 2;

            return false;
        }

        private static Control? FindDeepestChildAtScreenPoint(Control root, Point screenPoint)
        {
            Control current = root;
            while (true)
            {
                Point clientPt = current.PointToClient(screenPoint);
                Control? child = current.GetChildAtPoint(
                    clientPt,
                    GetChildAtPointSkip.Invisible | GetChildAtPointSkip.Disabled);
                if (child == null || child == current)
                    return current;
                current = child;
            }
        }

        private static ScrollableControl? FindScrollableAncestorWithOverflow(Control? control, out int maxY)
        {
            maxY = 0;
            while (control != null)
            {
                if (control is ScrollableControl sc && sc.AutoScroll)
                {
                    int contentH = Math.Max(sc.DisplayRectangle.Height, sc.AutoScrollMinSize.Height);
                    int candidateMaxY = Math.Max(0, contentH - sc.ClientSize.Height);
                    if (candidateMaxY > 0)
                    {
                        maxY = candidateMaxY;
                        return sc;
                    }
                }
                control = control.Parent;
            }
            return null;
        }
    }

    public static partial class RedrawHelper
    {
        private const int WM_SETREDRAW = 0x000B;
        private static readonly Dictionary<nint, int> LockCounts = [];

        [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
        private static partial nint SendMessage(nint hWnd, int msg, nint wParam, nint lParam);

        public static IDisposable SuspendRedraw(Control control)
        {
            return new RedrawScope(control);
        }

        private static bool IsAncestorLocked(Control control)
        {
            Control? current = control.Parent;
            while (current != null)
            {
                if (current.IsHandleCreated && LockCounts.ContainsKey(current.Handle))
                    return true;
                current = current.Parent;
            }
            return false;
        }

        private sealed class RedrawScope : IDisposable
        {
            private readonly Control _control;
            private readonly nint _handle;
            private readonly bool _acquired;

            public RedrawScope(Control control)
            {
                _control = control;
                if (!control.IsDisposed && control.IsHandleCreated && control.Visible && !IsAncestorLocked(control))
                {
                    _handle = control.Handle;
                    LockCounts.TryGetValue(_handle, out int count);
                    LockCounts[_handle] = count + 1;
                    if (count == 0)
                    {
                        SendMessage(_handle, WM_SETREDRAW, 0, 0);
                    }
                    _acquired = true;
                }
            }

            public void Dispose()
            {
                if (!_acquired) return;
                if (LockCounts.TryGetValue(_handle, out int count))
                {
                    count--;
                    if (count <= 0)
                    {
                        LockCounts.Remove(_handle);
                        if (!_control.IsDisposed && _control.IsHandleCreated)
                        {
                            SendMessage(_handle, WM_SETREDRAW, 1, 0);
                            _control.Invalidate(true);
                            _control.Update();
                        }
                    }
                    else
                    {
                        LockCounts[_handle] = count;
                    }
                }
            }
        }
    }

    public class BufferedPanel : Panel
    {
        public BufferedPanel()
        {
            DoubleBuffered = true;
            SetStyle(
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.ResizeRedraw,
                true);
            UpdateStyles();
        }
    }

    public class SmoothScrollPanel : BufferedPanel
    {
        private bool _verticalOnly;

        public void EnableVerticalAutoScroll()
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

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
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

        public void ResetScroll()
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
    }

    public class BufferedPictureBox : PictureBox
    {
        public BufferedPictureBox()
        {
            DoubleBuffered = true;
            SetStyle(
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.AllPaintingInWmPaint,
                true);
            UpdateStyles();
        }
    }

    public class CoverImagePanel : BufferedPanel, IBackdropProvider
    {
        private Image? _coverImage;
        private Color _overlayColor = Color.Transparent;
        private int _cornerRadius;
        private Bitmap? _cachedSurface;
        private Size _cachedSize = Size.Empty;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Image? CoverImage
        {
            get => _coverImage;
            set
            {
                if (_coverImage != value)
                {
                    _coverImage = value;
                    InvalidateSurface();
                }
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public Color OverlayColor
        {
            get => _overlayColor;
            set
            {
                if (_overlayColor != value)
                {
                    _overlayColor = value;
                    InvalidateSurface();
                }
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public int CornerRadius
        {
            get => _cornerRadius;
            set
            {
                int clamped = Math.Max(0, value);
                if (_cornerRadius != clamped)
                {
                    _cornerRadius = clamped;
                    if (_cornerRadius > 0)
                    {
                        SetStyle(ControlStyles.SupportsTransparentBackColor, true);
                        BackColor = Color.Transparent;
                    }
                    InvalidateSurface();
                }
            }
        }

        public CoverImagePanel()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.SupportsTransparentBackColor |
                ControlStyles.ResizeRedraw,
                true);
            UpdateStyles();
        }

        private void InvalidateSurface()
        {
            _cachedSurface?.Dispose();
            _cachedSurface = null;
            _cachedSize = Size.Empty;
            if (!IsDisposed)
            {
                Invalidate();
                foreach (Control child in Controls)
                {
                    if (!child.IsDisposed)
                        child.Invalidate();
                }
            }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (_cachedSize != ClientSize)
            {
                _cachedSurface?.Dispose();
                _cachedSurface = null;
                _cachedSize = Size.Empty;
                foreach (Control child in Controls)
                {
                    if (!child.IsDisposed)
                        child.Invalidate();
                }
            }
        }

        private void EnsureSurface()
        {
            if (ClientSize.Width <= 0 || ClientSize.Height <= 0) return;
            if (_cachedSurface != null && _cachedSize == ClientSize) return;

            _cachedSurface?.Dispose();
            _cachedSurface = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb);
            _cachedSize = ClientSize;

            using var g = Graphics.FromImage(_cachedSurface);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);

            var rect = new Rectangle(0, 0, ClientSize.Width, ClientSize.Height);

            if (_cornerRadius > 0)
            {
                var clipRect = new RectangleF(0f, 0f, ClientSize.Width - 0.5f, ClientSize.Height - 0.5f);
                using var clipPath = RoundedPanel.CreateRoundPathF(clipRect, _cornerRadius);
                g.SetClip(clipPath);
            }

            if (_coverImage != null)
            {
                AssetLoader.DrawImageCover(g, _coverImage, rect);
            }
            else
            {
                using var fallback = new SolidBrush(ThemePalette.EspressoDark);
                g.FillRectangle(fallback, rect);
            }

            if (_overlayColor.A > 0)
            {
                using var overlay = new SolidBrush(_overlayColor);
                g.FillRectangle(overlay, rect);
            }

            g.ResetClip();
        }

        public void PaintBackdropRegion(Graphics g, Rectangle regionInProvider)
        {
            EnsureSurface();
            if (_cachedSurface == null || regionInProvider.Width <= 0 || regionInProvider.Height <= 0)
                return;

            Rectangle src = Rectangle.Intersect(
                regionInProvider,
                new Rectangle(0, 0, _cachedSurface.Width, _cachedSurface.Height));
            if (src.Width <= 0 || src.Height <= 0)
                return;

            var dest = new Rectangle(
                src.X - regionInProvider.X,
                src.Y - regionInProvider.Y,
                src.Width,
                src.Height);
            g.DrawImage(_cachedSurface, dest, src, GraphicsUnit.Pixel);
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            if (_cornerRadius > 0)
            {
                if (!RoundedPanel.TryPaintBackdrop(this, pevent.Graphics))
                {
                    using var brush = new SolidBrush(RoundedPanel.ResolveParentBackColor(this));
                    pevent.Graphics.FillRectangle(brush, ClientRectangle);
                }
                return;
            }
            base.OnPaintBackground(pevent);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            EnsureSurface();
            if (_cachedSurface != null)
            {
                e.Graphics.DrawImageUnscaled(_cachedSurface, 0, 0);
            }
            base.OnPaint(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _cachedSurface?.Dispose();
                _cachedSurface = null;
            }
            base.Dispose(disposing);
        }
    }

    public class BufferedFlowLayoutPanel : FlowLayoutPanel
    {
        private bool _verticalOnlyScroll;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public bool VerticalOnlyScroll
        {
            get => _verticalOnlyScroll;
            set
            {
                _verticalOnlyScroll = value;
                if (_verticalOnlyScroll)
                {
                    HorizontalScroll.Maximum = 0;
                    HorizontalScroll.Enabled = false;
                    HorizontalScroll.Visible = false;
                    VerticalScroll.SmallChange = 40;
                    VerticalScroll.LargeChange = 140;
                    NativeScrollHelper.HideHorizontalScrollBar(this);
                }
            }
        }

        public BufferedFlowLayoutPanel()
        {
            DoubleBuffered = true;
            SetStyle(
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.ResizeRedraw,
                true);
            UpdateStyles();
        }

        protected override Point ScrollToControl(Control activeControl)
        {
            return DisplayRectangle.Location;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_verticalOnlyScroll)
                NativeScrollHelper.HideHorizontalScrollBar(this);
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (_verticalOnlyScroll)
            {
                HorizontalScroll.Visible = false;
                NativeScrollHelper.HideHorizontalScrollBar(this);
            }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (_verticalOnlyScroll)
                NativeScrollHelper.HideHorizontalScrollBar(this);
        }

        protected override void OnScroll(ScrollEventArgs se)
        {
            base.OnScroll(se);
            Invalidate(false);
            Update();
        }
    }

    public class RoundedPanel : Panel
    {
        private int _cornerRadius = 16;
        private Color _borderColor = Color.FromArgb(228, 221, 212);
        private int _borderThickness = 1;
        private Color _fillColor = Color.White;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public int CornerRadius
        {
            get => _cornerRadius;
            set
            {
                int clamped = Math.Max(0, value);
                if (_cornerRadius != clamped)
                {
                    _cornerRadius = clamped;
                    Invalidate();
                }
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public Color BorderColor
        {
            get => _borderColor;
            set
            {
                if (_borderColor != value)
                {
                    _borderColor = value;
                    Invalidate();
                }
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public int BorderThickness
        {
            get => _borderThickness;
            set
            {
                int clamped = Math.Max(0, value);
                if (_borderThickness != clamped)
                {
                    _borderThickness = clamped;
                    Invalidate();
                }
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public Color FillColor
        {
            get => _fillColor;
            set
            {
                if (_fillColor != value)
                {
                    _fillColor = value;
                    Invalidate(true);
                }
            }
        }

        public RoundedPanel()
        {
            DoubleBuffered = true;
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.SupportsTransparentBackColor |
                ControlStyles.ResizeRedraw,
                true);
            UpdateStyles();
            BackColor = Color.Transparent;
        }

        internal static Color ResolveParentBackColor(Control control)
        {
            Control? current = control.Parent;
            while (current != null)
            {
                if (current is RoundedPanel rp && rp.FillColor.A == 255)
                    return rp.FillColor;
                if (current.BackColor != Color.Transparent && current.BackColor.A == 255)
                    return current.BackColor;
                current = current.Parent;
            }
            return ThemePalette.WarmCanvas;
        }

        internal static bool HasBackdropProviderAncestor(Control control)
        {
            Control? current = control.Parent;
            while (current != null)
            {
                if (current is IBackdropProvider)
                    return true;
                if (current is RoundedPanel rp && rp.FillColor.A == 255)
                    return false;
                if (current.BackColor != Color.Transparent && current.BackColor.A == 255)
                    return false;
                current = current.Parent;
            }
            return false;
        }

        internal static bool TryPaintBackdrop(Control control, Graphics g)
        {
            Control? current = control.Parent;
            int ox = control.Left;
            int oy = control.Top;
            while (current != null)
            {
                if (current is IBackdropProvider provider)
                {
                    provider.PaintBackdropRegion(g, new Rectangle(ox, oy, control.Width, control.Height));
                    return true;
                }
                if (current is RoundedPanel rp && rp.FillColor.A == 255)
                    return false;
                if (current.BackgroundImage != null)
                    return false;
                if (current.BackColor != Color.Transparent && current.BackColor.A == 255)
                    return false;
                ox += current.Left;
                oy += current.Top;
                current = current.Parent;
            }
            return false;
        }

        private bool IsStrictlyInsideOpaqueInterior(Rectangle clip)
        {
            if (_fillColor.A < 255 || clip.IsEmpty)
                return false;

            int margin = _cornerRadius + _borderThickness + 2;
            if (Width <= margin * 2 || Height <= margin * 2)
                return false;

            var inner = new Rectangle(margin, margin, Width - margin * 2, Height - margin * 2);
            return inner.Contains(clip);
        }

        protected override void OnLocationChanged(EventArgs e)
        {
            base.OnLocationChanged(e);
            if (HasBackdropProviderAncestor(this))
                Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            if (IsStrictlyInsideOpaqueInterior(pevent.ClipRectangle))
                return;

            if (TryPaintBackdrop(this, pevent.Graphics))
                return;

            Control? current = Parent;
            while (current != null)
            {
                if (current.BackgroundImage != null)
                {
                    base.OnPaintBackground(pevent);
                    return;
                }
                if (current is RoundedPanel rp && rp.FillColor.A == 255)
                    break;
                if (current.BackColor != Color.Transparent && current.BackColor.A == 255)
                    break;
                current = current.Parent;
            }

            using var brush = new SolidBrush(ResolveParentBackColor(this));
            pevent.Graphics.FillRectangle(brush, pevent.ClipRectangle);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (IsStrictlyInsideOpaqueInterior(e.ClipRectangle))
            {
                using var fastBrush = new SolidBrush(_fillColor);
                e.Graphics.FillRectangle(fastBrush, e.ClipRectangle);
                base.OnPaint(e);
                return;
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            bool hasBorder = _borderThickness > 0 && _borderColor != Color.Transparent;
            float inset = hasBorder ? _borderThickness * 0.5f : 0.5f;
            float w = hasBorder
                ? Math.Max(1f, Width - _borderThickness - 0.5f)
                : Math.Max(1f, Width - 1f);
            float h = hasBorder
                ? Math.Max(1f, Height - _borderThickness - 0.5f)
                : Math.Max(1f, Height - 1f);

            var rect = new RectangleF(inset, inset, w, h);

            using var path = CreateRoundPathF(rect, _cornerRadius);
            using var brush = new SolidBrush(_fillColor);
            e.Graphics.FillPath(brush, path);

            if (hasBorder)
            {
                using var pen = new Pen(_borderColor, _borderThickness)
                {
                    Alignment = PenAlignment.Center
                };
                e.Graphics.DrawPath(pen, path);
            }

            base.OnPaint(e);
        }

        public static GraphicsPath CreateRoundPath(Rectangle rect, int radius)
        {
            return CreateRoundPathF(rect, radius);
        }

        public static GraphicsPath CreateRoundPathF(RectangleF rect, float radius)
        {
            var path = new GraphicsPath();
            float maxRadius = Math.Min(rect.Width, rect.Height) / 2f;
            float r = Math.Clamp(radius, 0f, maxRadius);

            if (r < 0.5f)
            {
                path.AddRectangle(rect);
                path.CloseFigure();
                return path;
            }

            float d = r * 2f;
            path.AddArc(rect.X, rect.Y, d, d, 180f, 90f);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270f, 90f);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0f, 90f);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }
    }

    public class RoundedBadge : Control
    {
        private Color _fillColor = ThemePalette.PillCream;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public Color FillColor
        {
            get => _fillColor;
            set
            {
                if (_fillColor != value)
                {
                    _fillColor = value;
                    Invalidate();
                }
            }
        }

        public RoundedBadge()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.SupportsTransparentBackColor |
                ControlStyles.ResizeRedraw,
                true);
            UpdateStyles();
            BackColor = Color.Transparent;
            TabStop = false;
            Cursor = Cursors.Hand;
        }

        private void UpdateRegion()
        {
            if (Width <= 0 || Height <= 0 || IsDisposed)
                return;

            Region? oldRegion = Region;
            using var path = RoundedPanel.CreateRoundPathF(
                new RectangleF(0f, 0f, Width, Height),
                Height / 2f);
            Region = new Region(path);
            oldRegion?.Dispose();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateRegion();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateRegion();
            Invalidate();
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            using var brush = new SolidBrush(RoundedPanel.ResolveParentBackColor(this));
            pevent.Graphics.FillRectangle(brush, ClientRectangle);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            var rect = new RectangleF(0f, 0f, Math.Max(1f, Width), Math.Max(1f, Height));
            using var path = RoundedPanel.CreateRoundPathF(rect, rect.Height / 2f);
            using var brush = new SolidBrush(_fillColor);
            e.Graphics.FillPath(brush, path);

            TextRenderer.DrawText(
                e.Graphics,
                Text,
                Font,
                ClientRectangle,
                ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Region? oldRegion = Region;
                Region = null;
                oldRegion?.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    public class RoundedButton : Button
    {
        private int _cornerRadius = 18;
        private Color _normalBackColor = ThemePalette.PillCream;
        private Color _hoverBackColor = Color.FromArgb(224, 216, 204);
        private Color _pressedBackColor = Color.Empty;
        private Color _hoverForeColor = Color.Empty;
        private Color _borderColor = Color.Transparent;
        private int _borderThickness = 1;
        private bool _isHovered;
        private bool _isPressed;
        private bool _regionApplied;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public int CornerRadius
        {
            get => _cornerRadius;
            set
            {
                int clamped = Math.Max(0, value);
                if (_cornerRadius != clamped)
                {
                    _cornerRadius = clamped;
                    UpdateRegion();
                    Invalidate();
                }
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public Color NormalBackColor
        {
            get => _normalBackColor;
            set
            {
                if (_normalBackColor != value)
                {
                    _normalBackColor = value;
                    Invalidate();
                }
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public Color HoverBackColor
        {
            get => _hoverBackColor;
            set
            {
                if (_hoverBackColor != value)
                {
                    _hoverBackColor = value;
                    Invalidate();
                }
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public Color PressedBackColor
        {
            get => _pressedBackColor;
            set
            {
                if (_pressedBackColor != value)
                {
                    _pressedBackColor = value;
                    Invalidate();
                }
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public Color HoverForeColor
        {
            get => _hoverForeColor;
            set
            {
                if (_hoverForeColor != value)
                {
                    _hoverForeColor = value;
                    Invalidate();
                }
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public Color BorderColor
        {
            get => _borderColor;
            set
            {
                if (_borderColor != value)
                {
                    _borderColor = value;
                    Invalidate();
                }
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public int BorderThickness
        {
            get => _borderThickness;
            set
            {
                int clamped = Math.Max(0, value);
                if (_borderThickness != clamped)
                {
                    _borderThickness = clamped;
                    Invalidate();
                }
            }
        }

        protected override bool ShowFocusCues => false;

        public RoundedButton()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.SupportsTransparentBackColor |
                ControlStyles.ResizeRedraw,
                true);
            SetStyle(ControlStyles.Selectable, false);
            UpdateStyles();

            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            FlatAppearance.MouseDownBackColor = Color.Transparent;
            FlatAppearance.MouseOverBackColor = Color.Transparent;
            FlatAppearance.CheckedBackColor = Color.Transparent;
            BackColor = Color.Transparent;
            UseVisualStyleBackColor = false;
            TabStop = false;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        }

        public override void NotifyDefault(bool value)
        {
            base.NotifyDefault(value);
            Invalidate();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateRegion();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateRegion();
            Invalidate();
        }

        protected override void OnLocationChanged(EventArgs e)
        {
            base.OnLocationChanged(e);
            if (RoundedPanel.HasBackdropProviderAncestor(this))
                Invalidate();
        }

        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            UpdateRegion();
            Invalidate();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible)
            {
                _isHovered = false;
                _isPressed = false;
            }
            else
            {
                UpdateRegion();
                Invalidate();
            }
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            if (!Enabled)
            {
                _isHovered = false;
                _isPressed = false;
            }
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            Invalidate();
        }

        protected override void OnForeColorChanged(EventArgs e)
        {
            base.OnForeColorChanged(e);
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            if (!Enabled) return;
            _isHovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseMove(MouseEventArgs mevent)
        {
            if (!Enabled) return;
            bool inside = ClientRectangle.Contains(mevent.Location);
            if (_isHovered != inside)
            {
                _isHovered = inside;
                Invalidate();
            }
            base.OnMouseMove(mevent);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _isHovered = false;
            _isPressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            if (!Enabled) return;
            if (mevent.Button == MouseButtons.Left)
            {
                _isPressed = true;
                Invalidate();
            }
            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            if (_isPressed)
            {
                _isPressed = false;
                _isHovered = Enabled && ClientRectangle.Contains(mevent.Location);
                Invalidate();
            }
            base.OnMouseUp(mevent);
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (_isPressed)
            {
                _isPressed = false;
                _isHovered = Enabled && !IsDisposed && IsHandleCreated && ClientRectangle.Contains(PointToClient(Cursor.Position));
                Invalidate();
            }
            base.OnMouseCaptureChanged(e);
        }

        private bool NeedsBaseTransparentBackground()
        {
            Control? current = Parent;
            while (current != null)
            {
                if (current is IBackdropProvider)
                    return false;
                if (current is RoundedPanel rp && rp.FillColor.A == 255)
                    return false;
                if (current.BackgroundImage != null)
                    return true;
                if (current.BackColor != Color.Transparent && current.BackColor.A == 255)
                    return false;
                current = current.Parent;
            }
            return false;
        }

        private void UpdateRegion()
        {
            if (Width <= 0 || Height <= 0 || IsDisposed)
                return;

            Region? oldRegion = Region;
            if (NeedsBaseTransparentBackground() && _cornerRadius > 0)
            {
                using var path = RoundedPanel.CreateRoundPathF(
                    new RectangleF(0f, 0f, Width, Height),
                    _cornerRadius);
                Region = new Region(path);
                _regionApplied = true;
            }
            else if (_regionApplied)
            {
                Region = null;
                _regionApplied = false;
            }

            if (!ReferenceEquals(oldRegion, Region))
            {
                oldRegion?.Dispose();
            }
        }

        private Color ResolveFillColor()
        {
            if (!Enabled)
            {
                Color baseFill = _normalBackColor.A == 0
                    ? Color.FromArgb(220, 214, 206)
                    : _normalBackColor;
                return Color.FromArgb(
                    Math.Min((int)baseFill.A, 125),
                    baseFill.R,
                    baseFill.G,
                    baseFill.B);
            }

            if (_isPressed)
            {
                if (_pressedBackColor != Color.Empty)
                    return _pressedBackColor;

                Color src = _hoverBackColor;
                return Color.FromArgb(
                    src.A,
                    Math.Max(0, src.R - 14),
                    Math.Max(0, src.G - 14),
                    Math.Max(0, src.B - 14));
            }

            return _isHovered ? _hoverBackColor : _normalBackColor;
        }

        private static Color BlendColor(Color top, Color bottom, float alpha)
        {
            float inv = 1f - alpha;
            return Color.FromArgb(
                255,
                Math.Clamp((int)Math.Round(top.R * alpha + bottom.R * inv), 0, 255),
                Math.Clamp((int)Math.Round(top.G * alpha + bottom.G * inv), 0, 255),
                Math.Clamp((int)Math.Round(top.B * alpha + bottom.B * inv), 0, 255));
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            if (NeedsBaseTransparentBackground())
            {
                base.OnPaintBackground(pevent);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            e.Graphics.CompositingQuality = CompositingQuality.HighQuality;

            Color parentBg = RoundedPanel.ResolveParentBackColor(this);
            if (!RoundedPanel.TryPaintBackdrop(this, e.Graphics) && !NeedsBaseTransparentBackground())
            {
                using var clearBrush = new SolidBrush(parentBg);
                e.Graphics.FillRectangle(clearBrush, ClientRectangle);
            }

            bool hasBorder = _borderColor != Color.Transparent && _borderThickness > 0;
            float inset = hasBorder ? _borderThickness * 0.5f : 0.5f;
            float w = hasBorder
                ? Math.Max(1f, Width - _borderThickness - 0.5f)
                : Math.Max(1f, Width - 1f);
            float h = hasBorder
                ? Math.Max(1f, Height - _borderThickness - 0.5f)
                : Math.Max(1f, Height - 1f);

            var rect = new RectangleF(inset, inset, w, h);
            Color fillColor = ResolveFillColor();

            using var path = RoundedPanel.CreateRoundPathF(rect, _cornerRadius);
            using var bgBrush = new SolidBrush(fillColor);
            e.Graphics.FillPath(bgBrush, path);

            if (hasBorder)
            {
                Color drawBorder = Enabled
                    ? _borderColor
                    : BlendColor(_borderColor, parentBg, 0.45f);
                using var pen = new Pen(drawBorder, _borderThickness)
                {
                    Alignment = PenAlignment.Center
                };
                e.Graphics.DrawPath(pen, path);
            }

            Color opaqueFill = fillColor.A == 255
                ? fillColor
                : BlendColor(fillColor, parentBg, fillColor.A / 255f);

            Color textColor;
            if (!Enabled)
            {
                textColor = BlendColor(ForeColor, opaqueFill, 0.48f);
            }
            else if ((_isHovered || _isPressed) && _hoverForeColor != Color.Empty)
            {
                textColor = _hoverForeColor;
            }
            else
            {
                textColor = ForeColor;
            }

            var textRect = new Rectangle(
                (int)Math.Ceiling(rect.X),
                (int)Math.Ceiling(rect.Y),
                Math.Max(1, (int)Math.Floor(rect.Width)),
                Math.Max(1, (int)Math.Floor(rect.Height)));

            TextRenderer.DrawText(
                e.Graphics,
                Text,
                Font,
                textRect,
                textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _regionApplied)
            {
                Region? oldRegion = Region;
                Region = null;
                _regionApplied = false;
                oldRegion?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
