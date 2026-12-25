using System;

namespace PengingatSholat
{
    public enum Sholat
    {
        Subuh,
        Dzuhur,
        Ashar,
        Maghrib,
        Isya,
    }

    public class WaktuSholat
    {
        public Sholat Sholat { get; set; }
        public DateTimeOffset Waktu { get; set; }
        public JadwalHari Hari { get; set; }
        public bool Perkiraan { get; set; }
    }

    public class JadwalHari
    {
        public DateTime Tanggal { get; set; }
        public TimeSpan Zona { get; set; }
        public bool Perkiraan { get; set; }

        public TimeSpan Subuh { get; set; }
        public TimeSpan Terbit { get; set; }
        public TimeSpan Dzuhur { get; set; }
        public TimeSpan Ashar { get; set; }
        public TimeSpan Maghrib { get; set; }
        public TimeSpan Isya { get; set; }

        public DateTimeOffset Waktu(Sholat sholat)
        {
            TimeSpan jam = Jam(sholat);
            return new DateTimeOffset(
                Tanggal.Year,
                Tanggal.Month,
                Tanggal.Day,
                jam.Hours,
                jam.Minutes,
                0,
                Zona
            );
        }

        private TimeSpan Jam(Sholat sholat)
        {
            switch (sholat)
            {
                case Sholat.Subuh:
                    return Subuh;
                case Sholat.Dzuhur:
                    return Dzuhur;
                case Sholat.Ashar:
                    return Ashar;
                case Sholat.Maghrib:
                    return Maghrib;
                default:
                    return Isya;
            }
        }
    }
}
