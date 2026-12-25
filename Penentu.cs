using System;
using System.Collections.Generic;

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
    }
}