using System;
using System.Collections.Generic;

namespace PengingatSholat
{
    public enum Sound
    {
        None,
        Short,
        Adhan,
    }

    public class Decision
    {
        public IslandShape Shape { get; set; }
        public Sound Sound { get; set; }
        public PrayerTime Target { get; set; }
    }

    public static class AdhanRules
    {
        private static readonly TimeSpan SoonWindow = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan LateLimit = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan AdhanDuration = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan SamePrayerWindow = TimeSpan.FromMinutes(30);

        public static Decision Decide(
            DateTimeOffset now,
            DateTimeOffset lastHandled,
            IReadOnlyList<DaySchedule> schedule,
            Settings settings = null
        )
        {
            settings = settings ?? new Settings();
            PrayerTime next = PrayerClock.FindNext(now, schedule);
            PrayerTime latest = FindLatest(now, schedule);

            bool isSoon =
                settings.RemindBefore
                && next.Time - now <= SoonWindow
                && ShouldAppear(next, lastHandled, settings);

            if (
                latest != null
                && ShouldAppear(latest, lastHandled, settings)
                && IsStillInTime(latest, now)
            )
            {
                bool isLate = now - latest.Time > LateLimit;

                if (!isLate)
                {
                    Sound sound = ShouldSound(latest, now, settings) ? Sound.Adhan : Sound.None;
                    return new Decision
                    {
                        Shape = IslandShape.Adhan,
                        Sound = sound,
                        Target = latest,
                    };
                }

                if (!isSoon)
                {
                    Sound sound = ShouldSound(latest, now, settings) ? Sound.Short : Sound.None;
                    return new Decision
                    {
                        Shape = IslandShape.Missed,
                        Sound = sound,
                        Target = latest,
                    };
                }
            }

            return new Decision
            {
                Shape = isSoon ? IslandShape.Soon : IslandShape.Compact,
                Sound = Sound.None,
                Target = next,
            };
        }

        public static bool ShouldStay(
            IslandShape shown,
            PrayerTime target,
            Decision decision,
            DateTimeOffset now
        )
        {
            if (decision.Shape == IslandShape.Adhan || decision.Shape == IslandShape.Missed)
            {
                return false;
            }

            switch (shown)
            {
                case IslandShape.Schedule:
                    return true;
                case IslandShape.Adhan:
                    return (now - target.Time).Duration() < AdhanDuration;
                case IslandShape.Missed:
                    return decision.Shape != IslandShape.Soon && IsStillInTime(target, now);
                default:
                    return false;
            }
        }

        public static DateTimeOffset InitialLastHandled(DateTimeOffset now)
        {
            return now - SamePrayerWindow;
        }

        public static DateTimeOffset FixLastHandled(DateTimeOffset lastHandled, DateTimeOffset now)
        {
            return lastHandled - now > SamePrayerWindow ? InitialLastHandled(now) : lastHandled;
        }

        private static bool ShouldAppear(
            PrayerTime prayerTime,
            DateTimeOffset lastHandled,
            Settings settings
        )
        {
            bool isNew = prayerTime.Time - lastHandled > SamePrayerWindow;

            return isNew && settings.Mode[prayerTime.Prayer] != PrayerMode.Off;
        }

        private static bool ShouldSound(
            PrayerTime prayerTime,
            DateTimeOffset now,
            Settings settings
        )
        {
            return settings.Mode[prayerTime.Prayer] == PrayerMode.Adhan && !settings.IsMuted(now);
        }

        private static bool IsStillInTime(PrayerTime prayerTime, DateTimeOffset now)
        {
            if (prayerTime.Prayer != Prayer.Subuh)
            {
                return true;
            }

            DateTimeOffset sunrise =
                prayerTime.Time + (prayerTime.Day.Sunrise - prayerTime.Day.Subuh);

            return now < sunrise;
        }

        private static PrayerTime FindLatest(
            DateTimeOffset now,
            IReadOnlyList<DaySchedule> schedule
        )
        {
            PrayerTime latest = null;

            foreach (DaySchedule day in schedule)
            {
                foreach (Prayer prayer in Enum.GetValues(typeof(Prayer)))
                {
                    DateTimeOffset time = day.TimeOf(prayer);
                    bool hasStarted = time <= now;
                    bool isNewer = latest == null || time > latest.Time;

                    if (hasStarted && isNewer)
                    {
                        latest = new PrayerTime
                        {
                            Prayer = prayer,
                            Time = time,
                            IsEstimate = day.IsEstimate,
                            Day = day,
                        };
                    }
                }
            }

            return latest;
        }
    }
}
