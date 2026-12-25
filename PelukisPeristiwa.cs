using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace PengingatSholat
{
    public static partial class PelukisPulau
    {
        private static void Segera(Graphics g, IsiPulau isi)
        {
            Sholat sholat = isi.Sorotan.Sholat;
            string mundur = Penentu.TeksHitungMundur(isi.Sorotan.Waktu - isi.Sekarang);

            Ikon(g, sholat, new RectangleF(20, 16, 28, 28));
            Tulis(
                g,
                sholat + " sebentar lagi",
                17,
                true,
                Putih,
                new RectangleF(61, 0, 195, 60),
                StringAlignment.Near
            );
            Tulis(
                g,
                mundur,
                24,
                true,
                Warna(sholat),
                new RectangleF(244, 0, 80, 60),
                StringAlignment.Far
            );
        }

        private static void Adzan(Graphics g, IsiPulau isi)
        {
            Sholat sholat = isi.Sorotan.Sholat;
            string jam = isi.Sorotan.Waktu.ToString("HH:mm", CultureInfo.InvariantCulture);

            Ikon(g, sholat, new RectangleF(24, 26, 56, 56));
            Tulis(
                g,
                sholat.ToString(),
                30,
                true,
                Putih,
                new RectangleF(96, 24, 220, 38),
                StringAlignment.Near
            );
            Tulis(
                g,
                "Telah tiba, " + jam + " di " + isi.Kota,
                15,
                false,
                Abu,
                new RectangleF(96, 62, 220, 22),
                StringAlignment.Near
            );

            if (isi.Berbunyi)
            {
                Gelombang(g, Warna(sholat), isi.Detik);
            }

            GambarTombol(
                g,
                Tata.Hentikan,
                isi.Berbunyi ? "Hentikan" : "Oke",
                Warna(sholat),
                AbuTombol
            );
        }

        private static void Terlewat(Graphics g, IsiPulau isi)
        {
            Sholat sholat = isi.Sorotan.Sholat;

            Ikon(g, sholat, new RectangleF(22, 22, 40, 40));
            Tulis(
                g,
                sholat + " sudah masuk",
                20,
                true,
                Putih,
                new RectangleF(77, 16, 270, 28),
                StringAlignment.Near
            );
            Tulis(
                g,
                Penentu.TeksTerlewat(isi.Sorotan, isi.Sekarang),
                15,
                false,
                Abu,
                new RectangleF(77, 44, 270, 22),
                StringAlignment.Near
            );
            GambarTombol(g, Tata.Oke, "Oke", Color.FromArgb(42, 42, 46), Putih);
        }

        private static void IkonSenyap(Graphics g, RectangleF area)
        {
            GraphicsState semula = g.Save();
            g.TranslateTransform(area.X, area.Y);
            g.ScaleTransform(area.Width / 24, area.Height / 24);

            PointF[] pengeras =
            {
                new PointF(4, 9.5f),
                new PointF(7.5f, 9.5f),
                new PointF(12, 5.5f),
                new PointF(12, 18.5f),
                new PointF(7.5f, 14.5f),
                new PointF(4, 14.5f),
            };

            using (Pen garis = new Pen(Abu, 1.8f))
            {
                garis.LineJoin = LineJoin.Round;
                garis.StartCap = LineCap.Round;
                garis.EndCap = LineCap.Round;

                g.DrawPolygon(garis, pengeras);
                g.DrawLine(garis, 16, 9.5f, 21, 14.5f);
                g.DrawLine(garis, 21, 9.5f, 16, 14.5f);
            }

            g.Restore(semula);
        }

        private static void Gelombang(Graphics g, Color warna, float detik)
        {
            float[] tinggi = { 14, 26, 18, 30, 16 };

            using (Pen garis = new Pen(warna, 4))
            {
                garis.StartCap = LineCap.Round;
                garis.EndCap = LineCap.Round;

                for (int i = 0; i < tinggi.Length; i++)
                {
                    float x = 332 + i * 8;
                    float setengah = tinggi[i] * Gerak.Gelombang(i, detik) / 2 - 2;

                    g.DrawLine(garis, x, 54 - setengah, x, 54 + setengah);
                }
            }
        }
    }
}
