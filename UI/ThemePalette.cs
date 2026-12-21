using System.Collections.Concurrent;
using System.Drawing.Drawing2D;

namespace CafeApplication.UI
{
    public static class ThemePalette
    {
        public static readonly Color EspressoDark = Color.FromArgb(27, 20, 16);
        public static readonly Color EspressoHeader = Color.FromArgb(38, 30, 25);
        public static readonly Color CreamBg = Color.FromArgb(245, 239, 230);
        public static readonly Color WarmCanvas = Color.FromArgb(250, 247, 242);
        public static readonly Color CardWhite = Color.White;
        public static readonly Color PillCream = Color.FromArgb(239, 236, 230);
        public static readonly Color StripeTan = Color.FromArgb(200, 173, 141);
        public static readonly Color CaramelTitle = Color.FromArgb(148, 63, 16);
        public static readonly Color TextDark = Color.FromArgb(30, 23, 19);
        public static readonly Color TextMuted = Color.FromArgb(110, 100, 93);
        public static readonly Color BorderSubtle = Color.FromArgb(228, 221, 212);
    }

    public static class AssetLoader
    {
        private static readonly string AssetsDir = Path.Combine(AppContext.BaseDirectory, "Assets");
        private static readonly ConcurrentDictionary<string, Image?> Cache = new(StringComparer.OrdinalIgnoreCase);

        public static Image? Load(string fileName)
        {
            return Cache.GetOrAdd(fileName, static name =>
            {
                try
                {
                    string path = Path.Combine(AssetsDir, name);
                    if (File.Exists(path))
                    {
                        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                        using var loaded = Image.FromStream(stream);
                        return new Bitmap(loaded);
                    }
                }
                catch { }
                return null;
            });
        }

        public static void DrawImageCover(Graphics g, Image image, Rectangle destRect)
        {
            if (destRect.Width <= 0 || destRect.Height <= 0 || image.Width <= 0 || image.Height <= 0)
                return;

            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            float imgAspect = (float)image.Width / image.Height;
            float destAspect = (float)destRect.Width / destRect.Height;

            RectangleF srcRect;
            if (imgAspect > destAspect)
            {
                float srcWidth = image.Height * destAspect;
                float srcX = (image.Width - srcWidth) / 2f;
                srcRect = new RectangleF(srcX, 0, srcWidth, image.Height);
            }
            else
            {
                float srcHeight = image.Width / destAspect;
                float srcY = (image.Height - srcHeight) / 2f;
                srcRect = new RectangleF(0, srcY, image.Width, srcHeight);
            }

            g.DrawImage(image, destRect, srcRect, GraphicsUnit.Pixel);
        }
    }
}
