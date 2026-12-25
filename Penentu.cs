using System;
using System.Collections.Generic;
using System.Globalization;

namespace PengingatSholat
{
    public static class Penentu
    {
        public static WaktuSholat Berikutnya(DateTimeOffset sekarang, IReadOnlyList<JadwalHari> jadwal)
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
                        terdekat = new WaktuSholat { Sholat = sholat, Waktu = waktu };
                    }
                }
            }

            return terdekat;
        }

        public static string TeksSisa(TimeSpan sisa)
        {
            int semuaMenit = (int)Math.Ceiling(sisa.TotalMinutes);
            int jam = semuaMenit / 60;
            int menit = semuaMenit % 60;

            if (jam == 0)
            {
                return menit + " menit lagi";
            }

            if (menit == 0)
            {
                return jam + " jam lagi";
            }

            return jam + " jam " + menit + " menit lagi";
        }

                public static string TeksTray(WaktuSholat berikutnya, DateTimeOffset sekarang)
        {
            string jam = berikutnya.Waktu.ToString("HH:mm", CultureInfo.InvariantCulture);
            string sisa = TeksSisa(berikutnya.Waktu - sekarang);

            return berikutnya.Sholat + " " + jam + " - " + sisa;
        }

        public static TimeSpan JedaKeMenitBerikutnya(DateTimeOffset sekarang)
        {
            double sudahLewat = sekarang.TimeOfDay.TotalSeconds % 60;

            return TimeSpan.FromSeconds(60 - sudahLewat);
        }

                public static bool PerluMuat(DateTimeOffset sekarang, DateTimeOffset terakhirMuat, IReadOnlyList<JadwalHari> jadwal)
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

            TimeSpan jeda = adaBesok ? TimeSpan.FromHours(1) : TimeSpan.FromMinutes(5);
            TimeSpan sejakMuat = (sekarang - terakhirMuat).Duration();

            return sejakMuat >= jeda;
        }
    }
}