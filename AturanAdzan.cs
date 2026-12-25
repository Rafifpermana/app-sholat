using System;
using System.Collections.Generic;

namespace PengingatSholat
{
    public enum Bunyi
    {
        Tidak,
        Pendek,
        Adzan,
    }

    public class Keputusan
    {
        public Bentuk Bentuk { get; set; }
        public Bunyi Bunyi { get; set; }
        public WaktuSholat Sholat { get; set; }
    }

    public static class AturanAdzan
    {
        private static readonly TimeSpan JarakSegera = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan BatasTelat = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan LamaAdzan = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan MasihSama = TimeSpan.FromMinutes(30);

        public static Keputusan Putuskan(
            DateTimeOffset sekarang,
            DateTimeOffset sudahSampai,
            IReadOnlyList<JadwalHari> jadwal
        )
        {
            WaktuSholat berikutnya = Penentu.Berikutnya(sekarang, jadwal);
            WaktuSholat terakhir = Terakhir(sekarang, jadwal);
            bool segera =
                berikutnya.Waktu - sekarang <= JarakSegera && Baru(berikutnya, sudahSampai);

            if (
                terakhir != null
                && Baru(terakhir, sudahSampai)
                && MasihWaktunya(terakhir, sekarang)
            )
            {
                if (sekarang - terakhir.Waktu <= BatasTelat)
                {
                    return new Keputusan
                    {
                        Bentuk = Bentuk.Adzan,
                        Bunyi = Bunyi.Adzan,
                        Sholat = terakhir,
                    };
                }

                if (!segera)
                {
                    return new Keputusan
                    {
                        Bentuk = Bentuk.Terlewat,
                        Bunyi = Bunyi.Pendek,
                        Sholat = terakhir,
                    };
                }
            }

            return new Keputusan
            {
                Bentuk = segera ? Bentuk.Segera : Bentuk.Kecil,
                Bunyi = Bunyi.Tidak,
                Sholat = berikutnya,
            };
        }

        public static bool Bertahan(
            Bentuk tampil,
            WaktuSholat sorotan,
            Keputusan baru,
            DateTimeOffset sekarang
        )
        {
            if (baru.Bentuk == Bentuk.Adzan || baru.Bentuk == Bentuk.Terlewat)
            {
                return false;
            }

            switch (tampil)
            {
                case Bentuk.Jadwal:
                    return true;
                case Bentuk.Adzan:
                    return (sekarang - sorotan.Waktu).Duration() < LamaAdzan;
                case Bentuk.Terlewat:
                    return baru.Bentuk != Bentuk.Segera && MasihWaktunya(sorotan, sekarang);
                default:
                    return false;
            }
        }

        public static DateTimeOffset Awal(DateTimeOffset sekarang)
        {
            return sekarang - MasihSama;
        }

        public static DateTimeOffset Benarkan(DateTimeOffset sudahSampai, DateTimeOffset sekarang)
        {
            return sudahSampai - sekarang > MasihSama ? Awal(sekarang) : sudahSampai;
        }

        private static bool Baru(WaktuSholat sholat, DateTimeOffset sudahSampai)
        {
            return sholat.Waktu - sudahSampai > MasihSama;
        }

        private static bool MasihWaktunya(WaktuSholat sholat, DateTimeOffset sekarang)
        {
            if (sholat.Sholat != Sholat.Subuh)
            {
                return true;
            }

            DateTimeOffset terbit = sholat.Waktu + (sholat.Hari.Terbit - sholat.Hari.Subuh);

            return sekarang < terbit;
        }

        private static WaktuSholat Terakhir(
            DateTimeOffset sekarang,
            IReadOnlyList<JadwalHari> jadwal
        )
        {
            WaktuSholat terakhir = null;

            foreach (JadwalHari hari in jadwal)
            {
                foreach (Sholat sholat in Enum.GetValues(typeof(Sholat)))
                {
                    DateTimeOffset waktu = hari.Waktu(sholat);
                    bool sudahMasuk = waktu <= sekarang;
                    bool lebihBaru = terakhir == null || waktu > terakhir.Waktu;

                    if (sudahMasuk && lebihBaru)
                    {
                        terakhir = new WaktuSholat
                        {
                            Sholat = sholat,
                            Waktu = waktu,
                            Perkiraan = hari.Perkiraan,
                            Hari = hari,
                        };
                    }
                }
            }

            return terakhir;
        }
    }
}
