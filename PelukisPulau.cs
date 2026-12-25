using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace PengingatSholat
{
    public static class PelukisPulau
    {
        public static Bitmap Kecil(Sholat sholat, string sisa, float skala)
        {
            int lebar = (int)Math.Ceiling(286 * skala);
            int tinggi = (int)Math.Ceiling(38 * skala);
            Bitmap gambar = new Bitmap(lebar, tinggi, PixelFormat.Format32bppPArgb);

            using (Graphics g = Graphics.FromImage(gambar))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.ScaleTransform(skala, skala);

                Latar(g, 286, 38, 19);
                Ikon(g, sholat, new RectangleF(13, 8, 22, 22));

                using (Font tebal = new Font("Segoe UI Semibold", 14, GraphicsUnit.Pixel))
                using (Font biasa = new Font("Segoe UI", 14, GraphicsUnit.Pixel))
                using (Brush abu = new SolidBrush(Color.FromArgb(201, 201, 206)))
                using (StringFormat kiri = new StringFormat())
                using (StringFormat kanan = new StringFormat())
                {
                    kiri.LineAlignment = StringAlignment.Center;
                    kanan.LineAlignment = StringAlignment.Center;
                    kanan.Alignment = StringAlignment.Far;

                    g.DrawString(
                        sholat.ToString(),
                        tebal,
                        Brushes.White,
                        new RectangleF(41, 0, 90, 38),
                        kiri
                    );
                    g.DrawString(sisa, biasa, abu, new RectangleF(100, 0, 172, 38), kanan);
                }
            }

            return gambar;
        }

        public static Bitmap UntukTray(Sholat sholat, int ukuran)
        {
            Bitmap gambar = new Bitmap(ukuran, ukuran, PixelFormat.Format32bppArgb);

            using (Graphics g = Graphics.FromImage(gambar))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.ScaleTransform(ukuran / 24f, ukuran / 24f);

                Latar(g, 24, 24, 7);
                Ikon(g, sholat, new RectangleF(3, 3, 18, 18));
            }

            return gambar;
        }

        public static Color Warna(Sholat sholat)
        {
            switch (sholat)
            {
                case Sholat.Subuh:
                    return Color.FromArgb(143, 180, 255);
                case Sholat.Dzuhur:
                    return Color.FromArgb(255, 223, 107);
                case Sholat.Ashar:
                    return Color.FromArgb(255, 180, 92);
                case Sholat.Maghrib:
                    return Color.FromArgb(255, 141, 120);
                default:
                    return Color.FromArgb(186, 169, 255);
            }
        }

        public static void Ikon(Graphics g, Sholat sholat, RectangleF area)
        {
            GraphicsState semula = g.Save();
            g.TranslateTransform(area.X, area.Y);
            g.ScaleTransform(area.Width / 24, area.Height / 24);

            using (Brush isi = new SolidBrush(Warna(sholat)))
            using (Pen garis = new Pen(Warna(sholat), 1.8f))
            {
                garis.StartCap = LineCap.Round;
                garis.EndCap = LineCap.Round;

                switch (sholat)
                {
                    case Sholat.Subuh:
                        g.DrawArc(garis, 6, 11, 12, 12, 180, 180);
                        break;
                    case Sholat.Dzuhur:
                        g.FillEllipse(isi, 6.5f, 2.5f, 11, 11);
                        break;
                    case Sholat.Ashar:
                        g.FillEllipse(isi, 10.5f, 5.5f, 11, 11);
                        break;
                    case Sholat.Maghrib:
                        g.FillPie(isi, 5, 10, 14, 14, 180, 180);
                        break;
                    case Sholat.Isya:
                        g.FillEllipse(isi, 4, 4, 16, 16);
                        g.FillEllipse(Brushes.Black, 9.5f, 1.5f, 14, 14);
                        break;
                }

                if (sholat != Sholat.Isya)
                {
                    g.DrawLine(garis, 2.5f, 20, 21.5f, 20);
                }
            }

            g.Restore(semula);
        }

        private static void Latar(Graphics g, float lebar, float tinggi, float sudut)
        {
            float d = sudut * 2;

            using (GraphicsPath jalur = new GraphicsPath())
            {
                jalur.AddArc(0, 0, d, d, 180, 90);
                jalur.AddArc(lebar - d, 0, d, d, 270, 90);
                jalur.AddArc(lebar - d, tinggi - d, d, d, 0, 90);
                jalur.AddArc(0, tinggi - d, d, d, 90, 90);
                jalur.CloseFigure();
                g.FillPath(Brushes.Black, jalur);
            }
        }
    }
}
