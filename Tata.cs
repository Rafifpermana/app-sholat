using System;
using System.Drawing;

namespace PengingatSholat
{
    public enum Bentuk
    {
        Kecil,
        Jadwal,
    }

    public enum Tombol
    {
        Tidak,
        Buka,
        Tutup,
    }

    public class IsiPulau
    {
        public Bentuk Bentuk { get; set; }
        public WaktuSholat Berikutnya { get; set; }
        public DateTimeOffset Sekarang { get; set; }
        public string Kota { get; set; }
    }

    public static class Tata
    {
        public static readonly RectangleF Tutup = new RectangleF(456, 252, 76, 40);

        public static SizeF Ukuran(Bentuk bentuk)
        {
            switch (bentuk)
            {
                case Bentuk.Jadwal:
                    return new SizeF(560, 314);
                default:
                    return new SizeF(286, 38);
            }
        }

        public static Tombol TombolDi(Bentuk bentuk, PointF titik)
        {
            if (bentuk == Bentuk.Kecil)
            {
                return Tombol.Buka;
            }

            return Tutup.Contains(titik) ? Tombol.Tutup : Tombol.Tidak;
        }

        public static float PosisiMatahari(JadwalHari hari, DateTimeOffset sekarang)
        {
            DateTimeOffset tengahMalam = hari.Waktu(Sholat.Subuh) - hari.Subuh;
            DateTimeOffset[] waktu =
            {
                tengahMalam,
                hari.Waktu(Sholat.Subuh),
                hari.Waktu(Sholat.Dzuhur),
                hari.Waktu(Sholat.Ashar),
                hari.Waktu(Sholat.Maghrib),
                hari.Waktu(Sholat.Isya),
                tengahMalam.AddDays(1),
            };
            float[] x = { 0, 50, 151, 252, 353, 454, 504 };

            if (sekarang <= tengahMalam)
            {
                return 0;
            }

            for (int i = 0; i < 6; i++)
            {
                if (sekarang < waktu[i + 1])
                {
                    double lewat = (sekarang - waktu[i]).TotalSeconds;
                    double panjang = (waktu[i + 1] - waktu[i]).TotalSeconds;

                    return Gerak.Antara(x[i], x[i + 1], (float)(lewat / panjang));
                }
            }

            return 504;
        }
    }
}
