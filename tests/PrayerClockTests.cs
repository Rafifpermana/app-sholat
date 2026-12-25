using System;
using System.Collections.Generic;
using System.Globalization;
using Xunit;

namespace PengingatSholat.Tests
{
    public class PrayerClockTests
    {
        private static readonly List<DaySchedule> Schedule = new List<DaySchedule>
        {
            CreateDay(25, "04:15", "05:35", "11:56", "15:22", "18:10", "19:26"),
            CreateDay(26, "04:16", "05:35", "11:57", "15:23", "18:11", "19:26"),
        };

        [Fact]
        public void FindNext_Afternoon_IsMaghrib()
        {
            PrayerTime result = PrayerClock.FindNext(At(25, 16, 50), Schedule);

            Assert.Equal(Prayer.Maghrib, result.Prayer);
            Assert.Equal(At(25, 18, 10), result.Time);
        }

        [Fact]
        public void FindNext_ExactlyMaghrib_IsIsya()
        {
            PrayerTime result = PrayerClock.FindNext(At(25, 18, 10), Schedule);

            Assert.Equal(Prayer.Isya, result.Prayer);
        }

        [Fact]
        public void FindNext_AfterIsya_IsSubuhTomorrow()
        {
            PrayerTime result = PrayerClock.FindNext(At(25, 22, 0), Schedule);

            Assert.Equal(Prayer.Subuh, result.Prayer);
            Assert.Equal(At(26, 4, 16), result.Time);
        }

        [Fact]
        public void FindNext_WrongLaptopTimeZone_RemainingStillCorrect()
        {
            DateTimeOffset witaTime = new DateTimeOffset(
                2026,
                12,
                25,
                17,
                50,
                0,
                TimeSpan.FromHours(8)
            );

            PrayerTime result = PrayerClock.FindNext(witaTime, Schedule);

            Assert.Equal(TimeSpan.FromMinutes(80), result.Time - witaTime);
        }

        [Fact]
        public void FindNext_ScheduleEnded_ReturnsNull()
        {
            Assert.Null(PrayerClock.FindNext(At(26, 23, 0), Schedule));
        }

        [Theory]
        [InlineData(80 * 60, "1 jam 20 menit lagi")]
        [InlineData(60 * 60, "1 jam lagi")]
        [InlineData(59 * 60, "59 menit lagi")]
        [InlineData(30, "1 menit lagi")]
        public void RemainingText_IsReadable(int seconds, string expected)
        {
            Assert.Equal(expected, PrayerClock.RemainingText(TimeSpan.FromSeconds(seconds)));
        }

        [Fact]
        public void TrayText_TimeAlwaysUsesColon()
        {
            CultureInfo original = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo("id-ID");

            try
            {
                PrayerTime maghrib = new PrayerTime
                {
                    Prayer = Prayer.Maghrib,
                    Time = At(25, 18, 10),
                };

                string result = PrayerClock.TrayText(maghrib, At(25, 16, 50));

                Assert.Equal("Maghrib 18:10 - 1 jam 20 menit lagi", result);
            }
            finally
            {
                CultureInfo.CurrentCulture = original;
            }
        }

        [Theory]
        [InlineData(IslandShape.Adhan, "Adzan: Ashar 15.22")]
        [InlineData(IslandShape.Missed, "Terlewat: Ashar 15.22")]
        public void LogText_EventPrayerAndTime(IslandShape shape, string expected)
        {
            PrayerTime ashar = new PrayerTime { Prayer = Prayer.Ashar, Time = At(25, 15, 22) };

            Assert.Equal(
                expected,
                PrayerClock.LogText(new Decision { Shape = shape, Target = ashar })
            );
        }

        [Theory]
        [InlineData(0, 60)]
        [InlineData(45, 15)]
        public void DelayToNextMinute_UntilMinuteChanges(int seconds, int expected)
        {
            DateTimeOffset now = At(25, 16, 50).AddSeconds(seconds);

            Assert.Equal(TimeSpan.FromSeconds(expected), PrayerClock.DelayToNextMinute(now));
        }

        [Theory]
        [InlineData(1, false)]
        [InlineData(61, true)]
        [InlineData(-120, true)]
        public void NeedsReload_FullSchedule_EveryHour(int minutesSinceLoad, bool expected)
        {
            DateTimeOffset now = At(25, 12, 0);

            Assert.Equal(
                expected,
                PrayerClock.NeedsReload(now, now.AddMinutes(-minutesSinceLoad), Schedule)
            );
        }

        [Theory]
        [InlineData(20, false)]
        [InlineData(59, true)]
        public void NeedsReload_TomorrowMissing_EveryMinute(int secondsSinceLoad, bool expected)
        {
            DateTimeOffset now = At(26, 12, 0);

            Assert.Equal(
                expected,
                PrayerClock.NeedsReload(now, now.AddSeconds(-secondsSinceLoad), Schedule)
            );
        }

        private static DateTimeOffset At(int day, int hour, int minute)
        {
            return new DateTimeOffset(2026, 12, day, hour, minute, 0, TimeSpan.FromHours(7));
        }

        private static DaySchedule CreateDay(
            int day,
            string subuh,
            string sunrise,
            string dzuhur,
            string ashar,
            string maghrib,
            string isya
        )
        {
            return new DaySchedule
            {
                Date = new DateTime(2026, 12, day),
                UtcOffset = TimeSpan.FromHours(7),
                Subuh = TimeSpan.Parse(subuh),
                Sunrise = TimeSpan.Parse(sunrise),
                Dzuhur = TimeSpan.Parse(dzuhur),
                Ashar = TimeSpan.Parse(ashar),
                Maghrib = TimeSpan.Parse(maghrib),
                Isya = TimeSpan.Parse(isya),
            };
        }
    }
}
