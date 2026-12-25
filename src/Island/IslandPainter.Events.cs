using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace PengingatSholat
{
    public static partial class IslandPainter
    {
        private static void DrawSoon(Graphics g, IslandContent content)
        {
            Prayer prayer = content.Target.Prayer;
            string countdown = PrayerClock.CountdownText(content.Target.Time - content.Now);

            DrawIcon(g, prayer, new RectangleF(20, 16, 28, 28));
            DrawText(
                g,
                prayer + " sebentar lagi",
                17,
                true,
                White,
                new RectangleF(61, 0, 195, 60),
                StringAlignment.Near
            );
            DrawText(
                g,
                countdown,
                24,
                true,
                ColorOf(prayer),
                new RectangleF(244, 0, 80, 60),
                StringAlignment.Far
            );
        }

        private static void DrawAdhan(Graphics g, IslandContent content)
        {
            Prayer prayer = content.Target.Prayer;
            string time = content.Target.Time.ToString("HH:mm", CultureInfo.InvariantCulture);

            DrawIcon(g, prayer, new RectangleF(24, 26, 56, 56));
            DrawText(
                g,
                prayer.ToString(),
                30,
                true,
                White,
                new RectangleF(96, 24, 220, 38),
                StringAlignment.Near
            );
            DrawText(
                g,
                "Telah tiba, " + time + " di " + content.City,
                15,
                false,
                Gray,
                new RectangleF(96, 62, 220, 22),
                StringAlignment.Near
            );

            if (content.IsAudible)
            {
                DrawWave(g, ColorOf(prayer), content.Seconds);
            }

            DrawButton(
                g,
                IslandLayout.Stop,
                content.IsAudible ? "Hentikan" : "Oke",
                ColorOf(prayer),
                ButtonGray
            );
        }

        private static void DrawMissed(Graphics g, IslandContent content)
        {
            Prayer prayer = content.Target.Prayer;

            DrawIcon(g, prayer, new RectangleF(22, 22, 40, 40));
            DrawText(
                g,
                prayer + " sudah masuk",
                20,
                true,
                White,
                new RectangleF(77, 16, 270, 28),
                StringAlignment.Near
            );
            DrawText(
                g,
                PrayerClock.MissedText(content.Target, content.Now),
                15,
                false,
                Gray,
                new RectangleF(77, 44, 270, 22),
                StringAlignment.Near
            );
            DrawButton(g, IslandLayout.Ok, "Oke", Color.FromArgb(42, 42, 46), White);
        }

        private static void DrawMutedIcon(Graphics g, RectangleF area)
        {
            GraphicsState savedState = g.Save();
            g.TranslateTransform(area.X, area.Y);
            g.ScaleTransform(area.Width / 24, area.Height / 24);

            PointF[] speaker =
            {
                new PointF(4, 9.5f),
                new PointF(7.5f, 9.5f),
                new PointF(12, 5.5f),
                new PointF(12, 18.5f),
                new PointF(7.5f, 14.5f),
                new PointF(4, 14.5f),
            };

            using (Pen pen = new Pen(Gray, 1.8f))
            {
                pen.LineJoin = LineJoin.Round;
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;

                g.DrawPolygon(pen, speaker);
                g.DrawLine(pen, 16, 9.5f, 21, 14.5f);
                g.DrawLine(pen, 21, 9.5f, 16, 14.5f);
            }

            g.Restore(savedState);
        }

        private static void DrawWave(Graphics g, Color color, float seconds)
        {
            float[] heights = { 14, 26, 18, 30, 16 };

            using (Pen pen = new Pen(color, 4))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;

                for (int i = 0; i < heights.Length; i++)
                {
                    float x = 332 + i * 8;
                    float half = heights[i] * Animation.Wave(i, seconds) / 2 - 2;

                    g.DrawLine(pen, x, 54 - half, x, 54 + half);
                }
            }
        }
    }
}
