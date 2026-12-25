using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;

namespace PengingatSholat
{
    public static partial class PelukisPulau
    {
        private static readonly Color Putih = Color.White;
        private static readonly Color Abu = Color.FromArgb(201, 201, 206);
        private static readonly Color AbuRedup = Color.FromArgb(165, 165, 171);
        private static readonly Color AbuTombol = Color.FromArgb(28, 28, 31);

        public static Bitmap Isi(IsiPulau isi, float skala)
        {
            SizeF ukuran = Tata.Ukuran(isi.Bentuk);
            int lebar = (int)Math.Ceiling(ukuran.Width * skala);
            int tinggi = (int)Math.Ceiling(ukuran.Height * skala);
            Bitmap gambar = new Bitmap(lebar, tinggi, PixelFormat.Format32bppPArgb);

            using (Graphics g = Graphics.FromImage(gambar))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.ScaleTransform(skala, skala);

                switch (isi.Bentuk)
                {
                    case Bentuk.Segera:
                        Segera(g, isi);
                        break;
                    case Bentuk.Adzan:
                        Adzan(g, isi);
                        break;
                    case Bentuk.Terlewat:
                        Terlewat(g, isi);
                        break;
                    case Bentuk.Jadwal:
                        Jadwal(g, isi);
                        break;
                    default:
                        Kecil(g, isi);
                        break;
                }
            }

            return gambar;
        }

        public static Bitmap Bingkai(Bitmap isi, SizeF ukuran, float kepekatan, float skala)
        {
            int lebar = (int)Math.Ceiling(ukuran.Width * skala);
            int tinggi = (int)Math.Ceiling(ukuran.Height * skala);
            float sudut = Math.Min(40 * skala, tinggi / 2f);
            Bitmap gambar = new Bitmap(lebar, tinggi, PixelFormat.Format32bppPArgb);

            using (Graphics g = Graphics.FromImage(gambar))
            using (GraphicsPath jalur = KotakBulat(new RectangleF(0, 0, lebar, tinggi), sudut))
            using (ImageAttributes tembus = new ImageAttributes())
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.FillPath(Brushes.Black, jalur);
                g.SetClip(jalur);

                tembus.SetColorMatrix(new ColorMatrix { Matrix33 = kepekatan });
                Rectangle tempat = new Rectangle((lebar - isi.Width) / 2, 0, isi.Width, isi.Height);
                g.DrawImage(isi, tempat, 0, 0, isi.Width, isi.Height, GraphicsUnit.Pixel, tembus);
            }

            return gambar;
        }

        public static Bitmap UntukTray(Sholat sholat, int ukuran)
        {
            Bitmap gambar = new Bitmap(ukuran, ukuran, PixelFormat.Format32bppArgb);

            using (Graphics g = Graphics.FromImage(gambar))
            using (GraphicsPath jalur = KotakBulat(new RectangleF(0, 0, 24, 24), 7))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.ScaleTransform(ukuran / 24f, ukuran / 24f);
                g.FillPath(Brushes.Black, jalur);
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

        private static void Kecil(Graphics g, IsiPulau isi)
        {
            Sholat sholat = isi.Berikutnya.Sholat;
            bool senyap = isi.SenyapSampai != null;
            string sisa = senyap
                ? Penentu.TeksSenyap(isi.SenyapSampai.Value)
                : Penentu.TeksPulau(isi.Berikutnya, isi.Sekarang);

            if (senyap)
            {
                IkonSenyap(g, new RectangleF(13, 8, 22, 22));
            }
            else
            {
                Ikon(g, sholat, new RectangleF(13, 8, 22, 22));
            }
            Tulis(
                g,
                sholat.ToString(),
                14,
                true,
                Putih,
                new RectangleF(44, 0, 80, 38),
                StringAlignment.Near
            );
            Tulis(g, sisa, 14, false, Abu, new RectangleF(100, 0, 169, 38), StringAlignment.Far);
        }

        private static void Jadwal(Graphics g, IsiPulau isi)
        {
            WaktuSholat berikutnya = isi.Berikutnya;
            JadwalHari hari = berikutnya.Hari;
            string sisa = Penentu.TeksSisa(berikutnya.Waktu - isi.Sekarang);
            string sumber = hari.Perkiraan ? "Perkiraan, menunggu internet" : "Jadwal Kemenag RI";

            Tulis(g, sisa, 28, true, Putih, new RectangleF(28, 22, 320, 36), StringAlignment.Near);
            Tulis(
                g,
                "Menuju " + berikutnya.Sholat,
                15,
                true,
                Warna(berikutnya.Sholat),
                new RectangleF(28, 58, 250, 22),
                StringAlignment.Near
            );
            Tulis(
                g,
                isi.Kota,
                15,
                true,
                Putih,
                new RectangleF(332, 30, 200, 22),
                StringAlignment.Far
            );
            Tulis(
                g,
                Penentu.TeksTanggal(hari, isi.Sekarang),
                15,
                false,
                Abu,
                new RectangleF(332, 52, 200, 22),
                StringAlignment.Far
            );

            GraphicsState semula = g.Save();
            g.TranslateTransform(28, 90);
            Lengkung(g, Tata.PosisiMatahari(hari, isi.Sekarang));
            g.Restore(semula);

            LimaWaktu(g, isi);

            Tulis(
                g,
                sumber,
                13,
                false,
                AbuRedup,
                new RectangleF(28, 252, 300, 40),
                StringAlignment.Near
            );
            GambarTombol(g, Tata.Pengaturan, "Pengaturan", AbuTombol, Putih);
            GambarTombol(g, Tata.Tutup, "Tutup", AbuTombol, Putih);
        }

        private static void LimaWaktu(Graphics g, IsiPulau isi)
        {
            foreach (Sholat sholat in Enum.GetValues(typeof(Sholat)))
            {
                DateTimeOffset waktu = isi.Berikutnya.Hari.Waktu(sholat);
                string jam = waktu.ToString("HH:mm", CultureInfo.InvariantCulture);
                bool berikutnya = sholat == isi.Berikutnya.Sholat;
                bool sudahLewat = waktu <= isi.Sekarang;
                float kiri = 28 + (int)sholat * 100.8f;

                Tulis(
                    g,
                    sholat.ToString(),
                    14,
                    berikutnya,
                    berikutnya ? Warna(sholat) : Abu,
                    new RectangleF(kiri, 194, 100.8f, 20),
                    StringAlignment.Center
                );
                Tulis(
                    g,
                    jam,
                    19,
                    true,
                    sudahLewat ? AbuRedup : Putih,
                    new RectangleF(kiri, 213, 100.8f, 26),
                    StringAlignment.Center
                );
            }
        }

        private static void Lengkung(Graphics g, float matahari)
        {
            PointF[] titik =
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

            using (GraphicsPath jalur = new GraphicsPath())
            using (Pen cakrawala = new Pen(Color.FromArgb(58, 58, 63), 1.5f))
            using (Pen sudahLewat = new Pen(Putih, 3))
            using (Pen belumLewat = new Pen(Color.FromArgb(85, 85, 91), 3))
            {
                belumLewat.DashPattern = new[] { 0.4f, 2.6f };
                belumLewat.DashCap = DashCap.Round;
                jalur.AddBeziers(titik);

                g.DrawLine(cakrawala, 0, 62, 504, 62);
                g.SetClip(new RectangleF(matahari, 0, 510 - matahari, 98));
                g.DrawPath(belumLewat, jalur);
                g.SetClip(new RectangleF(-2, 0, matahari + 2, 98));
                g.DrawPath(sudahLewat, jalur);
                g.ResetClip();

                foreach (Sholat sholat in Enum.GetValues(typeof(Sholat)))
                {
                    Bulatan(g, titik[3 + (int)sholat * 3], 5.5f, Warna(sholat));
                }

                jalur.Flatten();
                Bulatan(g, TitikPada(jalur.PathPoints, matahari), 9, Color.FromArgb(255, 240, 220));
            }
        }

        private static PointF TitikPada(PointF[] garis, float x)
        {
            for (int i = 1; i < garis.Length; i++)
            {
                if (garis[i].X >= x)
                {
                    float bagian = (x - garis[i - 1].X) / (garis[i].X - garis[i - 1].X);

                    return new PointF(x, Gerak.Antara(garis[i - 1].Y, garis[i].Y, bagian));
                }
            }

            return garis[garis.Length - 1];
        }

        private static void Bulatan(Graphics g, PointF pusat, float jari, Color warna)
        {
            float tepi = jari + 2;

            using (Brush isi = new SolidBrush(warna))
            {
                g.FillEllipse(Brushes.Black, pusat.X - tepi, pusat.Y - tepi, tepi * 2, tepi * 2);
                g.FillEllipse(isi, pusat.X - jari, pusat.Y - jari, jari * 2, jari * 2);
            }
        }

        private static void GambarTombol(
            Graphics g,
            RectangleF area,
            string teks,
            Color latar,
            Color warnaTeks
        )
        {
            using (GraphicsPath jalur = KotakBulat(area, area.Height / 2))
            using (Brush isi = new SolidBrush(latar))
            {
                g.FillPath(isi, jalur);
            }

            Tulis(g, teks, 14, false, warnaTeks, area, StringAlignment.Center);
        }

        private static void Tulis(
            Graphics g,
            string teks,
            float ukuran,
            bool tebal,
            Color warna,
            RectangleF area,
            StringAlignment rata
        )
        {
            string huruf = tebal ? "Segoe UI Semibold" : "Segoe UI";
            ukuran = UkuranMuat(g, teks, huruf, ukuran, area.Width);

            using (Font font = new Font(huruf, ukuran, GraphicsUnit.Pixel))
            using (Brush kuas = new SolidBrush(warna))
            using (StringFormat format = new StringFormat(StringFormat.GenericTypographic))
            {
                format.FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip;
                format.LineAlignment = StringAlignment.Center;
                format.Alignment = rata;
                g.DrawString(teks, font, kuas, area, format);
            }
        }

        // Teks yang terlalu panjang dikecilkan supaya tidak menabrak sebelahnya
        private static float UkuranMuat(Graphics g, string teks, string huruf, float ukuran, float lebar)
        {
            using (Font font = new Font(huruf, ukuran, GraphicsUnit.Pixel))
            {
                float lebarTeks = g.MeasureString(teks, font, PointF.Empty, StringFormat.GenericTypographic).Width;

                return lebarTeks <= lebar ? ukuran : ukuran * lebar / lebarTeks;
            }
        }

        private static GraphicsPath KotakBulat(RectangleF area, float sudut)
        {
            float d = sudut * 2;
            GraphicsPath jalur = new GraphicsPath();

            jalur.AddArc(area.Left, area.Top, d, d, 180, 90);
            jalur.AddArc(area.Right - d, area.Top, d, d, 270, 90);
            jalur.AddArc(area.Right - d, area.Bottom - d, d, d, 0, 90);
            jalur.AddArc(area.Left, area.Bottom - d, d, d, 90, 90);
            jalur.CloseFigure();

            return jalur;
        }
    }
}
