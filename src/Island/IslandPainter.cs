using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;

namespace PengingatSholat
{
    public static partial class IslandPainter
    {
        private static readonly Color White = Color.White;
        private static readonly Color Gray = Color.FromArgb(201, 201, 206);
        private static readonly Color DimGray = Color.FromArgb(165, 165, 171);
        private static readonly Color ButtonGray = Color.FromArgb(28, 28, 31);

        public static Bitmap DrawContent(IslandContent content, float scale)
        {
            SizeF size = IslandLayout.SizeOf(content.Shape);
            int width = (int)Math.Ceiling(size.Width * scale);
            int height = (int)Math.Ceiling(size.Height * scale);
            Bitmap image = new Bitmap(width, height, PixelFormat.Format32bppPArgb);

            using (Graphics g = Graphics.FromImage(image))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.ScaleTransform(scale, scale);

                switch (content.Shape)
                {
                    case IslandShape.Soon:
                        DrawSoon(g, content);
                        break;
                    case IslandShape.Adhan:
                        DrawAdhan(g, content);
                        break;
                    case IslandShape.Missed:
                        DrawMissed(g, content);
                        break;
                    case IslandShape.Schedule:
                        DrawSchedule(g, content);
                        break;
                    default:
                        DrawCompact(g, content);
                        break;
                }
            }

            return image;
        }

        public static Bitmap DrawFrame(Bitmap content, SizeF size, float opacity, float scale)
        {
            int width = (int)Math.Ceiling(size.Width * scale);
            int height = (int)Math.Ceiling(size.Height * scale);
            float radius = Math.Min(40 * scale, height / 2f);
            Bitmap image = new Bitmap(width, height, PixelFormat.Format32bppPArgb);

            using (Graphics g = Graphics.FromImage(image))
            using (
                GraphicsPath path = RoundedRectangle(new RectangleF(0, 0, width, height), radius)
            )
            using (ImageAttributes transparency = new ImageAttributes())
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.FillPath(Brushes.Black, path);
                g.SetClip(path);

                transparency.SetColorMatrix(new ColorMatrix { Matrix33 = opacity });
                Rectangle destination = new Rectangle(
                    (width - content.Width) / 2,
                    0,
                    content.Width,
                    content.Height
                );
                g.DrawImage(
                    content,
                    destination,
                    0,
                    0,
                    content.Width,
                    content.Height,
                    GraphicsUnit.Pixel,
                    transparency
                );
            }

            return image;
        }

        public static Bitmap DrawTrayIcon(Prayer prayer, int size)
        {
            Bitmap image = new Bitmap(size, size, PixelFormat.Format32bppArgb);

            using (Graphics g = Graphics.FromImage(image))
            using (GraphicsPath path = RoundedRectangle(new RectangleF(0, 0, 24, 24), 7))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.ScaleTransform(size / 24f, size / 24f);
                g.FillPath(Brushes.Black, path);
                DrawIcon(g, prayer, new RectangleF(3, 3, 18, 18));
            }

            return image;
        }

        public static Color ColorOf(Prayer prayer)
        {
            switch (prayer)
            {
                case Prayer.Subuh:
                    return Color.FromArgb(143, 180, 255);
                case Prayer.Dzuhur:
                    return Color.FromArgb(255, 223, 107);
                case Prayer.Ashar:
                    return Color.FromArgb(255, 180, 92);
                case Prayer.Maghrib:
                    return Color.FromArgb(255, 141, 120);
                default:
                    return Color.FromArgb(186, 169, 255);
            }
        }

        public static void DrawIcon(Graphics g, Prayer prayer, RectangleF area)
        {
            GraphicsState savedState = g.Save();
            g.TranslateTransform(area.X, area.Y);
            g.ScaleTransform(area.Width / 24, area.Height / 24);

            using (Brush brush = new SolidBrush(ColorOf(prayer)))
            using (Pen pen = new Pen(ColorOf(prayer), 1.8f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;

                switch (prayer)
                {
                    case Prayer.Subuh:
                        g.DrawArc(pen, 6, 11, 12, 12, 180, 180);
                        break;
                    case Prayer.Dzuhur:
                        g.FillEllipse(brush, 6.5f, 2.5f, 11, 11);
                        break;
                    case Prayer.Ashar:
                        g.FillEllipse(brush, 10.5f, 5.5f, 11, 11);
                        break;
                    case Prayer.Maghrib:
                        g.FillPie(brush, 5, 10, 14, 14, 180, 180);
                        break;
                    case Prayer.Isya:
                        g.FillEllipse(brush, 4, 4, 16, 16);
                        g.FillEllipse(Brushes.Black, 9.5f, 1.5f, 14, 14);
                        break;
                }

                if (prayer != Prayer.Isya)
                {
                    g.DrawLine(pen, 2.5f, 20, 21.5f, 20);
                }
            }

            g.Restore(savedState);
        }

        private static void DrawCompact(Graphics g, IslandContent content)
        {
            Prayer prayer = content.Next.Prayer;
            bool isMuted = content.MutedUntil != null;
            string remaining = isMuted
                ? PrayerClock.MuteText(content.MutedUntil.Value)
                : PrayerClock.IslandText(content.Next, content.Now);

            if (isMuted)
            {
                DrawMutedIcon(g, new RectangleF(13, 8, 22, 22));
            }
            else
            {
                DrawIcon(g, prayer, new RectangleF(13, 8, 22, 22));
            }
            DrawText(
                g,
                prayer.ToString(),
                14,
                true,
                White,
                new RectangleF(44, 0, 80, 38),
                StringAlignment.Near
            );
            DrawText(
                g,
                remaining,
                14,
                false,
                Gray,
                new RectangleF(100, 0, 169, 38),
                StringAlignment.Far
            );
        }

        private static void DrawSchedule(Graphics g, IslandContent content)
        {
            PrayerTime next = content.Next;
            DaySchedule day = next.Day;
            string remaining = PrayerClock.RemainingText(next.Time - content.Now);
            string source = day.IsEstimate
                ? "Estimate, waiting for internet"
                : "Kemenag RI schedule";

            DrawText(
                g,
                remaining,
                28,
                true,
                White,
                new RectangleF(28, 22, 320, 36),
                StringAlignment.Near
            );
            DrawText(
                g,
                "Until " + next.Prayer,
                15,
                true,
                ColorOf(next.Prayer),
                new RectangleF(28, 58, 250, 22),
                StringAlignment.Near
            );
            DrawText(
                g,
                content.City,
                15,
                true,
                White,
                new RectangleF(332, 30, 200, 22),
                StringAlignment.Far
            );
            DrawText(
                g,
                PrayerClock.DateText(day, content.Now),
                15,
                false,
                Gray,
                new RectangleF(332, 52, 200, 22),
                StringAlignment.Far
            );

            GraphicsState savedState = g.Save();
            g.TranslateTransform(28, 90);
            DrawSunPath(g, IslandLayout.SunPosition(day, content.Now));
            g.Restore(savedState);

            DrawPrayerTimes(g, content);

            DrawText(
                g,
                source,
                13,
                false,
                DimGray,
                new RectangleF(28, 252, 300, 40),
                StringAlignment.Near
            );
            DrawButton(g, IslandLayout.Settings, "Settings", ButtonGray, White);
            DrawButton(g, IslandLayout.Close, "Close", ButtonGray, White);
        }

        private static void DrawPrayerTimes(Graphics g, IslandContent content)
        {
            foreach (Prayer prayer in Enum.GetValues(typeof(Prayer)))
            {
                DateTimeOffset time = content.Next.Day.TimeOf(prayer);
                string timeText = time.ToString("HH:mm", CultureInfo.InvariantCulture);
                bool isNext = prayer == content.Next.Prayer;
                bool isPast = time <= content.Now;
                float left = 28 + (int)prayer * 100.8f;

                DrawText(
                    g,
                    prayer.ToString(),
                    14,
                    isNext,
                    isNext ? ColorOf(prayer) : Gray,
                    new RectangleF(left, 194, 100.8f, 20),
                    StringAlignment.Center
                );
                DrawText(
                    g,
                    timeText,
                    19,
                    true,
                    isPast ? DimGray : White,
                    new RectangleF(left, 213, 100.8f, 26),
                    StringAlignment.Center
                );
            }
        }

        private static void DrawSunPath(Graphics g, float sunX)
        {
            PointF[] points =
            {
                new PointF(0, 92),
                new PointF(20, 90),
                new PointF(36, 84),
                new PointF(50, 78),
                new PointF(90, 60),
                new PointF(110, 12),
                new PointF(151, 12),
                new PointF(190, 12),
                new PointF(215, 22),
                new PointF(252, 32),
                new PointF(290, 43),
                new PointF(316, 47),
                new PointF(353, 62),
                new PointF(390, 75),
                new PointF(420, 84),
                new PointF(454, 86),
                new PointF(475, 87),
                new PointF(490, 88),
                new PointF(504, 88),
            };

            using (GraphicsPath path = new GraphicsPath())
            using (Pen horizon = new Pen(Color.FromArgb(58, 58, 63), 1.5f))
            using (Pen pastPen = new Pen(White, 3))
            using (Pen futurePen = new Pen(Color.FromArgb(85, 85, 91), 3))
            {
                futurePen.DashPattern = new[] { 0.4f, 2.6f };
                futurePen.DashCap = DashCap.Round;
                path.AddBeziers(points);

                g.DrawLine(horizon, 0, 62, 504, 62);
                g.SetClip(new RectangleF(sunX, 0, 510 - sunX, 98));
                g.DrawPath(futurePen, path);
                g.SetClip(new RectangleF(-2, 0, sunX + 2, 98));
                g.DrawPath(pastPen, path);
                g.ResetClip();

                foreach (Prayer prayer in Enum.GetValues(typeof(Prayer)))
                {
                    DrawDot(g, points[3 + (int)prayer * 3], 5.5f, ColorOf(prayer));
                }

                path.Flatten();
                DrawDot(g, PointAt(path.PathPoints, sunX), 9, Color.FromArgb(255, 240, 220));
            }
        }

        private static PointF PointAt(PointF[] line, float x)
        {
            for (int i = 1; i < line.Length; i++)
            {
                if (line[i].X >= x)
                {
                    float progress = (x - line[i - 1].X) / (line[i].X - line[i - 1].X);

                    return new PointF(x, Animation.Interpolate(line[i - 1].Y, line[i].Y, progress));
                }
            }

            return line[line.Length - 1];
        }

        private static void DrawDot(Graphics g, PointF center, float radius, Color color)
        {
            float outerRadius = radius + 2;

            using (Brush brush = new SolidBrush(color))
            {
                g.FillEllipse(
                    Brushes.Black,
                    center.X - outerRadius,
                    center.Y - outerRadius,
                    outerRadius * 2,
                    outerRadius * 2
                );
                g.FillEllipse(brush, center.X - radius, center.Y - radius, radius * 2, radius * 2);
            }
        }

        private static void DrawButton(
            Graphics g,
            RectangleF area,
            string text,
            Color background,
            Color textColor
        )
        {
            using (GraphicsPath path = RoundedRectangle(area, area.Height / 2))
            using (Brush brush = new SolidBrush(background))
            {
                g.FillPath(brush, path);
            }

            DrawText(g, text, 14, false, textColor, area, StringAlignment.Center);
        }

        private static void DrawText(
            Graphics g,
            string text,
            float size,
            bool bold,
            Color color,
            RectangleF area,
            StringAlignment align
        )
        {
            string fontName = bold ? "Segoe UI Semibold" : "Segoe UI";
            size = FitSize(g, text, fontName, size, area.Width);

            using (Font font = new Font(fontName, size, GraphicsUnit.Pixel))
            using (Brush brush = new SolidBrush(color))
            using (StringFormat format = new StringFormat(StringFormat.GenericTypographic))
            {
                format.FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip;
                format.LineAlignment = StringAlignment.Center;
                format.Alignment = align;
                g.DrawString(text, font, brush, area, format);
            }
        }

        // Teks yang terlalu panjang dikecilkan supaya tidak menabrak sebelahnya
        private static float FitSize(
            Graphics g,
            string text,
            string fontName,
            float size,
            float width
        )
        {
            using (Font font = new Font(fontName, size, GraphicsUnit.Pixel))
            {
                float textWidth = g.MeasureString(
                    text,
                    font,
                    PointF.Empty,
                    StringFormat.GenericTypographic
                ).Width;

                return textWidth <= width ? size : size * width / textWidth;
            }
        }

        private static GraphicsPath RoundedRectangle(RectangleF area, float radius)
        {
            float d = radius * 2;
            GraphicsPath path = new GraphicsPath();

            path.AddArc(area.Left, area.Top, d, d, 180, 90);
            path.AddArc(area.Right - d, area.Top, d, d, 270, 90);
            path.AddArc(area.Right - d, area.Bottom - d, d, d, 0, 90);
            path.AddArc(area.Left, area.Bottom - d, d, d, 90, 90);
            path.CloseFigure();

            return path;
        }
    }
}
