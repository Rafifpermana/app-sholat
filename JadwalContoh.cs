using System;
using System.Collections.Generic;

namespace PengingatSholat
{
    // Sementara: dihapus di pelajaran 5, diganti jadwal Kemenag dari internet
    public static class JadwalContoh
    {
        public static List<JadwalHari> Ambil(DateTimeOffset sekarang)
        {
            DateTime hariIni = sekarang.ToOffset(TimeSpan.FromHours(7)).Date;

            return new List<JadwalHari> { Hari(hariIni), Hari(hariIni.AddDays(1)) };
        }

        private static JadwalHari Hari(DateTime tanggal)
        {
            return new JadwalHari
            {
                Tanggal = tanggal,
                Zona = TimeSpan.FromHours(7),
                Subuh = new TimeSpan(4, 15, 0),
                Terbit = new TimeSpan(5, 35, 0),
                Dzuhur = new TimeSpan(11, 56, 0),
                Ashar = new TimeSpan(15, 22, 0),
                Maghrib = new TimeSpan(18, 10, 0),
                Isya = new TimeSpan(19, 26, 0)
            };
        }
    }
}