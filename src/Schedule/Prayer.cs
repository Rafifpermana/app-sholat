using System;

namespace PengingatSholat
{
    public enum Prayer
    {
        Subuh,
        Dzuhur,
        Ashar,
        Maghrib,
        Isya,
    }

    public class PrayerTime
    {
        public Prayer Prayer { get; set; }
        public DateTimeOffset Time { get; set; }
        public DaySchedule Day { get; set; }
        public bool IsEstimate { get; set; }
    }

    public class DaySchedule
    {
        public DateTime Date { get; set; }
        public TimeSpan UtcOffset { get; set; }
        public bool IsEstimate { get; set; }

        public TimeSpan Subuh { get; set; }
        public TimeSpan Sunrise { get; set; }
        public TimeSpan Dzuhur { get; set; }
        public TimeSpan Ashar { get; set; }
        public TimeSpan Maghrib { get; set; }
        public TimeSpan Isya { get; set; }

        public DateTimeOffset TimeOf(Prayer prayer)
        {
            TimeSpan time = ClockTime(prayer);
            return new DateTimeOffset(
                Date.Year,
                Date.Month,
                Date.Day,
                time.Hours,
                time.Minutes,
                0,
                UtcOffset
            );
        }

        private TimeSpan ClockTime(Prayer prayer)
        {
            switch (prayer)
            {
                case Prayer.Subuh:
                    return Subuh;
                case Prayer.Dzuhur:
                    return Dzuhur;
                case Prayer.Ashar:
                    return Ashar;
                case Prayer.Maghrib:
                    return Maghrib;
                default:
                    return Isya;
            }
        }
    }
}
