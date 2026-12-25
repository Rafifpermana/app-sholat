using System;
using System.Collections.Generic;
using System.Globalization;

namespace PengingatSholat
{
    public static class Penentu
    {
        public static WaktuSholat Berikutnya(
            DateTimeOffset sekarang,
            IReadOnlyList<JadwalHari> jadwal
        )
        {
            WaktuSholat terdekat = null;

            foreach (JadwalHari hari in jadwal)
            {
                foreach (Sholat sholat in Enum.GetValues(typeof(Sholat)))
                {
                    DateTimeOffset waktu = hari.Waktu(sholat);
                    bool belumMasuk = waktu > sekarang;
                    bool lebihDekat = terdekat == null || waktu < terdekat.Waktu;

                    if (belumMasuk && lebihDekat)
                    {
                        terdekat = new WaktuSholat
                        {
                            Sholat = sholat,
                            Waktu = waktu,
                            Perkiraan = hari.Perkiraan,
                            Hari = hari,
                        };
                    }
                }
            }

            return terdekat;
        }

        public static string TeksSisa(TimeSpan sisa)
        {
            return Lama(sisa) + " lagi";
        }

        public static string TeksPulau(WaktuSholat berikutnya, DateTimeOffset sekarang)
        {
            TimeSpan sisa = berikutnya.Waktu - sekarang;

            return berikutnya.Perkiraan ? "Perkiraan " + Lama(sisa) : TeksSisa(sisa);
        }

        public static string TeksTray(WaktuSholat berikutnya, DateTimeOffset sekarang)
        {
            string jam = berikutnya.Waktu.ToString("HH:mm", CultureInfo.InvariantCulture);
            string sisa = TeksSisa(berikutnya.Waktu - sekarang);
            string tanda = berikutnya.Perkiraan ? " (perkiraan)" : "";

            return berikutnya.Sholat + " " + jam + " - " + sisa + tanda;
        }

        public static string TeksTanggal(JadwalHari hari, DateTimeOffset sekarang)
        {
            CultureInfo indonesia = CultureInfo.GetCultureInfo("id-ID");
            bool hariIni = hari.Tanggal.Date == sekarang.ToOffset(hari.Zona).Date;
            string depan = hariIni ? hari.Tanggal.ToString("dddd", indonesia) : "Besok";

            return depan + ", " + hari.Tanggal.ToString("d MMMM", indonesia);
        }

        public static TimeSpan JedaKeMenitBerikutnya(DateTimeOffset sekarang)
        {
            double sudahLewat = sekarang.TimeOfDay.TotalSeconds % 60;

            return TimeSpan.FromSeconds(60 - sudahLewat);
        }

        public static bool PerluMuat(
            DateTimeOffset sekarang,
            DateTimeOffset terakhirMuat,
            IReadOnlyList<JadwalHari> jadwal
        )
        {
            DateTimeOffset besok = sekarang.AddDays(1);
            bool adaBesok = false;

            foreach (JadwalHari hari in jadwal)
            {
                if (hari.Tanggal.Date == besok.ToOffset(hari.Zona).Date)
                {
                    adaBesok = true;
                }
            }

            TimeSpan jeda = adaBesok ? TimeSpan.FromHours(1) : TimeSpan.FromSeconds(50);
            TimeSpan sejakMuat = (sekarang - terakhirMuat).Duration();

            return sejakMuat >= jeda;
        }

        public static string TeksHitungMundur(TimeSpan sisa)
        {
            int semuaDetik = (int)Math.Ceiling(sisa.TotalSeconds);

            return semuaDetik / 60 + ":" + (semuaDetik % 60).ToString("00");
        }

        public static TimeSpan JedaHitungMundur(TimeSpan sisa)
        {
            double detikBerikutnya = Math.Ceiling(sisa.TotalSeconds) - 1;

            return sisa - TimeSpan.FromSeconds(detikBerikutnya);
        }

        public static string TeksTerlewat(WaktuSholat masuk, DateTimeOffset sekarang)
        {
            string jam = masuk.Waktu.ToString("HH:mm", CultureInfo.InvariantCulture);
            double menitPenuh = Math.Floor((sekarang - masuk.Waktu).TotalMinutes);

            return "Sejak " + jam + ", " + Lama(TimeSpan.FromMinutes(menitPenuh)) + " lalu";
        }

        public static string TeksSenyap(DateTimeOffset sampai)
        {
            bool tengahMalam = sampai.TimeOfDay == TimeSpan.Zero;
            string jam = sampai.ToString("HH:mm", CultureInfo.InvariantCulture);

            return "Senyap sampai " + (tengahMalam ? "besok" : jam);
        }

        private static string Lama(TimeSpan sisa)
        {
            int semuaMenit = (int)Math.Ceiling(sisa.TotalMinutes);
            int jam = semuaMenit / 60;
            int menit = semuaMenit % 60;

            if (jam == 0)
            {
                return menit + " menit";
            }

            if (menit == 0)
            {
                return jam + " jam";
            }

            return jam + " jam " + menit + " menit";
        }
    }
}
