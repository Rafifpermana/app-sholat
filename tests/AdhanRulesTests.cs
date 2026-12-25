using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace PengingatSholat.Tests
{
    public class AdhanRulesTests
    {
        private static readonly List<DaySchedule> Schedule = new List<DaySchedule>
        {
            CreateDay(25),
            CreateDay(26),
        };

        [Theory]
        [InlineData("25 17:59:59", "25 15:22", IslandShape.Compact, Prayer.Maghrib, Sound.None)]
        [InlineData("25 18:00:00", "25 15:22", IslandShape.Soon, Prayer.Maghrib, Sound.None)]
        [InlineData("25 18:10:00", "25 15:22", IslandShape.Adhan, Prayer.Maghrib, Sound.Adhan)]
        [InlineData("25 18:12:00", "25 18:10", IslandShape.Compact, Prayer.Isya, Sound.None)]
        public void Decide_NormalDay(
            string now,
            string lastHandled,
            IslandShape shape,
            Prayer prayer,
            Sound sound
        )
        {
            Check(now, lastHandled, shape, prayer, sound);
        }

        [Theory]
        [InlineData("25 12:01:00", "25 04:15", IslandShape.Adhan, Prayer.Dzuhur, Sound.Adhan)]
        [InlineData("25 12:04:00", "25 04:15", IslandShape.Missed, Prayer.Dzuhur, Sound.Short)]
        [InlineData("25 15:30:00", "25 04:15", IslandShape.Missed, Prayer.Ashar, Sound.Short)]
        [InlineData("26 04:17:00", "25 15:22", IslandShape.Adhan, Prayer.Subuh, Sound.Adhan)]
        [InlineData("26 05:34:00", "25 19:26", IslandShape.Missed, Prayer.Subuh, Sound.Short)]
        [InlineData("26 05:35:00", "25 19:26", IslandShape.Compact, Prayer.Dzuhur, Sound.None)]
        [InlineData("26 04:06:00", "25 18:10", IslandShape.Soon, Prayer.Subuh, Sound.None)]
        public void Decide_AfterWakingUp(
            string now,
            string lastHandled,
            IslandShape shape,
            Prayer prayer,
            Sound sound
        )
        {
            Check(now, lastHandled, shape, prayer, sound);
        }

        [Theory]
        [InlineData("25 18:09:00", "25 18:10", IslandShape.Compact, Prayer.Maghrib, Sound.None)]
        [InlineData("25 18:10:00", "25 18:06", IslandShape.Compact, Prayer.Isya, Sound.None)]
        public void Decide_SamePrayer_NotTwice(
            string now,
            string lastHandled,
            IslandShape shape,
            Prayer prayer,
            Sound sound
        )
        {
            Check(now, lastHandled, shape, prayer, sound);
        }

        [Fact]
        public void Decide_FirstRun_SkipsPastShowsNext()
        {
            DateTimeOffset initial = AdhanRules.InitialLastHandled(At("25 18:05"));

            Assert.Equal(
                IslandShape.Soon,
                AdhanRules.Decide(At("25 18:05"), initial, Schedule).Shape
            );
            Assert.Equal(
                IslandShape.Adhan,
                AdhanRules.Decide(At("25 18:10"), initial, Schedule).Shape
            );
            Assert.Equal(
                IslandShape.Compact,
                AdhanRules
                    .Decide(At("25 14:00"), AdhanRules.InitialLastHandled(At("25 14:00")), Schedule)
                    .Shape
            );
        }

        [Fact]
        public void Decide_BeforeSubuhWithoutYesterday_StaysCompact()
        {
            Check("25 01:00:00", "24 18:10", IslandShape.Compact, Prayer.Subuh, Sound.None);
        }

        [Fact]
        public void FixLastHandled_ClockWasAhead_NextAdhanStillAppears()
        {
            DateTimeOffset corrected = AdhanRules.FixLastHandled(At("25 19:26"), At("25 16:26"));

            Assert.Equal(
                IslandShape.Adhan,
                AdhanRules.Decide(At("25 18:10"), corrected, Schedule).Shape
            );
            Assert.Equal(At("25 18:10"), AdhanRules.FixLastHandled(At("25 18:10"), At("25 18:09")));
        }

        [Theory]
        [InlineData(IslandShape.Schedule, "25 18:00:00", IslandShape.Soon, true)]
        [InlineData(IslandShape.Schedule, "25 18:10:00", IslandShape.Adhan, false)]
        [InlineData(IslandShape.Adhan, "25 12:05:59", IslandShape.Compact, true)]
        [InlineData(IslandShape.Adhan, "25 12:06:00", IslandShape.Compact, false)]
        [InlineData(IslandShape.Missed, "25 14:00:00", IslandShape.Compact, true)]
        [InlineData(IslandShape.Missed, "25 15:12:00", IslandShape.Soon, false)]
        [InlineData(IslandShape.Compact, "25 14:00:00", IslandShape.Compact, false)]
        public void ShouldStay_UntilSomethingMoreImportant(
            IslandShape shown,
            string now,
            IslandShape newShape,
            bool expected
        )
        {
            PrayerTime dzuhur = new PrayerTime
            {
                Prayer = Prayer.Dzuhur,
                Time = At("25 11:56"),
                Day = Schedule[0],
            };

            Assert.Equal(
                expected,
                AdhanRules.ShouldStay(shown, dzuhur, new Decision { Shape = newShape }, At(now))
            );
        }

        [Fact]
        public void ShouldStay_MissedSubuh_EndsAtSunrise()
        {
            PrayerTime subuh = new PrayerTime
            {
                Prayer = Prayer.Subuh,
                Time = At("25 04:15"),
                Day = Schedule[0],
            };
            Decision compact = new Decision { Shape = IslandShape.Compact };

            Assert.True(AdhanRules.ShouldStay(IslandShape.Missed, subuh, compact, At("25 05:34")));
            Assert.False(AdhanRules.ShouldStay(IslandShape.Missed, subuh, compact, At("25 05:35")));
        }

        [Fact]
        public void History_SavesLoadsAndSurvivesBrokenFile()
        {
            string folder = Path.Combine(Path.GetTempPath(), "uji-riwayat-" + Guid.NewGuid());
            History history = new History(folder);

            try
            {
                Assert.Null(history.Load());

                history.Save(At("25 18:10"));
                Assert.Equal(At("25 18:10"), new History(folder).Load());

                File.WriteAllText(Path.Combine(folder, "terakhir.txt"), "rusak");
                Assert.Null(history.Load());
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        private static void Check(
            string now,
            string lastHandled,
            IslandShape shape,
            Prayer prayer,
            Sound sound
        )
        {
            Decision result = AdhanRules.Decide(At(now), At(lastHandled), Schedule);

            Assert.Equal(shape, result.Shape);
            Assert.Equal(prayer, result.Target.Prayer);
            Assert.Equal(sound, result.Sound);
        }

        private static DateTimeOffset At(string dayAndTime)
        {
            string[] parts = dayAndTime.Split(' ');
            DateTime date = new DateTime(2026, 12, int.Parse(parts[0]));

            return new DateTimeOffset(date + TimeSpan.Parse(parts[1]), TimeSpan.FromHours(7));
        }

        private static DaySchedule CreateDay(int date)
        {
            return new DaySchedule
            {
                Date = new DateTime(2026, 12, date),
                UtcOffset = TimeSpan.FromHours(7),
                Subuh = new TimeSpan(4, 15, 0),
                Sunrise = new TimeSpan(5, 35, 0),
                Dzuhur = new TimeSpan(11, 56, 0),
                Ashar = new TimeSpan(15, 22, 0),
                Maghrib = new TimeSpan(18, 10, 0),
                Isya = new TimeSpan(19, 26, 0),
            };
        }
    }
}
