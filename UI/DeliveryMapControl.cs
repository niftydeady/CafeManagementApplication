using System.ComponentModel;
using System.Drawing.Drawing2D;
using CafeApplication.Models;

namespace CafeApplication.UI
{
    public class DeliveryMapControl : Control
    {
        private const double MinLat = 6.0750;
        private const double MaxLat = 6.1450;
        private const double MinLng = 125.1250;
        private const double MaxLng = 125.2050;

        public event Action<double, double>? LocationPinned;

        private double _pinLat = 6.1142;
        private double _pinLng = 125.1725;
        private DeliveryQuote? _activeQuote;
        private bool _isDragging;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public double PinLatitude => _pinLat;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public double PinLongitude => _pinLng;

        public DeliveryMapControl()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            UpdateStyles();
            Cursor = Cursors.Cross;
            BackColor = Color.FromArgb(238, 232, 220);
        }

        public void SetPin(double lat, double lng, DeliveryQuote? quote = null)
        {
            _pinLat = Math.Clamp(lat, MinLat + 0.002, MaxLat - 0.002);
            _pinLng = Math.Clamp(lng, MinLng + 0.002, MaxLng - 0.002);
            if (quote != null) _activeQuote = quote;
            Invalidate();
        }

        public void SetQuote(DeliveryQuote quote)
        {
            _activeQuote = quote;
            _pinLat = Math.Clamp(quote.CustomerLatitude, MinLat + 0.002, MaxLat - 0.002);
            _pinLng = Math.Clamp(quote.CustomerLongitude, MinLng + 0.002, MaxLng - 0.002);
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                _isDragging = true;
                UpdatePinFromClientPoint(e.Location);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_isDragging && e.Button == MouseButtons.Left)
            {
                UpdatePinFromClientPoint(e.Location);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _isDragging = false;
        }

        private void UpdatePinFromClientPoint(Point pt)
        {
            if (Width <= 4 || Height <= 4) return;
            double xNorm = Math.Clamp((double)pt.X / Width, 0.04, 0.96);
            double yNorm = Math.Clamp((double)pt.Y / Height, 0.06, 0.92);

            _pinLng = MinLng + xNorm * (MaxLng - MinLng);
            _pinLat = MaxLat - yNorm * (MaxLat - MinLat);

            Invalidate();
            LocationPinned?.Invoke(_pinLat, _pinLng);
        }

        private PointF GeoToScreen(double lat, double lng)
        {
            float x = (float)((lng - MinLng) / (MaxLng - MinLng) * Width);
            float y = (float)((MaxLat - lat) / (MaxLat - MinLat) * Height);
            return new PointF(x, y);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            using (var cornerBg = new SolidBrush(RoundedPanel.ResolveParentBackColor(this)))
                g.FillRectangle(cornerBg, ClientRectangle);

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using var clipPath = RoundedPanel.CreateRoundPathF(rect, 12);
            g.SetClip(clipPath);

            using (var landBrush = new SolidBrush(Color.FromArgb(243, 237, 226)))
                g.FillRectangle(landBrush, ClientRectangle);

            var bayPoints = new[]
            {
                GeoToScreen(6.0740, 125.1240),
                GeoToScreen(6.0910, 125.1480),
                GeoToScreen(6.1030, 125.1660),
                GeoToScreen(6.1045, 125.1820),
                GeoToScreen(6.1015, 125.2060),
                GeoToScreen(6.0740, 125.2060)
            };
            using (var bayBrush = new SolidBrush(Color.FromArgb(207, 225, 234)))
                g.FillPolygon(bayBrush, bayPoints);

            using (var bayLabelFont = new Font("Georgia", 8f, FontStyle.Italic))
            using (var bayTextBrush = new SolidBrush(Color.FromArgb(95, 134, 153)))
                g.DrawString("Sarangani Bay", bayLabelFont, bayTextBrush, GeoToScreen(6.0860, 125.1740));

            using (var gridPen = new Pen(Color.FromArgb(228, 220, 206), 1f))
            {
                for (int i = 1; i < 10; i++)
                {
                    float gx = Width * i / 10f;
                    g.DrawLine(gridPen, gx, 0, gx, Height);
                }
                for (int j = 1; j < 7; j++)
                {
                    float gy = Height * j / 7f;
                    g.DrawLine(gridPen, 0, gy, Width, gy);
                }
            }

            using (var roadPen = new Pen(Color.FromArgb(255, 252, 246), 4.2f))
            using (var roadEdgePen = new Pen(Color.FromArgb(212, 201, 184), 5.6f))
            {
                DrawRoad(g, roadEdgePen, roadPen, (6.095, 125.145), (6.124, 125.152), (6.129, 125.176), (6.122, 125.198));
                DrawRoad(g, roadEdgePen, roadPen, (6.107, 125.171), (6.129, 125.174));
                DrawRoad(g, roadEdgePen, roadPen, (6.108, 125.182), (6.137, 125.186));
                DrawRoad(g, roadEdgePen, roadPen, (6.108, 125.160), (6.115, 125.195));
            }

            using (var lblFont = new Font("Segoe UI", 6.8f, FontStyle.Bold))
            using (var lblBrush = new SolidBrush(Color.FromArgb(132, 118, 102)))
            {
                g.DrawString("National Hwy", lblFont, lblBrush, GeoToScreen(6.1325, 125.1540));
                g.DrawString("Pioneer Ave", lblFont, lblBrush, GeoToScreen(6.1225, 125.1610));
                g.DrawString("J. Catolico Ave", lblFont, lblBrush, GeoToScreen(6.1260, 125.1850));
            }

            PointF customerPt = GeoToScreen(_pinLat, _pinLng);
            if (_activeQuote != null)
            {
                PointF branchPt = GeoToScreen(_activeQuote.BranchLatitude, _activeQuote.BranchLongitude);
                using var routePen = new Pen(ThemePalette.CaramelTitle, 2.4f) { DashStyle = DashStyle.Dash };
                g.DrawLine(routePen, branchPt, customerPt);
            }

            using (var branchFont = new Font("Segoe UI", 7f, FontStyle.Bold))
            {
                foreach (var b in DeliveryLocationService.Branches)
                {
                    PointF pt = GeoToScreen(b.Latitude, b.Longitude);
                    bool isAssigned = _activeQuote != null &&
                                      b.Name.Equals(_activeQuote.AssignedBranchName, StringComparison.OrdinalIgnoreCase);

                    float r = isAssigned ? 7.5f : 5.5f;
                    using var fill = new SolidBrush(isAssigned ? ThemePalette.EspressoDark : Color.FromArgb(95, 76, 63));
                    using var ring = new Pen(Color.White, 2f);
                    g.FillEllipse(fill, pt.X - r, pt.Y - r, r * 2, r * 2);
                    g.DrawEllipse(ring, pt.X - r, pt.Y - r, r * 2, r * 2);

                    string shortName = b.Name.Replace("CafeBrew ", "");
                    using var txtBrush = new SolidBrush(isAssigned ? ThemePalette.EspressoDark : ThemePalette.TextMuted);
                    g.DrawString(shortName, branchFont, txtBrush, pt.X + 9, pt.Y - 6);
                }
            }

            using (var halo = new SolidBrush(Color.FromArgb(55, 148, 63, 16)))
                g.FillEllipse(halo, customerPt.X - 15, customerPt.Y - 15, 30, 30);

            using (var pinFill = new SolidBrush(ThemePalette.CaramelTitle))
            using (var pinBorder = new Pen(Color.White, 2.2f))
            {
                g.FillEllipse(pinFill, customerPt.X - 7.5f, customerPt.Y - 7.5f, 15, 15);
                g.DrawEllipse(pinBorder, customerPt.X - 7.5f, customerPt.Y - 7.5f, 15, 15);
            }

            string hudText = _activeQuote != null
                ? $"Click/Drag to pin  •  {_activeQuote.DistanceKm:0.0} km  •  ~{_activeQuote.EstimatedMinutes} mins"
                : "Click or drag on the General Santos City map to pin your delivery spot";
            var hudRect = new RectangleF(10, 8, Width - 20, 24);
            using (var hudPath = RoundedPanel.CreateRoundPathF(hudRect, 12))
            using (var hudBg = new SolidBrush(Color.FromArgb(220, 27, 20, 16)))
            using (var hudFont = new Font("Segoe UI", 7.8f, FontStyle.Bold))
            {
                g.FillPath(hudBg, hudPath);
                TextRenderer.DrawText(g, hudText, hudFont, Rectangle.Round(hudRect), Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }

            g.ResetClip();

            using var borderPen = new Pen(ThemePalette.BorderSubtle, 1.2f);
            g.DrawPath(borderPen, clipPath);
        }

        private void DrawRoad(Graphics g, Pen edgePen, Pen roadPen, params (double Lat, double Lng)[] pts)
        {
            var screenPts = pts.Select(p => GeoToScreen(p.Lat, p.Lng)).ToArray();
            g.DrawLines(edgePen, screenPts);
            g.DrawLines(roadPen, screenPts);
        }
    }
}
