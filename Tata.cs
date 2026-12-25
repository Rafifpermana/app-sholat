using System;
using System.Drawing;

namespace PengingatSholat
{
    public enum Bentuk
    {
        Kecil,
        Jadwal,
        Segera,
        Adzan,
        Terlewat,
    }

    public enum Tombol
    {
        Tidak,
        Buka,
        Tutup,
        Hentikan,
        Pengaturan,
        Oke,
    }

    public class IsiPulau
    {
        public Bentuk Bentuk { get; set; }
        public WaktuSholat Berikutnya { get; set; }
        public WaktuSholat Sorotan { get; set; }
        public DateTimeOffset Sekarang { get; set; }
        public string Kota { get; set; }
        public float Detik { get; set; }
        public bool Berbunyi { get; set; }
        public bool SelaluTampil { get; set; }
        public DateTimeOffset? SenyapSampai { get; set; }
    }

    public static class Tata
    {
        public static readonly RectangleF Pengaturan = new RectangleF(338, 252, 108, 40);
        public static readonly RectangleF Tutup = new RectangleF(456, 252, 76, 40);
        public static readonly RectangleF Hentikan = new RectangleF(382, 32, 104, 44);
        public static readonly RectangleF Oke = new RectangleF(358, 20, 72, 44);

        public static SizeF Ukuran(Bentuk bentuk)
        {
            switch (bentuk)
            {
                case Bentuk.Jadwal:
                    return new SizeF(560, 314);
                case Bentuk.Segera:
                    return new SizeF(348, 60);
                case Bentuk.Adzan:
                    return new SizeF(512, 108);
                case Bentuk.Terlewat:
                    return new SizeF(452, 84);
                default:
                    return new SizeF(286, 38);
            }
        }

        public static Tombol TombolDi(Bentuk bentuk, PointF titik)
        {
            switch (bentuk)
            {
                case Bentuk.Kecil:
                    return Tombol.Buka;
                case Bentuk.Jadwal:
                    if (Pengaturan.Contains(titik))
                    {
                        return Tombol.Pengaturan;
                    }

                    return Tutup.Contains(titik) ? Tombol.Tutup : Tombol.Tidak;
                case Bentuk.Adzan:
                    return Hentikan.Contains(titik) ? Tombol.Hentikan : Tombol.Tidak;
                case Bentuk.Terlewat:
                    return Oke.Contains(titik) ? Tombol.Oke : Tombol.Tidak;
                default:
                    return Tombol.Tidak;
            }
        }

        public static bool Tampil(Bentuk bentuk, bool layarPenuh)
        {
            return bentuk != Bentuk.Kecil || !layarPenuh;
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
