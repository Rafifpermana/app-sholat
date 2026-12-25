using System;
using System.Collections.Generic;
using System.Globalization;

namespace PengingatSholat
{
    public static class PrayerClock
    {
        public static PrayerTime FindNext(DateTimeOffset now, IReadOnlyList<DaySchedule> schedule)
        {
            PrayerTime nearest = null;

            foreach (DaySchedule day in schedule)
            {
                foreach (Prayer prayer in Enum.GetValues(typeof(Prayer)))
                {
                    DateTimeOffset time = day.TimeOf(prayer);
                    bool isUpcoming = time > now;
                    bool isNearer = nearest == null || time < nearest.Time;

                    if (isUpcoming && isNearer)
                    {
                        nearest = new PrayerTime
                        {
                            Prayer = prayer,
                            Time = time,
                            IsEstimate = day.IsEstimate,
                            Day = day,
                        };
                    }
                }
            }

            return nearest;
        }

        public static string RemainingText(TimeSpan remaining)
        {
            return DurationText(remaining) + " lagi";
        }

        public static string IslandText(PrayerTime next, DateTimeOffset now)
        {
            TimeSpan remaining = next.Time - now;

            return next.IsEstimate
                ? "Perkiraan " + DurationText(remaining)
                : RemainingText(remaining);
        }

        public static string TrayText(PrayerTime next, DateTimeOffset now)
        {
            string time = next.Time.ToString("HH:mm", CultureInfo.InvariantCulture);
            string remaining = RemainingText(next.Time - now);
            string suffix = next.IsEstimate ? " (perkiraan)" : "";

            return next.Prayer + " " + time + " - " + remaining + suffix;
        }

        public static string DateText(DaySchedule day, DateTimeOffset now)
        {
            CultureInfo indonesian = CultureInfo.GetCultureInfo("id-ID");
            bool isToday = day.Date.Date == now.ToOffset(day.UtcOffset).Date;
            string prefix = isToday ? day.Date.ToString("dddd", indonesian) : "Besok";

            return prefix + ", " + day.Date.ToString("d MMMM", indonesian);
        }

        public static TimeSpan DelayToNextMinute(DateTimeOffset now)
        {
            double secondsPassed = now.TimeOfDay.TotalSeconds % 60;

            return TimeSpan.FromSeconds(60 - secondsPassed);
        }

        public static bool NeedsReload(
            DateTimeOffset now,
            DateTimeOffset lastLoad,
            IReadOnlyList<DaySchedule> schedule
        )
        {
            DateTimeOffset tomorrow = now.AddDays(1);
            bool hasTomorrow = false;

            foreach (DaySchedule day in schedule)
            {
                if (day.Date.Date == tomorrow.ToOffset(day.UtcOffset).Date)
                {
                    hasTomorrow = true;
                }
            }

            TimeSpan interval = hasTomorrow ? TimeSpan.FromHours(1) : TimeSpan.FromSeconds(50);
            TimeSpan sinceLoad = (now - lastLoad).Duration();

            return sinceLoad >= interval;
        }

        public static string CountdownText(TimeSpan remaining)
        {
            int totalSeconds = (int)Math.Ceiling(remaining.TotalSeconds);

            return totalSeconds / 60 + ":" + (totalSeconds % 60).ToString("00");
        }

        public static TimeSpan CountdownDelay(TimeSpan remaining)
        {
            double nextSecond = Math.Ceiling(remaining.TotalSeconds) - 1;

            return remaining - TimeSpan.FromSeconds(nextSecond);
        }

        public static string MissedText(PrayerTime missed, DateTimeOffset now)
        {
            string time = missed.Time.ToString("HH:mm", CultureInfo.InvariantCulture);
            double wholeMinutes = Math.Floor((now - missed.Time).TotalMinutes);

            return "Sejak "
                + time
                + ", "
                + DurationText(TimeSpan.FromMinutes(wholeMinutes))
                + " lalu";
        }

        public static string MuteText(DateTimeOffset until)
        {
            bool isMidnight = until.TimeOfDay == TimeSpan.Zero;
            string time = until.ToString("HH:mm", CultureInfo.InvariantCulture);

            return "Senyap sampai " + (isMidnight ? "besok" : time);
        }

        // Tulisan di catatan.log
        public static string LogText(Decision decision)
        {
            string eventName = decision.Shape == IslandShape.Adhan ? "Adzan" : "Terlewat";
            PrayerTime target = decision.Target;
            string time = target.Time.ToString("HH.mm", CultureInfo.InvariantCulture);

            return eventName + ": " + target.Prayer + " " + time;
        }

        private static string DurationText(TimeSpan duration)
        {
            int totalMinutes = (int)Math.Ceiling(duration.TotalMinutes);
            int hours = totalMinutes / 60;
            int minutes = totalMinutes % 60;

            if (hours == 0)
            {
                return minutes + " menit";
            }

            if (minutes == 0)
            {
                return hours + " jam";
            }

            return hours + " jam " + minutes + " menit";
        }
    }
}
