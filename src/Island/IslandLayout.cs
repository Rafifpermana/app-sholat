using System;
using System.Drawing;

namespace PengingatSholat
{
    public enum IslandShape
    {
        Compact,
        Schedule,
        Soon,
        Adhan,
        Missed,
    }

    public enum IslandButton
    {
        None,
        Open,
        Close,
        Stop,
        Settings,
        Ok,
    }

    public class IslandContent
    {
        public IslandShape Shape { get; set; }
        public PrayerTime Next { get; set; }
        public PrayerTime Target { get; set; }
        public DateTimeOffset Now { get; set; }
        public string City { get; set; }
        public float Seconds { get; set; }
        public bool IsAudible { get; set; }
        public bool AlwaysVisible { get; set; }
        public DateTimeOffset? MutedUntil { get; set; }
    }

    public static class IslandLayout
    {
        public static readonly RectangleF Settings = new RectangleF(338, 252, 108, 40);
        public static readonly RectangleF Close = new RectangleF(456, 252, 76, 40);
        public static readonly RectangleF Stop = new RectangleF(382, 32, 104, 44);
        public static readonly RectangleF Ok = new RectangleF(358, 20, 72, 44);

        public static SizeF SizeOf(IslandShape shape)
        {
            switch (shape)
            {
                case IslandShape.Schedule:
                    return new SizeF(560, 314);
                case IslandShape.Soon:
                    return new SizeF(348, 60);
                case IslandShape.Adhan:
                    return new SizeF(512, 108);
                case IslandShape.Missed:
                    return new SizeF(452, 84);
                default:
                    return new SizeF(286, 38);
            }
        }

        public static IslandButton ButtonAt(IslandShape shape, PointF point)
        {
            switch (shape)
            {
                case IslandShape.Compact:
                    return IslandButton.Open;
                case IslandShape.Schedule:
                    if (Settings.Contains(point))
                    {
                        return IslandButton.Settings;
                    }

                    return Close.Contains(point) ? IslandButton.Close : IslandButton.None;
                case IslandShape.Adhan:
                    return Stop.Contains(point) ? IslandButton.Stop : IslandButton.None;
                case IslandShape.Missed:
                    return Ok.Contains(point) ? IslandButton.Ok : IslandButton.None;
                default:
                    return IslandButton.None;
            }
        }

        public static bool IsVisible(IslandShape shape, bool fullScreen)
        {
            return shape != IslandShape.Compact || !fullScreen;
        }

        public static float SunPosition(DaySchedule day, DateTimeOffset now)
        {
            DateTimeOffset midnight = day.TimeOf(Prayer.Subuh) - day.Subuh;
            DateTimeOffset[] times =
            {
                midnight,
                day.TimeOf(Prayer.Subuh),
                day.TimeOf(Prayer.Dzuhur),
                day.TimeOf(Prayer.Ashar),
                day.TimeOf(Prayer.Maghrib),
                day.TimeOf(Prayer.Isya),
                midnight.AddDays(1),
            };
            float[] x = { 0, 50, 151, 252, 353, 454, 504 };

            if (now <= midnight)
            {
                return 0;
            }

            for (int i = 0; i < 6; i++)
            {
                if (now < times[i + 1])
                {
                    double elapsed = (now - times[i]).TotalSeconds;
                    double length = (times[i + 1] - times[i]).TotalSeconds;

                    return Animation.Interpolate(x[i], x[i + 1], (float)(elapsed / length));
                }
            }

            return 504;
        }
    }
}
