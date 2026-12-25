using System;
using System.Collections.Generic;

namespace PengingatSholat
{
    public static class HitungLokal
    {
        public static List<JadwalHari> Lengkapi(IReadOnlyList<JadwalHari> kemenag, DateTime hariIni,
            double lintang, double bujur, TimeSpan zona)
        {
            List<JadwalHari> hasil = new List<JadwalHari>(kemenag);

            foreach (DateTime tanggal in new[] { hariIni.Date, hariIni.Date.AddDays(1) })
            {
                if (!hasil.Exists(hari => hari.Tanggal.Date == tanggal))
                {
                    hasil.Add(Hitung(tanggal, lintang, bujur, zona));
                }
            }

            return hasil;
        }

        public static JadwalHari Hitung(DateTime tanggal, double lintang, double bujur, TimeSpan zona)
        {
            // Posisi matahari pada tanggal itu (rumus astronomi umum, dalam derajat)
            double hari = (tanggal.Date - new DateTime(2000, 1, 1)).TotalDays - zona.TotalHours / 24;
            double anomali = 357.529 + 0.98560028 * hari;
            double rataRata = 280.459 + 0.98564736 * hari;
            double bujurMatahari = rataRata + 1.915 * Sin(anomali) + 0.020 * Sin(2 * anomali);
            double miring = 23.439 - 0.00000036 * hari;

            double deklinasi = Derajat(Math.Asin(Sin(miring) * Sin(bujurMatahari)));
            double asensio = Derajat(Math.Atan2(Cos(miring) * Sin(bujurMatahari), Cos(bujurMatahari)));
            double selisihJam = Math.IEEERemainder((rataRata - asensio) / 15, 24);

            // Jam saat matahari tepat di titik tertinggi
            double siang = 12 + zona.TotalHours - bujur / 15 - selisihJam;
            double tinggiAshar = Derajat(Math.Atan(1 / (1 + Math.Tan(Radian(Math.Abs(lintang - deklinasi))))));

            return new JadwalHari
            {
                Tanggal = tanggal.Date,
                Zona = zona,
                Perkiraan = true,
                Subuh = Bulatkan(siang - Jarak(-20, lintang, deklinasi), 2),
                Terbit = Bulatkan(siang - Jarak(-0.833, lintang, deklinasi), -4),
                Dzuhur = Bulatkan(siang, 3),
                Ashar = Bulatkan(siang + Jarak(tinggiAshar, lintang, deklinasi), 2),
                Maghrib = Bulatkan(siang + Jarak(-0.833, lintang, deklinasi), 3 + 5),
                Isya = Bulatkan(siang + Jarak(-18, lintang, deklinasi), 2)
            };
        }

        // Berapa jam dari tengah hari sampai matahari berada di ketinggian tertentu
        private static double Jarak(double tinggi, double lintang, double deklinasi)
        {
            double atas = Sin(tinggi) - Sin(lintang) * Sin(deklinasi);
            double bawah = Cos(lintang) * Cos(deklinasi);

            return Derajat(Math.Acos(atas / bawah)) / 15;
        }

        private static TimeSpan Bulatkan(double jam, int pengaman)
        {
            return TimeSpan.FromMinutes(Math.Ceiling(jam * 60) + pengaman);
        }

        private static double Radian(double derajat)
        {
            return derajat * Math.PI / 180;
        }

        private static double Derajat(double radian)
        {
            return radian * 180 / Math.PI;
        }

        private static double Sin(double derajat)
        {
            return Math.Sin(Radian(derajat));
        }

        private static double Cos(double derajat)
        {
            return Math.Cos(Radian(derajat));
        }
    }
}